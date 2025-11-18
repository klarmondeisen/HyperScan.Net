# HyperScan.Net

A pure C# port of Intel Hyperscan - a high-performance regular expression matching library.

## Features

- **Pure C# Implementation**: No native dependencies, fully managed code
- **High Performance**: NFA/DFA-based pattern matching with optimizations
- **Multiple Scanning Modes**:
  - **Block Mode**: Scan discrete, independent data blocks
  - **Streaming Mode**: Scan continuous data streams with state preservation
  - **Vectored Mode**: Scan non-contiguous data blocks
- **Rich Pattern Support**:
  - Regular expressions with standard syntax
  - Character classes and ranges
  - Quantifiers (*, +, ?, {n,m})
  - Alternation and grouping
  - Case-insensitive matching
  - UTF-8 support
- **Multi-Pattern Matching**: Compile and scan multiple patterns simultaneously
- **Resource Management**: IDisposable pattern for proper cleanup

## Installation

```bash
dotnet add package HyperScan.Net
```

## Quick Start

### Simple Literal Matching

```csharp
using HyperScan.Net;

// Compile a pattern
using var db = HsCompiler.CompileLiteral("hello", HsCompileFlags.None, HsMode.Block);
using var scratch = HsScratch.Allocate(db);

// Scan some data
var matches = new List<HsMatch>();
HsScanner.Scan(db, "hello world", scratch, (id, from, to, flags, ctx) =>
{
    matches.Add(new HsMatch(id, from, to, flags));
    return 0; // Continue scanning
});

Console.WriteLine($"Found {matches.Count} match(es)");
```

### Regular Expression Matching

```csharp
// Compile a regex pattern
using var db = HsCompiler.Compile("[0-9]+", HsCompileFlags.None, HsMode.Block);
using var scratch = HsScratch.Allocate(db);

// Find all numbers
HsScanner.Scan(db, "Numbers: 123, 456, 789", scratch, (id, from, to, flags, ctx) =>
{
    Console.WriteLine($"Match at offset {to}");
    return 0;
});
```

### Multiple Patterns

```csharp
// Compile multiple patterns
var patterns = new[] { "error", "warning", "info" };
var ids = new uint[] { 1, 2, 3 };

using var db = HsCompiler.CompileMulti(patterns, null, ids, HsMode.Block);
using var scratch = HsScratch.Allocate(db);

// Scan for all patterns simultaneously
HsScanner.Scan(db, "ERROR: disk full. WARNING: memory low.", scratch,
    (id, from, to, flags, ctx) =>
{
    var level = id switch { 1 => "error", 2 => "warning", 3 => "info", _ => "unknown" };
    Console.WriteLine($"Found {level} at offset {to}");
    return 0;
});
```

### Streaming Mode

```csharp
// Compile in streaming mode
using var db = HsCompiler.Compile("pattern", HsCompileFlags.None, HsMode.Stream);
using var stream = HsScanner.OpenStream(db);
using var scratch = HsScratch.Allocate(db);

// Scan data in chunks
HsScanner.ScanStream(stream, "this is a pat", scratch, OnMatch);
HsScanner.ScanStream(stream, "tern in the data", scratch, OnMatch);
HsScanner.CloseStream(stream, scratch, OnMatch);
```

### Case-Insensitive Matching

```csharp
using var db = HsCompiler.Compile("hello", HsCompileFlags.Caseless, HsMode.Block);
using var scratch = HsScratch.Allocate(db);

// Matches: "hello", "HELLO", "Hello", etc.
HsScanner.Scan(db, "HELLO world", scratch, OnMatch);
```

## API Overview

### Compilation

- `HsCompiler.Compile()` - Compile a single regex pattern
- `HsCompiler.CompileMulti()` - Compile multiple patterns
- `HsCompiler.CompileLiteral()` - Compile literal strings (optimized)
- `HsCompiler.CompileLiteralMulti()` - Compile multiple literals
- `HsCompiler.GetExpressionInfo()` - Get pattern information without compiling

### Scanning

#### Block Mode
- `HsScanner.Scan()` - Scan a single data block

#### Streaming Mode
- `HsScanner.OpenStream()` - Open a new stream
- `HsScanner.ScanStream()` - Scan data in a stream
- `HsScanner.CloseStream()` - Close a stream
- `HsStream.Reset()` - Reset stream to initial state
- `HsStream.Copy()` - Create a copy of stream state
- `HsStream.Compress()` - Compress stream for storage
- `HsStream.Expand()` - Expand compressed stream

#### Vectored Mode
- `HsScanner.ScanVector()` - Scan multiple non-contiguous blocks

### Resource Management

