namespace HyperScan.Net;

/// <summary>
/// Delegate for match event callbacks.
/// </summary>
/// <param name="id">The ID number of the expression that matched.</param>
/// <param name="from">The start offset of the match (only valid if SOM was requested).</param>
/// <param name="to">The end offset of the match.</param>
/// <param name="flags">Flags associated with the match.</param>
/// <param name="context">User-defined context object.</param>
/// <returns>
/// Return 0 to continue scanning, or non-zero to terminate scanning.
/// </returns>
public delegate int MatchEventHandler(uint id, ulong from, ulong to, uint flags, object? context);

/// <summary>
/// Simplified match event handler that only receives match information.
/// </summary>
/// <param name="match">The match information.</param>
/// <param name="context">User-defined context object.</param>
/// <returns>
/// Return 0 to continue scanning, or non-zero to terminate scanning.
/// </returns>
public delegate int MatchEventHandlerSimple(HsMatch match, object? context);
