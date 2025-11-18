namespace HyperScan.Net.Compiler.NFA;

/// <summary>
/// Represents an NFA (Non-deterministic Finite Automaton) graph.
/// This is the internal representation used during pattern compilation.
/// </summary>
internal class NfaGraph
{
    /// <summary>
    /// Gets the start state of this NFA.
    /// </summary>
    public NfaState StartState { get; }

    /// <summary>
    /// Gets all states in this NFA.
    /// </summary>
    public List<NfaState> States { get; }

    /// <summary>
    /// Gets all accepting states in this NFA.
    /// </summary>
    public List<NfaState> AcceptingStates { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NfaGraph"/> class.
    /// </summary>
    public NfaGraph()
    {
        StartState = new NfaState { IsStart = true };
        States = new List<NfaState> { StartState };
        AcceptingStates = new List<NfaState>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NfaGraph"/> class with a specific start state.
    /// </summary>
    /// <param name="startState">The start state.</param>
    public NfaGraph(NfaState startState)
    {
        StartState = startState ?? throw new ArgumentNullException(nameof(startState));
        StartState.IsStart = true;
        States = new List<NfaState>();
        AcceptingStates = new List<NfaState>();
        CollectStates();
    }

    /// <summary>
    /// Adds a new state to this NFA.
    /// </summary>
    /// <returns>The newly created state.</returns>
    public NfaState AddState()
    {
        var state = new NfaState();
        States.Add(state);
        return state;
    }

    /// <summary>
    /// Adds an existing state to this NFA.
    /// </summary>
    /// <param name="state">The state to add.</param>
    public void AddState(NfaState state)
    {
        if (state == null)
        {
            throw new ArgumentNullException(nameof(state));
        }

        if (!States.Contains(state))
        {
            States.Add(state);
            if (state.IsAccepting)
            {
                AcceptingStates.Add(state);
            }
        }
    }

    /// <summary>
    /// Marks a state as accepting with the given pattern ID.
    /// </summary>
    /// <param name="state">The state to mark as accepting.</param>
    /// <param name="patternId">The pattern ID.</param>
    public void MarkAccepting(NfaState state, uint patternId)
    {
        if (state == null)
        {
            throw new ArgumentNullException(nameof(state));
        }

        if (!state.IsAccepting)
        {
            state.IsAccepting = true;
            if (!AcceptingStates.Contains(state))
            {
                AcceptingStates.Add(state);
            }
        }

        state.AcceptingPatternIds.Add(patternId);
    }

    /// <summary>
    /// Collects all reachable states from the start state.
    /// </summary>
    private void CollectStates()
    {
        States.Clear();
        AcceptingStates.Clear();

        var visited = new HashSet<NfaState>();
        var stack = new Stack<NfaState>();
        stack.Push(StartState);

        while (stack.Count > 0)
        {
            var state = stack.Pop();
            if (!visited.Add(state))
            {
                continue;
            }

            States.Add(state);
            if (state.IsAccepting)
            {
                AcceptingStates.Add(state);
            }

            foreach (var transition in state.Transitions)
            {
                if (!visited.Contains(transition.Target))
                {
                    stack.Push(transition.Target);
                }
            }
        }
    }

    /// <summary>
    /// Optimizes this NFA by removing unreachable states.
    /// </summary>
    public void Optimize()
    {
        CollectStates();
    }

    /// <summary>
    /// Merges another NFA graph into this one (union operation).
    /// </summary>
    /// <param name="other">The other NFA to merge.</param>
    public void Merge(NfaGraph other)
    {
        if (other == null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        // Create epsilon transitions from our start to the other's start
        StartState.AddEpsilonTransition(other.StartState);

        // Add all states from the other NFA
        foreach (var state in other.States)
        {
            AddState(state);
        }
    }

    /// <summary>
    /// Gets the total number of states in this NFA.
    /// </summary>
    public int StateCount => States.Count;

    /// <summary>
    /// Gets the total number of transitions in this NFA.
    /// </summary>
    public int TransitionCount => States.Sum(s => s.Transitions.Count);

    public override string ToString()
    {
        return $"NFA: {StateCount} states, {TransitionCount} transitions, {AcceptingStates.Count} accepting";
    }
}
