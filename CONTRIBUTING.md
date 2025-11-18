# Contributing to HyperScan.Net

Thank you for your interest in contributing to HyperScan.Net! This document provides guidelines and information for contributors.

## Getting Started

1. Fork the repository
2. Clone your fork: `git clone https://github.com/YOUR_USERNAME/HyperScan.Net.git`
3. Create a feature branch: `git checkout -b feature/your-feature-name`
4. Make your changes
5. Test your changes: `dotnet test`
6. Commit your changes: `git commit -m "Add feature X"`
7. Push to your fork: `git push origin feature/your-feature-name`
8. Create a Pull Request

## Development Setup

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022, Visual Studio Code, or JetBrains Rider (optional)

### Building the Project

```bash
# Build the solution
dotnet build

# Run tests
dotnet test

# Run examples
cd examples/HyperScan.Net.Examples
dotnet run
```

## Code Style

- Follow standard C# coding conventions
- Use meaningful variable and method names
- Add XML documentation comments to public APIs
- Keep methods focused and concise
- Use modern C# features where appropriate (nullable references, pattern matching, etc.)

## Testing

- Add unit tests for all new features
- Ensure all tests pass before submitting PR
- Aim for high code coverage
- Test edge cases and error conditions

## Areas for Contribution

### High Priority

1. **Performance Optimizations**
   - SIMD optimizations using System.Runtime.Intrinsics
   - Memory allocation improvements
   - NFA execution optimizations

2. **Additional Regex Features**
   - Lookahead/lookbehind assertions
   - Backreferences
   - Named capture groups
   - Additional escape sequences

3. **DFA Construction**
   - Convert NFA to DFA for optimization
   - Minimize DFA states
   - Hybrid NFA/DFA execution

4. **Advanced Features**
   - Start-of-match (SOM) tracking
   - Match boundaries
   - Extended parameters support

### Medium Priority

1. **Documentation**
   - API documentation improvements
   - More examples
   - Performance benchmarks
   - Architecture documentation

2. **Testing**
   - More comprehensive test cases
   - Performance benchmarks
   - Fuzzing tests
   - Compatibility tests with original Hyperscan

3. **Tooling**
   - Pattern analyzer/debugger
   - Performance profiler
   - Pattern optimization suggestions

### Low Priority

1. **Platform-Specific Optimizations**
   - ARM NEON support
   - Platform-specific SIMD paths

2. **Additional APIs**
   - Async scanning APIs
   - Streaming helpers
   - Pattern composition utilities

## Pull Request Guidelines

1. **Description**: Clearly describe what your PR does and why
2. **Tests**: Include tests for new functionality
3. **Documentation**: Update README and XML docs as needed
4. **Commits**: Use clear, descriptive commit messages
5. **Code Review**: Be responsive to feedback and questions

## Commit Message Format

```
<type>: <short summary>

<detailed description (optional)>

<breaking changes (optional)>
```

Types:
- `feat`: New feature
- `fix`: Bug fix
- `perf`: Performance improvement
- `refactor`: Code refactoring
- `test`: Adding or updating tests
- `docs`: Documentation changes
- `chore`: Maintenance tasks

Example:
```
feat: Add support for lookahead assertions

Implements positive and negative lookahead assertions (?=...) and (?!...)
in the regex parser and NFA builder.

Closes #123
```

## Performance Considerations

When contributing performance improvements:

1. Include benchmarks showing the improvement
2. Test on multiple platforms (Windows/Linux/macOS)
3. Consider memory usage as well as speed
4. Document any trade-offs

## Questions?

- Open an issue for questions about contributing
- Check existing issues and PRs for similar discussions
- Refer to the original Hyperscan documentation for reference

## Code of Conduct

Be respectful, inclusive, and professional in all interactions. We're all here to learn and improve the project together.

## License

By contributing to HyperScan.Net, you agree that your contributions will be licensed under the BSD 3-Clause License.
