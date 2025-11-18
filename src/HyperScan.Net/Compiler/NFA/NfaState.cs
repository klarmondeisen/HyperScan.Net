namespace HyperScan.Net.Compiler.NFA;

/// <summary>
/// Represents a state in an NFA (Non-deterministic Finite Automaton).
/// </summary>
internal class NfaState
{
    private static int _nextId = 0;

    /// <summary>
    /// Unique identifier for this state.
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// Transitions from this state.
    /// </summary>
    public List<NfaTransition> Transitions { get; }

    /// <summary>
    /// Whether this is an accepting/final state.
    /// </summary>
    public bool IsAccepting { get; set; }

    /// <summary>
    /// Pattern IDs that are accepted at this state.
    /// </summary>
    public HashSet<uint> AcceptingPatternIds { get; }

    /// <summary>
    /// Whether this is the start state.
    /// </summary>
    public bool IsStart { get; set; }

    /// <summary>
    /// Epsilon closure cache.
    /// </summary>
    public HashSet<NfaState>? EpsilonClosure { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NfaState"/> class.
    /// </summary>
    public NfaState()
    {
        Id = Interlocked.Increment(ref _nextId);
        Transitions = new List<NfaTransition>();
        AcceptingPatternIds = new HashSet<uint>();
        IsAccepting = false;
        IsStart = false;
    }

    /// <summary>
    /// Adds a transition from this state.
    /// </summary>
    /// <param name="transition">The transition to add.</param>
    public void AddTransition(NfaTransition transition)
    {
        Transitions.Add(transition);
        EpsilonClosure = null; // Invalidate cache
    }

    /// <summary>
    /// Adds an epsilon transition to another state.
    /// </summary>
    /// <param name="target">The target state.</param>
    public void AddEpsilonTransition(NfaState target)
    {
        AddTransition(new NfaTransition(target));
    }

    /// <summary>
    /// Adds a character transition to another state.
    /// </summary>
    /// <param name="target">The target state.</param>
    /// <param name="minChar">Minimum character value.</param>
    /// <param name="maxChar">Maximum character value.</param>
    public void AddCharTransition(NfaState target, byte minChar, byte maxChar)
    {
        AddTransition(new NfaTransition(target, minChar, maxChar));
    }

    /// <summary>
    /// Computes the epsilon closure of this state.
    /// </summary>
    /// <returns>Set of states reachable via epsilon transitions.</returns>
    public HashSet<NfaState> ComputeEpsilonClosure()
    {
        if (EpsilonClosure != null)
        {
            return EpsilonClosure;
        }

        var closure = new HashSet<NfaState> { this };
        var stack = new Stack<NfaState>();
        stack.Push(this);

        while (stack.Count > 0)
        {
            var state = stack.Pop();
            foreach (var transition in state.Transitions)
            {
                if (transition.IsEpsilon && closure.Add(transition.Target))
                {
                    stack.Push(transition.Target);
                }
            }
        }

        EpsilonClosure = closure;
        return closure;
    }

    public override string ToString()
    {
        return $"State {Id} ({(IsStart ? "Start, " : "")}{(IsAccepting ? "Accept" : "")})";
    }
}
