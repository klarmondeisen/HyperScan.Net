using HyperScan.Net.Compiler.NFA;
using HyperScan.Net.Compiler.Parser;
using System.Text;

namespace HyperScan.Net;

/// <summary>
/// Provides methods for compiling regular expression patterns into Hyperscan databases.
/// </summary>
public static class HsCompiler
{
    private const string Version = "1.0.0";

    /// <summary>
    /// Compiles a single regular expression into a pattern database.
    /// </summary>
    /// <param name="expression">The regular expression to compile.</param>
    /// <param name="flags">Flags that modify the behavior of the expression.</param>
    /// <param name="mode">The scanning mode (block, streaming, or vectored).</param>
    /// <param name="platform">Platform information for cross-platform compilation (null for current platform).</param>
    /// <returns>A compiled pattern database.</returns>
    /// <exception cref="HsCompileException">If compilation fails.</exception>
    public static HsDatabase Compile(
        string expression,
        HsCompileFlags flags = HsCompileFlags.None,
        HsMode mode = HsMode.Block,
        HsPlatformInfo? platform = null)
    {
        if (string.IsNullOrEmpty(expression))
        {
            throw new ArgumentException("Expression cannot be null or empty", nameof(expression));
        }

        ValidateMode(mode);

        platform ??= HsPlatformInfo.GetCurrentPlatform();

        try
        {
            var parser = new RegexParser();
            var nfa = parser.Parse(expression, flags, 0);

            var database = BuildDatabase(new[] { nfa }, mode, platform);
            return database;
        }
        catch (HsCompileException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HsCompileException($"Compilation failed: {ex.Message}", expression);
        }
    }

    /// <summary>
    /// Compiles multiple regular expressions into a single pattern database.
    /// All patterns will be scanned for simultaneously.
    /// </summary>
    /// <param name="expressions">Array of regular expressions to compile.</param>
    /// <param name="flags">Array of flags for each expression.</param>
    /// <param name="ids">Array of IDs for each expression.</param>
    /// <param name="mode">The scanning mode (block, streaming, or vectored).</param>
    /// <param name="platform">Platform information for cross-platform compilation (null for current platform).</param>
    /// <returns>A compiled pattern database.</returns>
    /// <exception cref="HsCompileException">If compilation fails.</exception>
    public static HsDatabase CompileMulti(
        string[] expressions,
        HsCompileFlags[]? flags = null,
        uint[]? ids = null,
        HsMode mode = HsMode.Block,
        HsPlatformInfo? platform = null)
    {
        if (expressions == null || expressions.Length == 0)
        {
            throw new ArgumentException("Expressions array cannot be null or empty", nameof(expressions));
        }

        ValidateMode(mode);

        platform ??= HsPlatformInfo.GetCurrentPlatform();

        // Default flags and IDs if not provided
        flags ??= new HsCompileFlags[expressions.Length];
        ids ??= Enumerable.Range(0, expressions.Length).Select(i => (uint)i).ToArray();

        if (flags.Length != expressions.Length)
        {
            throw new ArgumentException("Flags array length must match expressions array length");
        }

        if (ids.Length != expressions.Length)
        {
            throw new ArgumentException("IDs array length must match expressions array length");
        }

        var nfaGraphs = new List<NfaGraph>();
        var parser = new RegexParser();

        for (int i = 0; i < expressions.Length; i++)
        {
            try
            {
                var nfa = parser.Parse(expressions[i], flags[i], ids[i]);
                nfaGraphs.Add(nfa);
            }
            catch (HsCompileException ex)
            {
                throw new HsCompileException(
                    $"Expression {i}: {ex.Message}",
                    i,
                    expressions[i]);
            }
            catch (Exception ex)
            {
                throw new HsCompileException(
                    $"Expression {i}: Compilation failed: {ex.Message}",
                    i,
                    expressions[i]);
            }
        }

        return BuildDatabase(nfaGraphs, mode, platform);
    }

    /// <summary>
    /// Compiles pure literal patterns (no regex metacharacters).
    /// Optimized for literal string matching.
    /// </summary>
    /// <param name="literal">The literal string to match.</param>
    /// <param name="flags">Flags that modify the behavior.</param>
    /// <param name="mode">The scanning mode.</param>
    /// <param name="platform">Platform information.</param>
    /// <returns>A compiled pattern database.</returns>
    public static HsDatabase CompileLiteral(
        string literal,
        HsCompileFlags flags = HsCompileFlags.None,
        HsMode mode = HsMode.Block,
        HsPlatformInfo? platform = null)
    {
        if (string.IsNullOrEmpty(literal))
        {
            throw new ArgumentException("Literal cannot be null or empty", nameof(literal));
        }

        // Escape all regex metacharacters
        var escaped = EscapeRegexMetachars(literal);
        return Compile(escaped, flags, mode, platform);
    }

