namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A tiny in-memory Rex server: one session whose first window holds the host's pane, with the panes and windows it opens.
/// </summary>
/// <remarks>
/// It speaks the real control protocol over in-memory streams (<see cref="Connect"/>), answers the rex CLI's commands
/// (<see cref="FakeRexCliRunner"/>), and serves <see cref="FakeRexClient"/> directly. Ids are numbered in creation
/// order and every call is recorded, so tests get the same results every run.
/// </remarks>
public sealed partial class FakeRexServer : IAsyncDisposable
{
    /// <summary>The REX_SERVER value the fakes report. Only the fakes connect to it.</summary>
    public const string Endpoint = "npipe:////./pipe/rex-fake";

    private readonly Lock gate = new();
    private readonly List<FakeRexBlock> blocks = [];
    private readonly List<FakeRexCall> calls = [];
    private readonly Dictionary<string, FakeRexException> failures = [];
    private readonly List<int> helloRevisions = [];
    private int lastBlock;

    /// <param name="hostLabel">The label of the pane the app under test runs in.</param>
    public FakeRexServer(string hostLabel = "")
    {
        SessionId = NewId("session", 1);
        WindowId = AddWindow("Window 1").WindowId;
        HostBlock = AddBlock(hostLabel).BlockId;
    }

    public string SessionId { get; }

    public string WindowId { get; }

    /// <summary>The pane the app under test runs in, as REX_BLOCK.</summary>
    public string HostBlock { get; }

    /// <summary>
    /// The newest API revision the server speaks. As a real server does, the welcome answers with the revision the hello
    /// asked for, or this one if it's lower, and methods newer than it are unknown. Set 31 to play Rex 1.0.1.
    /// </summary>
    public int ApiRevision { get; set; } = RexApiRevision.Latest;

    /// <summary>
    /// The revision every welcome answers with, whatever the hello asked for, to test a server that answers wrongly.
    /// Null answers as <see cref="ApiRevision"/> says.
    /// </summary>
    public int? WelcomeRevision { get; set; }

    /// <summary>The revision each hello asked for, in order.</summary>
    public IReadOnlyList<int> HelloRevisions
    {
        get
        {
            lock (gate)
            {
                return [.. helloRevisions];
            }
        }
    }

    /// <summary>Whether <see cref="Connect"/> succeeds. Set false to test the fallback to the rex CLI.</summary>
    public bool Reachable { get; set; } = true;

    public IReadOnlyList<FakeRexBlock> Blocks
    {
        get
        {
            lock (gate)
            {
                return [.. blocks];
            }
        }
    }

    public IReadOnlyList<FakeRexCall> Calls
    {
        get
        {
            lock (gate)
            {
                return [.. calls];
            }
        }
    }

    /// <summary>Adds a pane, as one Rex restored after a restart.</summary>
    /// <param name="label">Its title.</param>
    /// <param name="command">The command it runs, empty for a shell.</param>
    /// <param name="beside">The block it splits, or a window to split the whole tab. Defaults to the first window.</param>
    /// <param name="split">Which side of <paramref name="beside"/> it goes, splitting it in half.</param>
    public FakeRexBlock AddBlock(string label, IReadOnlyList<string>? command = null, string? beside = null, RexSplit split = RexSplit.Right)
    {
        lock (gate)
        {
            var window = beside is null ? windows[0] : windows.Find(window => window.WindowId == beside) ?? WindowHolding(beside);
            var block = new FakeRexBlock(NewId("block", ++lastBlock), window.WindowId, label, command ?? [], null, Owned: false);
            blocks.Add(block);
            PlaceRestored(window, beside is null || beside == window.WindowId ? null : beside, split, block.BlockId);
            return block;
        }
    }

    /// <summary>Makes every later call to <paramref name="method"/> answer with an error.</summary>
    public void Fail(string method, string code, int status, string message)
    {
        lock (gate)
        {
            failures[method] = new FakeRexException(code, status, message);
        }
    }

    private static string NewId(string kind, int number)
        => string.Create(CultureInfo.InvariantCulture, $"{kind}:00000000-0000-0000-0000-{number:D12}");
}
