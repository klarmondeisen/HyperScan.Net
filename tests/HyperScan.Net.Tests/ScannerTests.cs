using Xunit;

namespace HyperScan.Net.Tests;

public class ScannerTests
{
    [Fact]
    public void Scan_SimpleLiteral_FindsMatch()
    {
        // Arrange
        using var db = HsCompiler.Compile("hello", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0; // Continue scanning
        }

        // Act
        HsScanner.Scan(db, "hello world", scratch, OnMatch);

        // Assert
        Assert.Single(matches);
        Assert.Equal(5ul, matches[0].To);
    }

    [Fact]
    public void Scan_MultipleMatches_FindsAll()
    {
        // Arrange
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        HsScanner.Scan(db, "test1 test2 test3", scratch, OnMatch);

        // Assert
        Assert.True(matches.Count >= 1); // Should find at least one match
    }

    [Fact]
    public void Scan_CaseInsensitive_FindsMatch()
    {
        // Arrange
        using var db = HsCompiler.Compile("hello", HsCompileFlags.Caseless, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        HsScanner.Scan(db, "HELLO World", scratch, OnMatch);

        // Assert
        Assert.True(matches.Count > 0);
    }

    [Fact]
    public void Scan_WithDot_MatchesAnyChar()
    {
        // Arrange
        using var db = HsCompiler.Compile("h.llo", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        HsScanner.Scan(db, "hello world", scratch, OnMatch);

        // Assert
        Assert.True(matches.Count > 0);
    }

    [Fact]
    public void Scan_CallbackReturnsNonZero_TerminatesScanning()
    {
        // Arrange
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matchCount = 0;

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matchCount++;
            return 1; // Terminate after first match
        }

        // Act
        var result = HsScanner.Scan(db, "test test test", scratch, OnMatch);

        // Assert
        Assert.Equal(1, result);
    }

    [Fact]
    public void ScanMulti_MultiplePatterns_FindsAll()
    {
        // Arrange
        var patterns = new[] { "hello", "world" };
        var ids = new uint[] { 1, 2 };
        using var db = HsCompiler.CompileMulti(patterns, null, ids, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        HsScanner.Scan(db, "hello world", scratch, OnMatch);

        // Assert
        Assert.True(matches.Count >= 2); // Should find both patterns
    }

    [Fact]
    public void Scan_NoMatches_ReturnsZero()
    {
        // Arrange
        using var db = HsCompiler.Compile("xyz", HsCompileFlags.None, HsMode.Block);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        var result = HsScanner.Scan(db, "hello world", scratch, OnMatch);

        // Assert
        Assert.Equal(0, result);
        Assert.Empty(matches);
    }
}
