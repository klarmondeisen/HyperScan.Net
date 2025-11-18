using System.Text;

namespace HyperScan.Net;

/// <summary>
/// Represents a compiled pattern database.
/// </summary>
public sealed class HsDatabase : IDisposable
{
    private bool _disposed;
    private readonly byte[] _data;
    private readonly HsMode _mode;
    private readonly HsPlatformInfo _platform;
    private readonly string _version;

    /// <summary>
    /// Gets the scanning mode of this database.
    /// </summary>
    public HsMode Mode => _mode;

    /// <summary>
    /// Gets the platform information for this database.
    /// </summary>
    public HsPlatformInfo Platform => _platform;

    /// <summary>
    /// Gets the version of Hyperscan this database was compiled with.
    /// </summary>
    public string Version => _version;

    /// <summary>
    /// Gets whether this database has been disposed.
    /// </summary>
    public bool IsDisposed => _disposed;

    internal byte[] Data => _data;

    internal HsDatabase(byte[] data, HsMode mode, HsPlatformInfo platform, string version)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _mode = mode;
        _platform = platform ?? throw new ArgumentNullException(nameof(platform));
        _version = version ?? throw new ArgumentNullException(nameof(version));
    }

    /// <summary>
    /// Gets information about this database.
    /// </summary>
    /// <returns>A string containing database information.</returns>
    public string GetInfo()
    {
        ThrowIfDisposed();

        var sb = new StringBuilder();
        sb.AppendLine($"Version: {_version}");
        sb.AppendLine($"Mode: {_mode}");
        sb.AppendLine($"Platform: {_platform.Tune}");
        sb.AppendLine($"Features: {_platform.CpuFeatures}");
        sb.AppendLine($"Size: {_data.Length} bytes");

        return sb.ToString();
    }

    /// <summary>
    /// Serializes this database to a byte array.
    /// </summary>
    /// <returns>The serialized database.</returns>
    public byte[] Serialize()
    {
        ThrowIfDisposed();

        // Create a copy to prevent modification
        var result = new byte[_data.Length];
        Array.Copy(_data, result, _data.Length);
        return result;
    }

    /// <summary>
    /// Deserializes a database from a byte array.
    /// </summary>
    /// <param name="bytes">The serialized database.</param>
    /// <returns>The deserialized database.</returns>
    /// <exception cref="HsException">If deserialization fails.</exception>
    public static HsDatabase Deserialize(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
        {
            throw new ArgumentException("Invalid serialized database", nameof(bytes));
        }

        // TODO: Implement proper deserialization with version/platform checks
        // For now, basic implementation
        throw new NotImplementedException("Database deserialization not yet implemented");
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(HsDatabase));
        }
    }

    /// <summary>
    /// Releases all resources used by this database.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            Array.Clear(_data, 0, _data.Length);
            _disposed = true;
        }
    }
}
