using HyperScan.Net.Compiler.NFA;
using HyperScan.Net.Runtime;
using System.Text;

namespace HyperScan.Net;

/// <summary>
/// Provides methods for scanning data using compiled Hyperscan databases.
/// </summary>
public static class HsScanner
{
    /// <summary>
    /// Scans a block of data for patterns in the database.
    /// This is the simplest scanning mode for discrete, independent blocks of data.
    /// </summary>
    /// <param name="database">The compiled pattern database.</param>
    /// <param name="data">The data to scan.</param>
    /// <param name="scratch">Scratch space for scanning.</param>
    /// <param name="onMatch">Callback invoked for each match.</param>
    /// <param name="context">User context passed to callback.</param>
    /// <returns>0 on success, or the value returned by the callback if scanning was terminated.</returns>
    /// <exception cref="HsException">If an error occurs during scanning.</exception>
    public static int Scan(
        HsDatabase database,
        ReadOnlySpan<byte> data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        ValidateScanParameters(database, scratch, HsMode.Block);

        try
        {
            scratch.MarkInUse();
            scratch.Clear();

            var nfa = DeserializeNfa(database.Data);
            var executor = new NfaExecutor(nfa);

            var result = executor.Execute(data, onMatch ?? NoOpCallback, context);

            return result;
        }
        catch (HsException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HsException(HsError.UnknownError, $"Scan failed: {ex.Message}", ex);
        }
        finally
        {
            scratch.MarkNotInUse();
        }
    }

    /// <summary>
    /// Scans a block of data for patterns in the database.
    /// Convenience overload that accepts byte array.
    /// </summary>
    public static int Scan(
        HsDatabase database,
        byte[] data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        return Scan(database, new ReadOnlySpan<byte>(data), scratch, onMatch, context);
    }

    /// <summary>
    /// Scans a string for patterns in the database.
    /// </summary>
    public static int Scan(
        HsDatabase database,
        string data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        var bytes = Encoding.UTF8.GetBytes(data);
        return Scan(database, bytes, scratch, onMatch, context);
    }

    /// <summary>
    /// Opens a stream for scanning streaming data.
    /// </summary>
    /// <param name="database">The compiled pattern database (must be in streaming mode).</param>
    /// <returns>A new stream for scanning.</returns>
    /// <exception cref="HsException">If an error occurs.</exception>
    public static HsStream OpenStream(HsDatabase database)
    {
        if (database == null)
        {
            throw new ArgumentNullException(nameof(database));
        }

        if (database.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(database));
        }

        if ((database.Mode & HsMode.Stream) == 0)
        {
            throw new HsException(HsError.DbModeError,
                "Database must be compiled in streaming mode");
        }

