namespace Devlead.Rex.Client.Api.Data;

/// <summary>
/// A <see cref="RexDataConnection"/> as an async-only <see cref="Stream"/>, so a TarReader or TarWriter can use it.
/// </summary>
/// <param name="connection">The data stream to read and write.</param>
/// <param name="progress">Told the running total of stream bytes read or written.</param>
internal sealed class RexDataStream(RexDataConnection connection, IProgress<long>? progress = null) : Stream
{
    private long transferred;

    /// <summary>Whether a read found the end of the server's output.</summary>
    public bool ReachedEnd { get; private set; }

    public override bool CanRead => true;

    public override bool CanWrite => true;

    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => transferred;
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var read = await connection.ReadAsync(buffer, cancellationToken);
        if (read == 0 && !buffer.IsEmpty)
        {
            ReachedEnd = true;
        }

        Report(read);
        return read;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await connection.WriteAsync(buffer, cancellationToken);
        Report(buffer.Length);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count)
        => throw new NotSupportedException("A Rex data stream is read asynchronously.");

    public override void Write(byte[] buffer, int offset, int count)
        => throw new NotSupportedException("A Rex data stream is written asynchronously.");

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    private void Report(int count)
    {
        if (count > 0)
        {
            transferred += count;
            progress?.Report(transferred);
        }
    }
}
