namespace HyperScan.Net;

/// <summary>
/// Error codes returned by Hyperscan functions.
/// </summary>
public enum HsError
{
    /// <summary>
    /// The operation completed successfully.
    /// </summary>
    Success = 0,

    /// <summary>
    /// A parameter passed to this function was invalid.
    /// </summary>
    Invalid = -1,

    /// <summary>
    /// A memory allocation failed.
    /// </summary>
    NoMem = -2,

    /// <summary>
    /// The engine was terminated by callback return value.
    /// </summary>
    ScanTerminated = -3,

    /// <summary>
    /// The pattern compiler failed with the given expression.
    /// </summary>
    CompilerError = -4,

    /// <summary>
    /// The given database was built for a different version of Hyperscan.
    /// </summary>
    DbVersionError = -5,

    /// <summary>
    /// The given database was built for a different platform (CPU type).
    /// </summary>
    DbPlatformError = -6,

    /// <summary>
    /// The given database was built for a different mode of operation.
    /// </summary>
    DbModeError = -7,

    /// <summary>
    /// A parameter passed to this function was not correctly aligned.
    /// </summary>
    BadAlign = -8,

    /// <summary>
    /// The memory allocator did not return memory suitably aligned.
    /// </summary>
    BadAlloc = -9,

    /// <summary>
    /// The scratch region was already in use.
    /// </summary>
    ScratchInUse = -10,

    /// <summary>
    /// Unsupported CPU architecture.
    /// </summary>
    ArchError = -11,

    /// <summary>
    /// Provided buffer was too small.
    /// </summary>
    InsufficientSpace = -12,

    /// <summary>
    /// Unexpected internal error.
    /// </summary>
    UnknownError = -13
}
