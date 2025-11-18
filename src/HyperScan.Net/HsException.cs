namespace HyperScan.Net;

/// <summary>
/// Exception thrown when a Hyperscan operation fails.
/// </summary>
public class HsException : Exception
{
    /// <summary>
    /// The error code that caused this exception.
    /// </summary>
    public HsError ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsException"/> class.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    public HsException(HsError errorCode)
        : base(GetErrorMessage(errorCode))
    {
        ErrorCode = errorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsException"/> class.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The error message.</param>
    public HsException(HsError errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsException"/> class.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public HsException(HsError errorCode, string message, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }

    private static string GetErrorMessage(HsError errorCode)
    {
        return errorCode switch
        {
            HsError.Success => "The operation completed successfully",
            HsError.Invalid => "A parameter passed to this function was invalid",
            HsError.NoMem => "A memory allocation failed",
            HsError.ScanTerminated => "The engine was terminated by callback",
            HsError.CompilerError => "The pattern compiler failed",
            HsError.DbVersionError => "Incompatible database version",
            HsError.DbPlatformError => "Incompatible database platform",
            HsError.DbModeError => "Incompatible database mode",
            HsError.BadAlign => "A parameter was not correctly aligned",
            HsError.BadAlloc => "The allocator returned misaligned memory",
            HsError.ScratchInUse => "The scratch region was already in use",
            HsError.ArchError => "Unsupported CPU architecture",
            HsError.InsufficientSpace => "Provided buffer was too small",
            HsError.UnknownError => "Unexpected internal error",
            _ => $"Unknown error code: {errorCode}"
        };
    }
}

/// <summary>
/// Exception thrown when pattern compilation fails.
/// </summary>
public class HsCompileException : HsException
{
    /// <summary>
    /// Gets the expression that failed to compile.
    /// </summary>
    public string? Expression { get; }

    /// <summary>
    /// Gets the index of the expression that failed (for multi-pattern compilation).
    /// </summary>
    public int? ExpressionIndex { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsCompileException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="expression">The expression that failed.</param>
    public HsCompileException(string message, string? expression = null)
        : base(HsError.CompilerError, message)
    {
        Expression = expression;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsCompileException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="expressionIndex">The index of the expression that failed.</param>
    /// <param name="expression">The expression that failed.</param>
    public HsCompileException(string message, int expressionIndex, string? expression = null)
        : base(HsError.CompilerError, message)
    {
        Expression = expression;
        ExpressionIndex = expressionIndex;
    }
}