    /// <summary>
    /// Compiles multiple pure literal patterns.
    /// </summary>
    /// <param name="literals">Array of literal strings to match.</param>
    /// <param name="flags">Array of flags for each literal.</param>
    /// <param name="ids">Array of IDs for each literal.</param>
    /// <param name="mode">The scanning mode.</param>
    /// <param name="platform">Platform information.</param>
    /// <returns>A compiled pattern database.</returns>
    public static HsDatabase CompileLiteralMulti(
        string[] literals,
        HsCompileFlags[]? flags = null,
        uint[]? ids = null,
        HsMode mode = HsMode.Block,
        HsPlatformInfo? platform = null)
    {
        if (literals == null || literals.Length == 0)
        {
            throw new ArgumentException("Literals array cannot be null or empty", nameof(literals));
        }

        var escaped = literals.Select(EscapeRegexMetachars).ToArray();
        return CompileMulti(escaped, flags, ids, mode, platform);
    }

    /// <summary>
    /// Gets information about a regular expression without compiling it.
    /// </summary>
    /// <param name="expression">The expression to analyze.</param>
    /// <param name="flags">Flags that modify the behavior.</param>
    /// <returns>Information string about the expression.</returns>
    public static string GetExpressionInfo(string expression, HsCompileFlags flags = HsCompileFlags.None)
    {
        if (string.IsNullOrEmpty(expression))
        {
            throw new ArgumentException("Expression cannot be null or empty", nameof(expression));
        }

        try
        {
            var parser = new RegexParser();
            var nfa = parser.Parse(expression, flags, 0);

            var sb = new StringBuilder();
            sb.AppendLine($"Expression: {expression}");
            sb.AppendLine($"Flags: {flags}");
            sb.AppendLine($"NFA States: {nfa.StateCount}");
            sb.AppendLine($"NFA Transitions: {nfa.TransitionCount}");
            sb.AppendLine($"Accepting States: {nfa.AcceptingStates.Count}");

            return sb.ToString();
        }
        catch (Exception ex)
        {
            throw new HsCompileException($"Failed to analyze expression: {ex.Message}", expression);
        }
    }

    private static void ValidateMode(HsMode mode)
    {
        var baseMode = mode & (HsMode.Block | HsMode.Stream | HsMode.Vectored);

        if (baseMode == 0 || (baseMode & (baseMode - 1)) != 0)
        {
            throw new ArgumentException(
                "Mode must specify exactly one of: Block, Stream, or Vectored",
                nameof(mode));
        }
    }

    private static HsDatabase BuildDatabase(IEnumerable<NfaGraph> nfas, HsMode mode, HsPlatformInfo platform)
    {
        // Merge all NFAs into a single graph for multi-pattern matching
        var mergedNfa = new NfaGraph();

        foreach (var nfa in nfas)
        {
            mergedNfa.Merge(nfa);
        }

        mergedNfa.Optimize();

        // Serialize the NFA to bytes
        var data = SerializeNfa(mergedNfa, mode, platform);

        return new HsDatabase(data, mode, platform, Version);
    }

    private static byte[] SerializeNfa(NfaGraph nfa, HsMode mode, HsPlatformInfo platform)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        // Write header
        writer.Write((uint)0x48535F4E); // "HS_N" magic
        writer.Write((uint)1); // Format version
        writer.Write((uint)mode);
        writer.Write((uint)platform.Tune);
        writer.Write((ulong)platform.CpuFeatures);

        // Write NFA metadata
        writer.Write(nfa.StateCount);
        writer.Write(nfa.TransitionCount);
        writer.Write(nfa.AcceptingStates.Count);

        // Create state ID mapping
        var stateIds = new Dictionary<NfaState, int>();
        for (int i = 0; i < nfa.States.Count; i++)
        {
            stateIds[nfa.States[i]] = i;
        }

        // Write start state
        writer.Write(stateIds[nfa.StartState]);

        // Write states
        foreach (var state in nfa.States)
        {
            writer.Write(state.IsAccepting);
            writer.Write(state.AcceptingPatternIds.Count);

            foreach (var patternId in state.AcceptingPatternIds)
            {
                writer.Write(patternId);
            }

            // Write transitions
            writer.Write(state.Transitions.Count);

            foreach (var transition in state.Transitions)
            {
                writer.Write(transition.IsEpsilon);
                writer.Write(stateIds[transition.Target]);

                if (!transition.IsEpsilon)
                {
                    writer.Write(transition.MinChar);
                    writer.Write(transition.MaxChar);
                }
            }
        }

        return ms.ToArray();
    }

    private static string EscapeRegexMetachars(string literal)
    {
        var metachars = new[] { '.', '*', '+', '?', '|', '(', ')', '[', ']', '{', '}', '^', '$', '\\' };
        var sb = new StringBuilder(literal.Length * 2);

        foreach (char c in literal)
        {
            if (metachars.Contains(c))
            {
                sb.Append('\\');
            }
            sb.Append(c);
        }

        return sb.ToString();
    }
}
