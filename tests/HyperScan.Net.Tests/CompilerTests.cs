using Xunit;

namespace HyperScan.Net.Tests;

public class CompilerTests
{
    [Fact]
    public void Compile_SimpleLiteral_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.Compile("hello", HsCompileFlags.None, HsMode.Block);

        // Assert
        Assert.NotNull(db);
        Assert.Equal(HsMode.Block, db.Mode);
        Assert.False(db.IsDisposed);
    }

    [Fact]
    public void Compile_CaseInsensitive_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.Compile("hello", HsCompileFlags.Caseless, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void Compile_WithDot_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.Compile("h.llo", HsCompileFlags.None, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void Compile_WithKleeneStar_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.Compile("a*b", HsCompileFlags.None, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void Compile_WithCharacterClass_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.Compile("[a-z]+", HsCompileFlags.None, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void CompileMulti_MultiplePatterns_Success()
    {
        // Arrange
        var patterns = new[] { "hello", "world", "foo" };
        var ids = new uint[] { 1, 2, 3 };

        // Act
        using var db = HsCompiler.CompileMulti(patterns, null, ids, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void CompileLiteral_EscapesMetachars_Success()
    {
        // Arrange & Act
        using var db = HsCompiler.CompileLiteral("test.*pattern", HsCompileFlags.None, HsMode.Block);

        // Assert
        Assert.NotNull(db);
    }

    [Fact]
    public void Compile_InvalidPattern_ThrowsException()
    {
        // Arrange & Act & Assert
        Assert.Throws<HsCompileException>(() =>
            HsCompiler.Compile("(unclosed", HsCompileFlags.None, HsMode.Block));
    }

    [Fact]
    public void Compile_EmptyPattern_ThrowsException()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() =>
            HsCompiler.Compile("", HsCompileFlags.None, HsMode.Block));
    }

    [Fact]
    public void GetExpressionInfo_ValidPattern_ReturnsInfo()
    {
        // Arrange & Act
        var info = HsCompiler.GetExpressionInfo("hello.*world", HsCompileFlags.None);

        // Assert
        Assert.NotNull(info);
        Assert.Contains("Expression:", info);
        Assert.Contains("NFA States:", info);
    }
}
