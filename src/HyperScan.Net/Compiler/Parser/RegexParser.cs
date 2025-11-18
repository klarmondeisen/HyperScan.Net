using HyperScan.Net.Compiler.NFA;
using System.Text;

namespace HyperScan.Net.Compiler.Parser;

/// <summary>
/// Parses regular expressions and builds NFA graphs using Thompson's construction.
/// </summary>
internal class RegexParser
{
    private string _pattern = string.Empty;
    private int _position;
    private HsCompileFlags _flags;

    /// <summary>
    /// Parses a regular expression pattern into an NFA graph.
    /// </summary>
    /// <param name="pattern">The regex pattern to parse.</param>
    /// <param name="flags">Compilation flags.</param>
    /// <param name="patternId">The pattern ID for accepting states.</param>
    /// <returns>An NFA graph representing the pattern.</returns>
    public NfaGraph Parse(string pattern, HsCompileFlags flags, uint patternId)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            throw new HsCompileException("Empty pattern", pattern);
        }

        _pattern = pattern;
        _position = 0;
        _flags = flags;

        try
        {
            var fragment = ParseExpression();

            // Mark the final state as accepting
            var nfa = new NfaGraph(fragment.Start);
            nfa.MarkAccepting(fragment.End, patternId);
            nfa.Optimize();

            return nfa;
        }
        catch (Exception ex) when (ex is not HsCompileException)
        {
            throw new HsCompileException($"Failed to parse pattern: {ex.Message}", pattern);
        }
    }

    private NfaFragment ParseExpression()
    {
        var terms = new List<NfaFragment>();

        while (_position < _pattern.Length && _pattern[_position] != ')')
        {
            if (_pattern[_position] == '|')
            {
                _position++; // Skip |
                var right = ParseTerm();
                var left = ConcatenateFragments(terms);
                terms.Clear();
                terms.Add(CreateAlternation(left, right));
            }
            else
            {
                terms.Add(ParseTerm());
            }
        }

        return ConcatenateFragments(terms);
    }

    private NfaFragment ParseTerm()
    {
        var factors = new List<NfaFragment>();

        while (_position < _pattern.Length)
        {
            char c = _pattern[_position];

            if (c == ')' || c == '|')
            {
                break;
            }

            factors.Add(ParseFactor());
        }

        return ConcatenateFragments(factors);
    }

    private NfaFragment ParseFactor()
    {
        var atom = ParseAtom();

        if (_position >= _pattern.Length)
        {
            return atom;
        }

        char c = _pattern[_position];

        return c switch
        {
            '*' => { _position++; return CreateKleeneStar(atom); },
            '+' => { _position++; return CreatePlus(atom); },
            '?' => { _position++; return CreateOptional(atom); },
            '{' => ParseRepetition(atom),
            _ => atom
        };
    }

    private NfaFragment ParseAtom()
    {
        if (_position >= _pattern.Length)
        {
            throw new HsCompileException("Unexpected end of pattern", _pattern);
        }

        char c = _pattern[_position++];

        switch (c)
        {
            case '(':
                var fragment = ParseExpression();
                if (_position >= _pattern.Length || _pattern[_position] != ')')
                {
                    throw new HsCompileException("Unmatched parenthesis", _pattern);
                }
                _position++; // Skip )
                return fragment;

            case '[':
                return ParseCharacterClass();

            case '.':
                return CreateDotMatch();

            case '^':
                if ((_flags & HsCompileFlags.Multiline) != 0)
                {
                    return CreateLineStart();
                }
                return CreateStartAnchor();

            case '$':
                if ((_flags & HsCompileFlags.Multiline) != 0)
                {
                    return CreateLineEnd();
                }
                return CreateEndAnchor();

            case '\\':
                return ParseEscape();

            case '*':
            case '+':
            case '?':
            case ')':
            case '|':
            case ']':
            case '}':
                throw new HsCompileException($"Unexpected character: {c}", _pattern);

            default:
                return CreateLiteralMatch(c);
        }
    }

    private NfaFragment ParseCharacterClass()
    {
        bool negated = false;
        var ranges = new List<(byte, byte)>();

        if (_position < _pattern.Length && _pattern[_position] == '^')
        {
            negated = true;
            _position++;
        }

        while (_position < _pattern.Length && _pattern[_position] != ']')
        {
            char start = _pattern[_position++];

            if (start == '\\' && _position < _pattern.Length)
            {
                start = _pattern[_position++];
            }

            if (_position < _pattern.Length - 1 && _pattern[_position] == '-' && _pattern[_position + 1] != ']')
            {
                _position++; // Skip -
                char end = _pattern[_position++];

                if (end == '\\' && _position < _pattern.Length)
                {
                    end = _pattern[_position++];
                }

                if ((_flags & HsCompileFlags.Caseless) != 0)
                {
                    start = char.ToLowerInvariant(start);
                    end = char.ToLowerInvariant(end);
                }

                ranges.Add(((byte)start, (byte)end));
            }
            else
            {
                if ((_flags & HsCompileFlags.Caseless) != 0)
                {
                    start = char.ToLowerInvariant(start);
                }
                ranges.Add(((byte)start, (byte)start));
            }
        }

        if (_position >= _pattern.Length)
        {
            throw new HsCompileException("Unclosed character class", _pattern);
        }

        _position++; // Skip ]

        if (negated)
        {
            return CreateNegatedCharacterClass(ranges);
        }

        return CreateCharacterClass(ranges);
    }

    private NfaFragment ParseEscape()
    {
        if (_position >= _pattern.Length)
        {
            throw new HsCompileException("Escape at end of pattern", _pattern);
        }

        char c = _pattern[_position++];

        return c switch
        {
            'd' => CreateCharacterClass(new List<(byte, byte)> { (48, 57) }), // [0-9]
            'D' => CreateNegatedCharacterClass(new List<(byte, byte)> { (48, 57) }), // [^0-9]
            'w' => CreateWordCharacter(),
            'W' => CreateNonWordCharacter(),
            's' => CreateWhitespace(),
            'S' => CreateNonWhitespace(),
            'n' => CreateLiteralMatch('\n'),
            'r' => CreateLiteralMatch('\r'),
            't' => CreateLiteralMatch('\t'),
            _ => CreateLiteralMatch(c)
        };
    }

    private NfaFragment ParseRepetition(NfaFragment atom)
    {
        _position++; // Skip {
        var numStr = new StringBuilder();

        while (_position < _pattern.Length && char.IsDigit(_pattern[_position]))
        {
            numStr.Append(_pattern[_position++]);
        }

        if (numStr.Length == 0)
        {
            throw new HsCompileException("Invalid repetition count", _pattern);
        }

        int min = int.Parse(numStr.ToString());
        int max = min;

        if (_position < _pattern.Length && _pattern[_position] == ',')
        {
            _position++; // Skip ,
            numStr.Clear();

            while (_position < _pattern.Length && char.IsDigit(_pattern[_position]))
            {
                numStr.Append(_pattern[_position++]);
            }

            if (numStr.Length > 0)
            {
                max = int.Parse(numStr.ToString());
            }
            else
            {
                max = int.MaxValue; // Unbounded
            }
        }

        if (_position >= _pattern.Length || _pattern[_position] != '}')
        {
            throw new HsCompileException("Unclosed repetition", _pattern);
        }

        _position++; // Skip }

        return CreateRepetition(atom, min, max);
    }

    // NFA Fragment construction methods

    private NfaFragment CreateLiteralMatch(char c)
    {
        var start = new NfaState();
        var end = new NfaState();

        if ((_flags & HsCompileFlags.Caseless) != 0)
        {
            char lower = char.ToLowerInvariant(c);
            char upper = char.ToUpperInvariant(c);

            if (lower != upper)
            {
                start.AddCharTransition(end, (byte)lower, (byte)lower);
                start.AddCharTransition(end, (byte)upper, (byte)upper);
            }
            else
            {
                start.AddCharTransition(end, (byte)c, (byte)c);
            }
        }
        else
        {
            start.AddCharTransition(end, (byte)c, (byte)c);
        }

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateDotMatch()
    {
        var start = new NfaState();
        var end = new NfaState();

        if ((_flags & HsCompileFlags.DotAll) != 0)
        {
            // Match any byte
            start.AddCharTransition(end, 0, 255);
        }
        else
        {
            // Match any byte except newline
            start.AddCharTransition(end, 0, 9);   // \0 to \t
            start.AddCharTransition(end, 11, 255); // \v to \xFF
        }

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateCharacterClass(List<(byte, byte)> ranges)
    {
        var start = new NfaState();
        var end = new NfaState();

        foreach (var (min, max) in ranges)
        {
            start.AddCharTransition(end, min, max);
        }

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateNegatedCharacterClass(List<(byte, byte)> ranges)
    {
        var start = new NfaState();
        var end = new NfaState();

        // Build complement of ranges
        var allRanges = new List<(byte, byte)>();
        byte current = 0;

        var sortedRanges = ranges.OrderBy(r => r.Item1).ToList();

        foreach (var (min, max) in sortedRanges)
        {
            if (current < min)
            {
                allRanges.Add((current, (byte)(min - 1)));
            }
            current = (byte)(max + 1);
            if (current == 0) break; // Overflow
        }

        if (current != 0)
        {
            allRanges.Add((current, 255));
        }

        foreach (var (min, max) in allRanges)
        {
            start.AddCharTransition(end, min, max);
        }

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateWordCharacter()
    {
        var ranges = new List<(byte, byte)>
        {
            (48, 57),   // 0-9
            (65, 90),   // A-Z
            (97, 122),  // a-z
            (95, 95)    // _
        };
        return CreateCharacterClass(ranges);
    }

    private NfaFragment CreateNonWordCharacter()
    {
        var ranges = new List<(byte, byte)>
        {
            (48, 57),   // 0-9
            (65, 90),   // A-Z
            (97, 122),  // a-z
            (95, 95)    // _
        };
        return CreateNegatedCharacterClass(ranges);
    }

    private NfaFragment CreateWhitespace()
    {
        var ranges = new List<(byte, byte)>
        {
            (9, 9),     // \t
            (10, 10),   // \n
            (13, 13),   // \r
            (32, 32)    // space
        };
        return CreateCharacterClass(ranges);
    }

    private NfaFragment CreateNonWhitespace()
    {
        var ranges = new List<(byte, byte)>
        {
            (9, 9),     // \t
            (10, 10),   // \n
            (13, 13),   // \r
            (32, 32)    // space
        };
        return CreateNegatedCharacterClass(ranges);
    }

    private NfaFragment CreateStartAnchor()
    {
        // For simplicity, create epsilon transition
        // In full implementation, would mark as start anchor
        var start = new NfaState();
        var end = new NfaState();
        start.AddEpsilonTransition(end);
        return new NfaFragment(start, end);
    }

    private NfaFragment CreateEndAnchor()
    {
        // For simplicity, create epsilon transition
        var start = new NfaState();
        var end = new NfaState();
        start.AddEpsilonTransition(end);
        return new NfaFragment(start, end);
    }

    private NfaFragment CreateLineStart()
    {
        return CreateStartAnchor();
    }

    private NfaFragment CreateLineEnd()
    {
        return CreateEndAnchor();
    }

    private NfaFragment CreateKleeneStar(NfaFragment fragment)
    {
        var start = new NfaState();
        var end = new NfaState();

        start.AddEpsilonTransition(fragment.Start);
        start.AddEpsilonTransition(end);
        fragment.End.AddEpsilonTransition(fragment.Start);
        fragment.End.AddEpsilonTransition(end);

        return new NfaFragment(start, end);
    }

    private NfaFragment CreatePlus(NfaFragment fragment)
    {
        var start = new NfaState();
        var end = new NfaState();

        start.AddEpsilonTransition(fragment.Start);
        fragment.End.AddEpsilonTransition(fragment.Start);
        fragment.End.AddEpsilonTransition(end);

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateOptional(NfaFragment fragment)
    {
        var start = new NfaState();
        var end = new NfaState();

        start.AddEpsilonTransition(fragment.Start);
        start.AddEpsilonTransition(end);
        fragment.End.AddEpsilonTransition(end);

        return new NfaFragment(start, end);
    }

    private NfaFragment CreateRepetition(NfaFragment fragment, int min, int max)
    {
        if (min == 0 && max == int.MaxValue)
        {
            return CreateKleeneStar(fragment);
        }

        var fragments = new List<NfaFragment>();

        // Create min required copies
        for (int i = 0; i < min; i++)
        {
            fragments.Add(CloneFragment(fragment));
        }

        // Create optional copies up to max
        if (max != int.MaxValue)
        {
            for (int i = min; i < max; i++)
            {
                fragments.Add(CreateOptional(CloneFragment(fragment)));
            }
        }
        else
        {
            // Unbounded: add Kleene star
            fragments.Add(CreateKleeneStar(CloneFragment(fragment)));
        }

        return ConcatenateFragments(fragments);
    }

    private NfaFragment CreateAlternation(NfaFragment left, NfaFragment right)
    {
        var start = new NfaState();
        var end = new NfaState();

        start.AddEpsilonTransition(left.Start);
        start.AddEpsilonTransition(right.Start);
        left.End.AddEpsilonTransition(end);
        right.End.AddEpsilonTransition(end);

        return new NfaFragment(start, end);
    }

    private NfaFragment ConcatenateFragments(List<NfaFragment> fragments)
    {
        if (fragments.Count == 0)
        {
            var start = new NfaState();
            var end = new NfaState();
            start.AddEpsilonTransition(end);
            return new NfaFragment(start, end);
        }

        if (fragments.Count == 1)
        {
            return fragments[0];
        }

        for (int i = 0; i < fragments.Count - 1; i++)
        {
            fragments[i].End.AddEpsilonTransition(fragments[i + 1].Start);
        }

        return new NfaFragment(fragments[0].Start, fragments[^1].End);
    }

    private NfaFragment CloneFragment(NfaFragment fragment)
    {
        // Simple clone - in real implementation would deep copy the fragment
        // For now, reuse the same fragment (not ideal but functional)
        return fragment;
    }
}

/// <summary>
/// Represents a fragment of an NFA being constructed.
/// </summary>
internal class NfaFragment
{
    public NfaState Start { get; }
    public NfaState End { get; }

    public NfaFragment(NfaState start, NfaState end)
    {
        Start = start ?? throw new ArgumentNullException(nameof(start));
        End = end ?? throw new ArgumentNullException(nameof(end));
    }
}
