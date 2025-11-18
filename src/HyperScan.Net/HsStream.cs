namespace HyperScan.Net;

/// <summary>
/// Represents a stream state for streaming mode scanning.
/// Maintains pattern matching state across multiple data blocks.
/// </summary>
public sealed class HsStream : IDisposable
{
    private bool _disposed;
    private bool _closed;
    private readonly byte[] _state;
    private readonly HsDatabase _database;
    private ulong _offset;

    /// <summary>
    /// Gets whether this stream has been disposed.
    /// </summary>
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Gets whether this stream has been closed.
    /// </summary>
    public bool IsClosed => _closed;

    /// <summary>
    /// Gets the current offset in the stream.
    /// </summary>
    public ulong Offset => _offset;

    /// <summary>
    /// Gets the database associated with this stream.
    /// </summary>
    public HsDatabase Database => _database;

    internal byte[] State => _state;

    /// <summary>
    /// Initializes a new instance of the <see cref="HsStream"/> class.
    /// </summary>
    /// <param name="database">The database to create the stream for.</param>
    internal HsStream(HsDatabase database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));

        if (database.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(database));
        }

        if ((database.Mode & HsMode.Stream) == 0)
        {
            throw new HsException(HsError.DbModeError,
                "Database must be compiled in streaming mode");
        }

        // Allocate state based on database requirements
        // For now, use a heuristic size
        var stateSize = Math.Max(1024, database.Data.Length / 8);
        _state = new byte[stateSize];
        _offset = 0;
        _closed = false;
    }

    /// <summary>
    /// Opens a new stream for the given database.
    /// </summary>
    /// <param name="database">The database to create the stream for.</param>
    /// <returns>A new stream.</returns>
    public static HsStream Open(HsDatabase database)
    {
        return new HsStream(database);
    }

    /// <summary>
    /// Resets this stream to its initial state.
    /// </summary>
    public void Reset()
    {
        ThrowIfDisposed();
        ThrowIfClosed();

        Array.Clear(_state, 0, _state.Length);
        _offset = 0;
    }

    /// <summary>
    /// Creates a copy of this stream with its current state.
    /// </summary>
    /// <returns>A new stream with copied state.</returns>
    public HsStream Copy()
    {
        ThrowIfDisposed();
        ThrowIfClosed();

        var copy = new HsStream(_database);
        Array.Copy(_state, copy._state, _state.Length);
        copy._offset = _offset;
        return copy;
    }

    /// <summary>
    /// Resets this stream and copies state from another stream.
    /// </summary>
    /// <param name="source">The stream to copy from.</param>
    public void ResetAndCopy(HsStream source)
    {
        ThrowIfDisposed();
        ThrowIfClosed();

        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (source.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(source));
        }

        if (source.IsClosed)
        {
            throw new InvalidOperationException("Cannot copy from closed stream");
        }

        if (source._database != _database)
        {
            throw new ArgumentException("Streams must be from the same database");
        }

        Array.Clear(_state, 0, _state.Length);
        Array.Copy(source._state, _state, Math.Min(_state.Length, source._state.Length));
        _offset = source._offset;
    }

    /// <summary>
    /// Compresses this stream to a compact representation.
    /// </summary>
    /// <returns>The compressed stream data.</returns>
    public byte[] Compress()
    {
        ThrowIfDisposed();
        ThrowIfClosed();

        // TODO: Implement proper compression
        // For now, just return a copy of the state
        var compressed = new byte[_state.Length + sizeof(ulong)];
        BitConverter.GetBytes(_offset).CopyTo(compressed, 0);
        Array.Copy(_state, 0, compressed, sizeof(ulong), _state.Length);
        return compressed;
    }

    /// <summary>
    /// Expands compressed stream data into this stream.
    /// </summary>
    /// <param name="compressed">The compressed stream data.</param>
    public void Expand(byte[] compressed)
    {
        ThrowIfDisposed();
        ThrowIfClosed();

        if (compressed == null || compressed.Length < sizeof(ulong))
        {
            throw new ArgumentException("Invalid compressed stream data", nameof(compressed));
        }

        // TODO: Implement proper decompression
        _offset = BitConverter.ToUInt64(compressed, 0);
        var stateLength = Math.Min(_state.Length, compressed.Length - sizeof(ulong));
        Array.Copy(compressed, sizeof(ulong), _state, 0, stateLength);
    }

    internal void UpdateOffset(int bytesScanned)
    {
        _offset += (ulong)bytesScanned;
    }

    internal void MarkClosed()
    {
        _closed = true;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(HsStream));
        }
    }

    private void ThrowIfClosed()
    {
        if (_closed)
        {
            throw new InvalidOperationException("Stream is closed");
        }
    }

    /// <summary>
    /// Releases all resources used by this stream.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            Array.Clear(_state, 0, _state.Length);
            _closed = true;
            _disposed = true;
        }
    }
}
