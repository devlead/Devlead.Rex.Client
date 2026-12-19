namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    /// <summary>The label session.list reports for <see cref="SessionId"/>.</summary>
    public const string SessionLabel = "fake";

    private readonly List<string> createdSessions = [];
    private readonly List<HostsListResponse.ListedHost> hosts = [];
    private readonly Dictionary<string, FsBlock> fsBlocks = [];
    private readonly Dictionary<string, Transfer> tickets = [];
    private int lastSession = 1;
    private int lastTicket;

    /// <summary>Whether session.list reports <see cref="SessionId"/>. Set false to test a server without sessions.</summary>
    public bool ListsSession { get; set; } = true;

    /// <summary>The files fs blocks copy to and from.</summary>
    public FakeRexFileSystem FileSystem { get; } = new();

    /// <summary>The fs blocks still open, by id.</summary>
    public IReadOnlyList<string> FsBlocks
    {
        get
        {
            lock (gate)
            {
                return [.. fsBlocks.Keys];
            }
        }
    }

    /// <summary>The sessions session.create made that are still there.</summary>
    public IReadOnlyList<string> CreatedSessions
    {
        get
        {
            lock (gate)
            {
                return [.. createdSessions];
            }
        }
    }

    /// <summary>
    /// Adds a host that hosts.list reports, as rex hosts lists it. Its ID is numbered in the order hosts are added, such
    /// as host:00000000-0000-0000-0000-000000000001.
    /// </summary>
    /// <returns>The host's ID, which session.new_block takes to run a block there.</returns>
    public string AddHost(string label, params IReadOnlyList<string> endpoints)
    {
        lock (gate)
        {
            var id = NewId("host", hosts.Count + 1);
            hosts.Add(new(label, endpoints, id));
            return id;
        }
    }

    private JsonElement? ListSessions()
        => Write(
            new SessionListResponse(
            [
                .. ListsSession ? [new SessionListResponse.ListedSession(SessionId, SessionLabel)] : Array.Empty<SessionListResponse.ListedSession>(),
                .. createdSessions.Select(session => new SessionListResponse.ListedSession(session, string.Empty)),
            ]),
            RexJsonContext.Default.SessionListResponse);

    private JsonElement? CreateSession()
    {
        var session = NewId("session", ++lastSession);
        createdSessions.Add(session);
        return Write(new SessionCreateResponse(session), RexJsonContext.Default.SessionCreateResponse);
    }

    private JsonElement? DestroySession(SessionDestroyRequest request)
    {
        if (!createdSessions.Contains(request.SessionId))
        {
            throw FakeRexException.NotFound("session", request.SessionId);
        }

        foreach (var tunnel in tunnels.Values.Where(tunnel => tunnel.SessionId == request.SessionId).ToList())
        {
            CloseTunnel(tunnel.BlockId, announce: false);
        }

        PushSessionEvent(request.SessionId, RexEvent.Session.SessionDestroyed, new System.Text.Json.Nodes.JsonObject());
        createdSessions.Remove(request.SessionId);
        return null;
    }

    private JsonElement? ListHosts() => Write(new HostsListResponse([.. hosts]), RexJsonContext.Default.HostsListResponse);

    private JsonElement? NewBlock(SessionNewBlockRequest request, ControlConnection? caller)
    {
        CheckSession(request.SessionId);
        if (request.Flavor is TunnelDialOptions.Flavor or TunnelListenOptions.Flavor)
        {
            return NewTunnel(request, caller);
        }

        if (request.Flavor != FsBlockOptions.Flavor)
        {
            return NewDetachedBlock(request);
        }

        var options = request.Options?.Deserialize(RexJsonContext.Default.FsBlockOptions);
        var blockId = NewId("block", ++lastBlock);
        fsBlocks[blockId] = new FsBlock(request.SessionId, FakeRexFileSystem.Resolve(options?.WorkingDir ?? "~"));
        return Write(new SessionNewBlockResponse(blockId), RexJsonContext.Default.SessionNewBlockResponse);
    }

    private JsonElement? BeginUpload(FsUploadBeginRequest request)
    {
        var block = FindFsBlock(request.SessionId, request.BlockId);
        var path = FakeRexFileSystem.Resolve(request.Args.Path, block.WorkingDirectory);
        var ticket = Issue(new Transfer.Upload(path, request.Args.Roots, request.Args.Entries));
        return Write(new FsUploadBeginResponse(ticket, TicketLifetimeMs, path), RexJsonContext.Default.FsUploadBeginResponse);
    }

    private JsonElement? BeginDownload(FsDownloadBeginRequest request)
    {
        var block = FindFsBlock(request.SessionId, request.BlockId);
        var (tar, roots, entries, size) = FileSystem.WriteTar(request.Args.Paths, request.Args.Recursive, block.WorkingDirectory);
        var ticket = Issue(new Transfer.Download(string.Join(", ", request.Args.Paths), tar));
        return Write(
            new FsDownloadBeginResponse(ticket, TicketLifetimeMs, roots, entries, size),
            RexJsonContext.Default.FsDownloadBeginResponse);
    }

    /// <summary>Closes an fs block, when <paramref name="blockId"/> is one.</summary>
    private bool CloseFsBlock(string blockId) => fsBlocks.Remove(blockId);

    private FsBlock FindFsBlock(string sessionId, string blockId)
        => fsBlocks.TryGetValue(blockId, out var block) && block.SessionId == sessionId
            ? block
            : throw FakeRexException.NotFound("block", blockId);

    /// <summary>A ticket of 16 bytes, numbered so tests get the same ones every run.</summary>
    private string Issue(Transfer transfer)
    {
        var bytes = new byte[16];
        BitConverter.TryWriteBytes(bytes, ++lastTicket);
        var ticket = System.Buffers.Text.Base64Url.EncodeToString(bytes);
        tickets[ticket] = transfer;
        return ticket;
    }

    /// <param name="SessionId">The session it was created in.</param>
    /// <param name="WorkingDirectory">What relative paths start from.</param>
    private sealed record FsBlock(string SessionId, string WorkingDirectory);

    /// <summary>What a ticket's data stream carries.</summary>
    private closed record Transfer
    {
        public sealed record Upload(string Path, long Roots, long Entries) : Transfer;

        public sealed record Download(string Paths, byte[] Tar) : Transfer;

        /// <summary>A -L connection: the dial tunnel connects to its target.</summary>
        public sealed record TunnelDial(string BlockId, string Target) : Transfer;

        /// <summary>A -R connection the listen tunnel accepted.</summary>
        public sealed record TunnelAccepted(string BlockId, string Address, System.Net.Sockets.Socket Socket) : Transfer;
    }
}
