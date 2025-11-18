namespace HyperScan.Net;

/// <summary>
/// Represents a pattern match result.
/// </summary>
public readonly struct HsMatch
{
    /// <summary>
    /// Gets the ID of the pattern that matched.
    /// </summary>
    public uint Id { get; }

    /// <summary>
    /// Gets the start offset of the match (only valid if SOM was requested).
    /// </summary>
    public ulong From { get; }

    /// <summary>
    /// Gets the end offset of the match.
    /// </summary>
    public ulong To { get; }

    /// <summary>
    /// Gets flags associated with the match.
    /// </summary>
    public uint Flags { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsMatch"/> struct.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    /// <param name="from">The start offset.</param>
    /// <param name="to">The end offset.</param>
    /// <param name="flags">Match flags.</param>
    public HsMatch(uint id, ulong from, ulong to, uint flags = 0)
    {
        Id = id;
        From = from;
        To = to;
        Flags = flags;
    }

    /// <summary>
    /// Returns a string representation of this match.
    /// </summary>
    public override string ToString()
    {
        return $"Match(Id={Id}, From={From}, To={To})";
    }
}
