using HyperScan.Net;
using System.Text;

namespace HyperScan.Net.Examples;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("HyperScan.Net Examples");
        Console.WriteLine("======================\n");

        // Run all examples
        Example1_SimpleLiteralMatching();
        Example2_MultiplePatterns();
        Example3_RegexPatterns();
        Example4_CaseInsensitive();
        Example5_StreamingMode();
        Example6_VectoredMode();

        Console.WriteLine("\nAll examples completed!");
    }

    static void Example1_SimpleLiteralMatching()
    {
        Console.WriteLine("Example 1: Simple Literal Matching");
        Console.WriteLine("-----------------------------------");

        // Compile a simple literal pattern
        using var db = HsCompiler.CompileLiteral("hello", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);

        var text = "hello world, hello everyone!";
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0; // Continue scanning
        }

        HsScanner.Scan(db, text, scratch, OnMatch);

        Console.WriteLine($"Text: {text}");
        Console.WriteLine($"Found {matches.Count} match(es):");
        foreach (var match in matches)
        {
            Console.WriteLine($"  - Match at offset {match.To}");
        }
        Console.WriteLine();
    }

    static void Example2_MultiplePatterns()
    {
        Console.WriteLine("Example 2: Multiple Patterns");
        Console.WriteLine("----------------------------");

        // Compile multiple patterns
        var patterns = new[] { "error", "warning", "info" };
        var ids = new uint[] { 1, 2, 3 };

        using var db = HsCompiler.CompileMulti(patterns, null, ids, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);

        var text = "ERROR: something went wrong. WARNING: check this. INFO: all good.";
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        HsScanner.Scan(db, text, scratch, OnMatch);

        Console.WriteLine($"Text: {text}");
        Console.WriteLine($"Found {matches.Count} match(es):");
        foreach (var match in matches)
        {
            var patternName = match.Id switch
            {
                1 => "error",
                2 => "warning",
                3 => "info",
                _ => "unknown"
            };
            Console.WriteLine($"  - Pattern '{patternName}' (ID {match.Id}) at offset {match.To}");
        }
        Console.WriteLine();
    }

    static void Example3_RegexPatterns()
    {
        Console.WriteLine("Example 3: Regular Expression Patterns");
        Console.WriteLine("--------------------------------------");

        // Compile a regex pattern
        using var db = HsCompiler.Compile("[0-9]+", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);

        var text = "The numbers are 123, 456, and 789.";
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        HsScanner.Scan(db, text, scratch, OnMatch);

        Console.WriteLine($"Text: {text}");
        Console.WriteLine($"Pattern: [0-9]+ (digits)");
        Console.WriteLine($"Found {matches.Count} match(es):");
        foreach (var match in matches)
        {
            Console.WriteLine($"  - Match ending at offset {match.To}");
        }
        Console.WriteLine();
    }

    static void Example4_CaseInsensitive()
    {
        Console.WriteLine("Example 4: Case-Insensitive Matching");
        Console.WriteLine("------------------------------------");

        // Compile with case-insensitive flag
        using var db = HsCompiler.Compile("hello", HsCompileFlags.Caseless, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);

        var text = "HELLO, Hello, hello, HeLLo";
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        HsScanner.Scan(db, text, scratch, OnMatch);

        Console.WriteLine($"Text: {text}");
        Console.WriteLine($"Pattern: 'hello' (case-insensitive)");
        Console.WriteLine($"Found {matches.Count} match(es)");
        Console.WriteLine();
    }

    static void Example5_StreamingMode()
    {
        Console.WriteLine("Example 5: Streaming Mode");
        Console.WriteLine("-------------------------");

        // Compile in streaming mode
        using var db = HsCompiler.Compile("pattern", HsCompileFlags.None, HsMode.Stream);
        using var stream = HsScanner.OpenStream(db);
        using var scratch = HsScratch.Allocate(db);

        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Scan data in chunks (simulating streaming)
        Console.WriteLine("Scanning data in chunks:");
        HsScanner.ScanStream(stream, "this is a pat", scratch, OnMatch);
        Console.WriteLine("  - Scanned chunk 1");

        HsScanner.ScanStream(stream, "tern in the stream", scratch, OnMatch);
        Console.WriteLine("  - Scanned chunk 2");

        HsScanner.CloseStream(stream, scratch, OnMatch);
        Console.WriteLine("  - Stream closed");

        Console.WriteLine($"Found {matches.Count} match(es) across chunks");
        Console.WriteLine();
    }

    static void Example6_VectoredMode()
    {
        Console.WriteLine("Example 6: Vectored Mode");
        Console.WriteLine("------------------------");

        // Compile in vectored mode
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Vectored);
        using var scratch = HsScratch.Allocate(db);

        // Multiple non-contiguous data blocks
        var blocks = new[]
        {
            Encoding.UTF8.GetBytes("first test block, "),
            Encoding.UTF8.GetBytes("second block, "),
            Encoding.UTF8.GetBytes("third test block")
        };

        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        HsScanner.ScanVector(db, blocks, scratch, OnMatch);

        Console.WriteLine($"Scanned {blocks.Length} blocks");
        Console.WriteLine($"Found {matches.Count} match(es) across all blocks");
        Console.WriteLine();
    }
}
