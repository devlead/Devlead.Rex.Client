using System.IO.Pipelines;

namespace Devlead.Rex.Client.Testing;

/// <summary>
/// One end of an in-memory, two-way connection, like a pipe or a socket. Disposing it ends the other side's reads.
/// </summary>
public sealed class InMemoryDuplexStream : Stream
{
    private readonly PipeReader reader;
    private readonly PipeWriter writer;
    private readonly Stream readStream;
    private readonly Stream writeStream;

    private InMemoryDuplexStream(PipeReader reader, PipeWriter writer)
    {
        this.reader = reader;
        this.writer = writer;
        readStream = reader.AsStream(leaveOpen: true);
        writeStream = writer.AsStream(leaveOpen: true);
    }

    public override bool CanRead => true;

    public override bool CanWrite => true;

    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Creates both ends of a connection.</summary>
    public static (InMemoryDuplexStream Client, InMemoryDuplexStream Server) CreatePair()
    {
        var toServer = new Pipe();
        var toClient = new Pipe();
        return (new(toClient.Reader, toServer.Writer), new(toServer.Reader, toClient.Writer));
    }

    public override int Read(byte[] buffer, int offset, int count) => readStream.Read(buffer, offset, count);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => readStream.ReadAsync(buffer, cancellationToken);

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => readStream.ReadAsync(buffer, offset, count, cancellationToken);

    public override void Write(byte[] buffer, int offset, int count) => writeStream.Write(buffer, offset, count);

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        => writeStream.WriteAsync(buffer, cancellationToken);

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => writeStream.WriteAsync(buffer, offset, count, cancellationToken);

    public override void Flush() => writeStream.Flush();

    public override Task FlushAsync(CancellationToken cancellationToken) => writeStream.FlushAsync(cancellationToken);

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            writer.Complete();
            reader.Complete();
        }

        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await writer.CompleteAsync();
        await reader.CompleteAsync();
        await base.DisposeAsync();
    }
}
