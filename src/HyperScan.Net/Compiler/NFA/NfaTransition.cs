namespace HyperScan.Net.Compiler.NFA;

/// <summary>
/// Represents a transition in an NFA.
/// </summary>
internal class NfaTransition
{
    /// <summary>
    /// The target state of this transition.
    /// </summary>
    public NfaState Target { get; }

    /// <summary>
    /// Whether this is an epsilon transition (no character consumed).
    /// </summary>
    public bool IsEpsilon { get; }

    /// <summary>
    /// Minimum character value for this transition (inclusive).
    /// </summary>
    public byte MinChar { get; }

    /// <summary>
    /// Maximum character value for this transition (inclusive).
    /// </summary>
    public byte MaxChar { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NfaTransition"/> class for epsilon transition.
    /// </summary>
    /// <param name="target">The target state.</param>
    public NfaTransition(NfaState target)
    {
        Target = target ?? throw new ArgumentNullException(nameof(target));
        IsEpsilon = true;
        MinChar = 0;
        MaxChar = 0;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NfaTransition"/> class for character transition.
    /// </summary>
    /// <param name="target">The target state.</param>
    /// <param name="minChar">Minimum character value.</param>
    /// <param name="maxChar">Maximum character value.</param>
    public NfaTransition(NfaState target, byte minChar, byte maxChar)
    {
        Target = target ?? throw new ArgumentNullException(nameof(target));
        IsEpsilon = false;
        MinChar = minChar;
        MaxChar = maxChar;

        if (minChar > maxChar)
        {
            throw new ArgumentException("minChar must be <= maxChar");
        }
    }

    /// <summary>
    /// Checks if this transition matches a character.
    /// </summary>
    /// <param name="c">The character to check.</param>
    /// <returns>True if the character matches this transition.</returns>
    public bool Matches(byte c)
    {
        if (IsEpsilon)
        {
            return false;
        }

        return c >= MinChar && c <= MaxChar;
    }

    public override string ToString()
    {
        if (IsEpsilon)
        {
            return $"ε -> {Target.Id}";
        }

        if (MinChar == MaxChar)
        {
            return $"'{(char)MinChar}' -> {Target.Id}";
        }

        return $"[{(char)MinChar}-{(char)MaxChar}] -> {Target.Id}";
    }
}
