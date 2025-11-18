using Xunit;

namespace HyperScan.Net.Tests;

public class StreamingTests
{
    [Fact]
    public void OpenStream_StreamingDatabase_Success()
    {
        // Arrange
        using var db = HsCompiler.Compile("hello", HsCompileFlags.None, HsMode.Stream);

        // Act
        using var stream = HsScanner.OpenStream(db);

        // Assert
        Assert.NotNull(stream);
        Assert.False(stream.IsClosed);
        Assert.False(stream.IsDisposed);
    }

    [Fact]
    public void OpenStream_BlockDatabase_ThrowsException()
    {
        // Arrange
        using var db = HsCompiler.Compile("hello", HsCompileFlags.None, HsMode.Block);

        // Act & Assert
        Assert.Throws<HsException>(() => HsScanner.OpenStream(db));
    }

    [Fact]
    public void ScanStream_MultipleBlocks_FindsMatch()
    {
        // Arrange
        using var db = HsCompiler.Compile("hello", HsCompileFlags.None, HsMode.Stream);
        using var stream = HsScanner.OpenStream(db);
        using var scratch = HsScratch.Allocate(db);
        var matches = new List<HsMatch>();

        int OnMatch(uint id, ulong from, ulong to, uint flags, object? context)
        {
            matches.Add(new HsMatch(id, from, to, flags));
            return 0;
        }

        // Act
        HsScanner.ScanStream(stream, "hel", scratch, OnMatch);
        HsScanner.ScanStream(stream, "lo", scratch, OnMatch);
        HsScanner.CloseStream(stream, scratch, OnMatch);

        // Assert
        Assert.True(matches.Count > 0);
    }

    [Fact]
    public void StreamCopy_CreatesIndependentCopy()
    {
        // Arrange
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Stream);
        using var stream1 = HsScanner.OpenStream(db);
        using var scratch = HsScratch.Allocate(db);

        HsScanner.ScanStream(stream1, "tes", scratch, null);

        // Act
        using var stream2 = stream1.Copy();

        // Assert
        Assert.NotNull(stream2);
        Assert.NotEqual(stream1, stream2);
        Assert.Equal(stream1.Offset, stream2.Offset);
    }

    [Fact]
    public void StreamReset_ClearsState()
    {
        // Arrange
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Stream);
        using var stream = HsScanner.OpenStream(db);
        using var scratch = HsScratch.Allocate(db);

        HsScanner.ScanStream(stream, "test", scratch, null);
        var offsetBefore = stream.Offset;

        // Act
        stream.Reset();

        // Assert
        Assert.Equal(0ul, stream.Offset);
    }

    [Fact]
    public void StreamCompress_CanDecompress()
    {
        // Arrange
        using var db = HsCompiler.Compile("test", HsCompileFlags.None, HsMode.Stream);
        using var stream = HsScanner.OpenStream(db);
        using var scratch = HsScratch.Allocate(db);

        HsScanner.ScanStream(stream, "test", scratch, null);

        // Act
        var compressed = stream.Compress();
        using var stream2 = HsScanner.OpenStream(db);
        stream2.Expand(compressed);

        // Assert
        Assert.Equal(stream.Offset, stream2.Offset);
    }
}
