namespace HyperScan.Net;

/// <summary>
/// Flags that modify the behavior of pattern compilation.
/// </summary>
[Flags]
public enum HsCompileFlags : uint
{
    /// <summary>
    /// No flags set.
    /// </summary>
    None = 0,

    /// <summary>
    /// Compile pattern in case-insensitive mode.
    /// </summary>
    Caseless = 1,

    /// <summary>
    /// Matching a . will not exclude newlines.
    /// </summary>
    DotAll = 2,

    /// <summary>
    /// ^ and $ anchors match any newlines in data.
    /// </summary>
    Multiline = 4,

    /// <summary>
    /// Only one match will be generated for the expression per stream.
    /// </summary>
    SingleMatch = 8,

    /// <summary>
    /// Allow expressions that can match against empty buffers.
    /// </summary>
    AllowEmpty = 16,

    /// <summary>
    /// Treat this pattern as a sequence of UTF-8 characters.
    /// </summary>
    Utf8 = 32,

    /// <summary>
    /// Use Unicode properties for character classes.
    /// </summary>
    Ucp = 64,

    /// <summary>
    /// Compile pattern for prefiltering mode.
    /// </summary>
    Prefilter = 128,

    /// <summary>
    /// Report the leftmost start of match offset when a match is found.
    /// </summary>
    SomLeftMost = 256,

    /// <summary>
    /// Logical combination of patterns.
    /// </summary>
    Combination = 512,

    /// <summary>
    /// Don't report matches for this expression.
    /// </summary>
    Quiet = 1024
}
