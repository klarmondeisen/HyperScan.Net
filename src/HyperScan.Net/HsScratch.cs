namespace HyperScan.Net;

/// <summary>
/// Represents scratch space used during scanning operations.
/// Scratch space provides temporary working memory for the scanning engine.
/// One scratch space is required per thread - scratch spaces are not thread-safe.
/// </summary>
public sealed class HsScratch : IDisposable
{
    private bool _disposed;
    private bool _inUse;
    private byte[] _data;
    private int _size;

    /// <summary>
    /// Gets whether this scratch space is currently in use.
    /// </summary>
    public bool IsInUse => _inUse;

    /// <summary>
    /// Gets whether this scratch space has been disposed.
    /// </summary>
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Gets the size of this scratch space in bytes.
    /// </summary>
    public int Size => _size;

    internal byte[] Data => _data;

    /// <summary>
    /// Initializes a new instance of the <see cref="HsScratch"/> class.
    /// </summary>
    /// <param name="initialSize">Initial size of the scratch space.</param>
    internal HsScratch(int initialSize = 8192)
    {
        if (initialSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialSize));
        }

        _size = initialSize;
        _data = new byte[initialSize];
    }

    /// <summary>
    /// Allocates scratch space for the given database.
    /// </summary>
    /// <param name="database">The database to allocate scratch for.</param>
    /// <returns>A new scratch space.</returns>
    public static HsScratch Allocate(HsDatabase database)
    {
        if (database == null)
        {
            throw new ArgumentNullException(nameof(database));
        }

        if (database.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(database));
        }

        // Calculate required size based on database
        // For now, use a heuristic size
        var requiredSize = Math.Max(8192, database.Data.Length / 4);
        return new HsScratch(requiredSize);
    }

    /// <summary>
    /// Reallocates this scratch space for the given database.
    /// This will grow the scratch space if needed.
    /// </summary>
    /// <param name="database">The database to reallocate for.</param>
    public void Reallocate(HsDatabase database)
    {
        ThrowIfDisposed();

        if (database == null)
        {
            throw new ArgumentNullException(nameof(database));
        }

        if (database.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(database));
        }

        var requiredSize = Math.Max(8192, database.Data.Length / 4);
        if (requiredSize > _size)
        {
            _size = requiredSize;
            _data = new byte[requiredSize];
        }
    }

    /// <summary>
    /// Creates a clone of this scratch space.
    /// Useful for creating per-thread scratch spaces.
    /// </summary>
    /// <returns>A new scratch space with the same size.</returns>
    public HsScratch Clone()
    {
        ThrowIfDisposed();
        return new HsScratch(_size);
    }

    internal void MarkInUse()
    {
        ThrowIfDisposed();

        if (_inUse)
        {
            throw new HsException(HsError.ScratchInUse);
        }

        _inUse = true;
    }

    internal void MarkNotInUse()
    {
        _inUse = false;
    }

    internal void Clear()
    {
        Array.Clear(_data, 0, _data.Length);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(HsScratch));
        }
    }

    /// <summary>
    /// Releases all resources used by this scratch space.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            if (_inUse)
            {
                // Scratch is being disposed while in use - this is a programming error
                // but we'll handle it gracefully
                _inUse = false;
            }

            Array.Clear(_data, 0, _data.Length);
            _disposed = true;
        }
    }
}