        return HsStream.Open(database);
    }

    /// <summary>
    /// Scans a block of data in a stream.
    /// </summary>
    /// <param name="stream">The stream to scan in.</param>
    /// <param name="data">The data to scan.</param>
    /// <param name="scratch">Scratch space for scanning.</param>
    /// <param name="onMatch">Callback invoked for each match.</param>
    /// <param name="context">User context passed to callback.</param>
    /// <returns>0 on success, or the value returned by the callback if scanning was terminated.</returns>
    /// <exception cref="HsException">If an error occurs during scanning.</exception>
    public static int ScanStream(
        HsStream stream,
        ReadOnlySpan<byte> data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (stream.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(stream));
        }

        if (stream.IsClosed)
        {
            throw new InvalidOperationException("Stream is closed");
        }

        ValidateScanParameters(stream.Database, scratch, HsMode.Stream);

        try
        {
            scratch.MarkInUse();

            var nfa = DeserializeNfa(stream.Database.Data);
            var executor = new NfaExecutor(nfa);

            // For streaming, we would maintain state in the stream
            // For simplicity, we'll scan as a block for now
            var result = executor.Execute(data, onMatch ?? NoOpCallback, context, stream.Offset);

            stream.UpdateOffset(data.Length);

            return result;
        }
        catch (HsException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HsException(HsError.UnknownError, $"Stream scan failed: {ex.Message}", ex);
        }
        finally
        {
            scratch.MarkNotInUse();
        }
    }

    /// <summary>
    /// Scans a block of data in a stream.
    /// Convenience overload that accepts byte array.
    /// </summary>
    public static int ScanStream(
        HsStream stream,
        byte[] data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        return ScanStream(stream, new ReadOnlySpan<byte>(data), scratch, onMatch, context);
    }

    /// <summary>
    /// Closes a stream and reports any pending matches.
    /// </summary>
    /// <param name="stream">The stream to close.</param>
    /// <param name="scratch">Scratch space for scanning.</param>
    /// <param name="onMatch">Callback invoked for pending matches.</param>
    /// <param name="context">User context passed to callback.</param>
    /// <returns>0 on success, or the value returned by the callback.</returns>
    /// <exception cref="HsException">If an error occurs.</exception>
    public static int CloseStream(
        HsStream stream,
        HsScratch scratch,
        MatchEventHandler? onMatch = null,
        object? context = null)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (stream.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(stream));
        }

        ValidateScanParameters(stream.Database, scratch, HsMode.Stream);

        try
        {
            scratch.MarkInUse();

            // Report any pending matches
            // For now, just mark as closed
            stream.MarkClosed();

            return 0;
        }
        finally
        {
            scratch.MarkNotInUse();
        }
    }

    /// <summary>
    /// Scans a list of data blocks (vectored mode).
    /// </summary>
    /// <param name="database">The compiled pattern database (must be in vectored mode).</param>
    /// <param name="data">Array of data blocks to scan.</param>
    /// <param name="scratch">Scratch space for scanning.</param>
    /// <param name="onMatch">Callback invoked for each match.</param>
    /// <param name="context">User context passed to callback.</param>
    /// <returns>0 on success, or the value returned by the callback if scanning was terminated.</returns>
    /// <exception cref="HsException">If an error occurs during scanning.</exception>
    public static int ScanVector(
        HsDatabase database,
        ReadOnlySpan<byte>[] data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (data == null || data.Length == 0)
        {
            throw new ArgumentException("Data array cannot be null or empty", nameof(data));
        }

        ValidateScanParameters(database, scratch, HsMode.Vectored);

        try
        {
            scratch.MarkInUse();
            scratch.Clear();

            var nfa = DeserializeNfa(database.Data);
            var executor = new NfaExecutor(nfa);

            ulong offset = 0;

            // Scan each block sequentially
            for (int i = 0; i < data.Length; i++)
            {
                var result = executor.Execute(data[i], onMatch ?? NoOpCallback, context, offset);

                if (result != 0)
                {
                    return result;
                }

                offset += (ulong)data[i].Length;
            }

            return 0;
        }
        catch (HsException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HsException(HsError.UnknownError, $"Vector scan failed: {ex.Message}", ex);
        }
        finally
        {
            scratch.MarkNotInUse();
        }
    }

    /// <summary>
    /// Scans a list of data blocks (vectored mode).
    /// Convenience overload that accepts byte arrays.
    /// </summary>
    public static int ScanVector(
        HsDatabase database,
        byte[][] data,
        HsScratch scratch,
        MatchEventHandler? onMatch,
        object? context = null)
    {
        if (data == null || data.Length == 0)
        {
            throw new ArgumentException("Data array cannot be null or empty", nameof(data));
        }

        var spans = data.Select(d => new ReadOnlySpan<byte>(d)).ToArray();
        return ScanVector(database, spans, scratch, onMatch, context);
    }

    private static void ValidateScanParameters(HsDatabase database, HsScratch scratch, HsMode expectedMode)
    {
        if (database == null)
        {
            throw new ArgumentNullException(nameof(database));
        }

        if (scratch == null)
        {
            throw new ArgumentNullException(nameof(scratch));
        }

        if (database.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(database));
        }

        if (scratch.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(scratch));
        }

        if (expectedMode != 0 && (database.Mode & expectedMode) == 0)
        {
            throw new HsException(HsError.DbModeError,
                $"Database mode mismatch: expected {expectedMode}, got {database.Mode}");
        }
    }

    private static NfaGraph DeserializeNfa(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        // Read and validate header
        uint magic = reader.ReadUInt32();
        if (magic != 0x48535F4E) // "HS_N"
        {
            throw new HsException(HsError.DbVersionError, "Invalid database format");
        }

        uint version = reader.ReadUInt32();
        uint mode = reader.ReadUInt32();
        uint tune = reader.ReadUInt32();
        ulong features = reader.ReadUInt64();

        // Read NFA metadata
        int stateCount = reader.ReadInt32();
        int transitionCount = reader.ReadInt32();
        int acceptingCount = reader.ReadInt32();

        // Read start state ID
        int startStateId = reader.ReadInt32();

        // Create states
        var states = new NfaState[stateCount];
        for (int i = 0; i < stateCount; i++)
        {
            states[i] = new NfaState();
        }

        // Read state data
        for (int i = 0; i < stateCount; i++)
        {
            var state = states[i];

            state.IsAccepting = reader.ReadBoolean();
            int patternCount = reader.ReadInt32();

            for (int j = 0; j < patternCount; j++)
            {
                uint patternId = reader.ReadUInt32();
                state.AcceptingPatternIds.Add(patternId);
            }

            // Read transitions
            int transCount = reader.ReadInt32();

            for (int j = 0; j < transCount; j++)
            {
                bool isEpsilon = reader.ReadBoolean();
                int targetId = reader.ReadInt32();

                if (isEpsilon)
                {
                    state.AddEpsilonTransition(states[targetId]);
                }
                else
                {
                    byte minChar = reader.ReadByte();
                    byte maxChar = reader.ReadByte();
                    state.AddCharTransition(states[targetId], minChar, maxChar);
                }
            }
        }

        var nfa = new NfaGraph(states[startStateId]);
        return nfa;
    }

    private static int NoOpCallback(uint id, ulong from, ulong to, uint flags, object? context)
    {
        return 0;
    }
}
