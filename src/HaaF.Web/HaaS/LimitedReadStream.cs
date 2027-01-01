namespace HaaF.Web.HaaS;

internal sealed class LimitedReadStream : Stream
{
    private readonly Stream _inner;
    private readonly int _limit;

    public LimitedReadStream(Stream inner, int limit)
    {
        _inner = inner;
        _limit = limit;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => _position;
        set => throw new NotSupportedException();
    }

    private long _position;

    public override int Read(byte[] buffer, int offset, int count)
    {
        var remaining = (int)(_limit - _position);
        if (remaining <= 0)
        {
            Span<byte> extra = stackalloc byte[1];
            if (_inner.Read(extra) == 0) return 0;
            throw new InvalidDataException("The HaaS response exceeded the configured byte limit.");
        }
        var read = _inner.Read(buffer, offset, Math.Min(count, remaining));
        _position += read;
        return read;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var remaining = _limit - _position;
        if (remaining <= 0)
        {
            var extra = new byte[1];
            if (await _inner.ReadAsync(extra, cancellationToken) == 0) return 0;
            throw new InvalidDataException("The HaaS response exceeded the configured byte limit.");
        }
        var read = await _inner.ReadAsync(buffer[..(int)Math.Min(buffer.Length, remaining)], cancellationToken);
        _position += read;
        return read;
    }

    public override void Flush() => _inner.Flush();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }
        base.Dispose(disposing);
    }
}
