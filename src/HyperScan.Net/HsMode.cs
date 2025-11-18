namespace HyperScan.Net;

/// <summary>
/// Scanning mode flags.
/// </summary>
[Flags]
public enum HsMode : uint
{
    /// <summary>
    /// Block scan (non-streaming) database.
    /// </summary>
    Block = 1,

    /// <summary>
    /// Alias for Block mode.
    /// </summary>
    NoStream = 1,

    /// <summary>
    /// Streaming database.
    /// </summary>
    Stream = 2,

    /// <summary>
    /// Vectored scanning database.
    /// </summary>
    Vectored = 4,

    /// <summary>
    /// Start of match support - small horizon (2^16 bytes).
    /// </summary>
    SomHorizonSmall = 1u << 24,

    /// <summary>
    /// Start of match support - medium horizon (2^32 bytes).
    /// </summary>
    SomHorizonMedium = 1u << 25,

    /// <summary>
    /// Start of match support - large horizon (unlimited).
    /// </summary>
    SomHorizonLarge = 1u << 26
}