- `HsScratch.Allocate()` - Allocate scratch space for scanning
- `HsScratch.Clone()` - Clone scratch for multi-threading
- `HsDatabase.Serialize()` - Serialize compiled database
- `HsDatabase.Deserialize()` - Deserialize database

## Compilation Flags

| Flag | Description |
|------|-------------|
| `None` | No special behavior |
| `Caseless` | Case-insensitive matching |
| `DotAll` | `.` matches newlines |
| `Multiline` | `^` and `$` match line boundaries |
| `SingleMatch` | Report only first match per pattern |
| `AllowEmpty` | Allow patterns that match empty strings |
| `Utf8` | Treat pattern as UTF-8 |
| `Ucp` | Use Unicode properties |

## Scanning Modes

### Block Mode (`HsMode.Block`)
- Best for: Independent, discrete data blocks
- Memory: No state preservation between scans
- Performance: Fastest for single blocks

### Streaming Mode (`HsMode.Stream`)
- Best for: Continuous data streams, cross-block patterns
- Memory: Maintains state between scans
- Performance: Slight overhead for state management

### Vectored Mode (`HsMode.Vectored`)
- Best for: Non-contiguous memory blocks (scatter-gather)
- Memory: No state preservation
- Performance: More efficient than copying to contiguous buffer

## Thread Safety

- **Databases**: Thread-safe (read-only after compilation)
- **Scratch spaces**: NOT thread-safe (one per thread required)
- **Streams**: NOT thread-safe (one per thread if needed)

Use `HsScratch.Clone()` to create per-thread scratch spaces:

```csharp
using var db = HsCompiler.Compile("pattern", HsCompileFlags.None, HsMode.Block);
using var scratchMaster = HsScratch.Allocate(db);

// In each thread:
using var scratchThread = scratchMaster.Clone();
HsScanner.Scan(db, data, scratchThread, OnMatch);
```

## Performance Tips

1. **Reuse Resources**: Allocate databases and scratch spaces once, reuse many times
2. **Choose Appropriate Mode**: Block mode is fastest for independent data
3. **Batch Compilation**: Use `CompileMulti()` for multiple patterns
4. **Literal Optimization**: Use `CompileLiteral()` for non-regex strings
5. **Scratch Cloning**: Clone scratch spaces instead of reallocating

## Pattern Syntax

HyperScan.Net supports standard regular expression syntax:

- **Literals**: `hello`, `world`
- **Character classes**: `[a-z]`, `[0-9]`, `[^abc]`
- **Quantifiers**: `*`, `+`, `?`, `{n}`, `{n,}`, `{n,m}`
- **Anchors**: `^`, `$` (with Multiline flag)
- **Alternation**: `foo|bar`
- **Grouping**: `(pattern)`
- **Escapes**: `\d`, `\w`, `\s`, `\n`, `\t`, etc.
- **Dot**: `.` (matches any character, or all with DotAll flag)

## Architecture

HyperScan.Net uses a two-phase architecture:

1. **Compilation Phase**:
   - Parse regex patterns
   - Build NFA (Non-deterministic Finite Automaton) graphs
   - Optimize and serialize to database

2. **Runtime Phase**:
   - Deserialize NFA from database
   - Execute NFA on input data
   - Report matches via callbacks

## Examples

See the `examples/HyperScan.Net.Examples` project for comprehensive examples:

- Simple literal matching
- Multiple patterns
- Regular expressions
- Case-insensitive matching
- Streaming mode
- Vectored mode

Run examples:
```bash
cd examples/HyperScan.Net.Examples
dotnet run
```

## Testing

Run unit tests:
```bash
cd tests/HyperScan.Net.Tests
dotnet test
```

## Limitations

This is a pure C# port with the following differences from original Hyperscan:

- **SIMD**: Limited SIMD optimizations compared to native Hyperscan
- **Pattern Support**: Core regex features implemented, some advanced features pending
- **Performance**: Slower than native Hyperscan but still high-performance for C#
- **Platform**: Cross-platform (runs on any .NET 8.0+ platform)

## Contributing

Contributions are welcome! Areas for improvement:

- Additional regex features
- Performance optimizations
- SIMD enhancements
- DFA construction for pattern optimization
- Extended pattern syntax

## License

BSD 3-Clause License (same as original Hyperscan)

## Acknowledgments

This project is a C# port of [Intel Hyperscan](https://github.com/intel/hyperscan), a high-performance regex matching library originally developed by Intel.

## Resources

- [Original Hyperscan Documentation](https://intel.github.io/hyperscan/dev-reference/)
- [Hyperscan GitHub Repository](https://github.com/intel/hyperscan)
- [Regular Expression Reference](https://www.regular-expressions.info/)

## Version

Current version: 1.0.0

## Support

For issues, questions, or contributions, please visit the GitHub repository.
