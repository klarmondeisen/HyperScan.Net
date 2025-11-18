using HyperScan.Net.Compiler.NFA;

namespace HyperScan.Net.Runtime;

/// <summary>
/// Executes NFA-based pattern matching on input data.
/// </summary>
internal class NfaExecutor
{
    private readonly NfaGraph _nfa;
    private readonly bool _singleMatch;

    public NfaExecutor(NfaGraph nfa, bool singleMatch = false)
    {
        _nfa = nfa ?? throw new ArgumentNullException(nameof(nfa));
        _singleMatch = singleMatch;
    }

    /// <summary>
    /// Executes the NFA on input data and reports matches via callback.
    /// </summary>
    public int Execute(
        ReadOnlySpan<byte> data,
        MatchEventHandler callback,
        object? context,
        ulong baseOffset = 0)
    {
        if (callback == null)
        {
            // No callback, just validate
            return 0;
        }

        var currentStates = new HashSet<NfaState>();
        var nextStates = new HashSet<NfaState>();
        var matchedPatterns = new HashSet<uint>();

        // Initialize with epsilon closure of start state
        foreach (var state in _nfa.StartState.ComputeEpsilonClosure())
        {
            currentStates.Add(state);
        }

        for (int i = 0; i < data.Length; i++)
        {
            byte c = data[i];
            nextStates.Clear();

            // Process all current states
            foreach (var state in currentStates)
            {
                // Check character transitions
                foreach (var transition in state.Transitions)
                {
                    if (!transition.IsEpsilon && transition.Matches(c))
                    {
                        // Add epsilon closure of target state
                        foreach (var targetState in transition.Target.ComputeEpsilonClosure())
                        {
                            nextStates.Add(targetState);
                        }
                    }
                }
            }

            // Check for matches in next states
            foreach (var state in nextStates)
            {
                if (state.IsAccepting)
                {
                    foreach (var patternId in state.AcceptingPatternIds)
                    {
                        if (_singleMatch && matchedPatterns.Contains(patternId))
                        {
                            continue;
                        }

                        matchedPatterns.Add(patternId);

                        // Report match
                        ulong matchEnd = baseOffset + (ulong)i + 1;
                        int result = callback(patternId, 0, matchEnd, 0, context);

                        if (result != 0)
                        {
                            // Callback requested termination
                            return result;
                        }
                    }
                }
            }

            // Swap state sets
            var temp = currentStates;
            currentStates = nextStates;
            nextStates = temp;

            // Always include epsilon closure of start state (for patterns that can match anywhere)
            foreach (var state in _nfa.StartState.ComputeEpsilonClosure())
            {
                currentStates.Add(state);
            }
        }

        return 0;
    }

    /// <summary>
    /// Executes the NFA on input data starting from a specific state set (for streaming).
    /// </summary>
    public int ExecuteStreaming(
        ReadOnlySpan<byte> data,
        HashSet<NfaState> currentStates,
        MatchEventHandler callback,
        object? context,
        ulong baseOffset = 0)
    {
        if (callback == null)
        {
            return 0;
        }

        var nextStates = new HashSet<NfaState>();
        var matchedPatterns = new HashSet<uint>();

        for (int i = 0; i < data.Length; i++)
        {
            byte c = data[i];
            nextStates.Clear();

            foreach (var state in currentStates)
            {
                foreach (var transition in state.Transitions)
                {
                    if (!transition.IsEpsilon && transition.Matches(c))
                    {
                        foreach (var targetState in transition.Target.ComputeEpsilonClosure())
                        {
                            nextStates.Add(targetState);
                        }
                    }
                }
            }

            foreach (var state in nextStates)
            {
                if (state.IsAccepting)
                {
                    foreach (var patternId in state.AcceptingPatternIds)
                    {
                        if (_singleMatch && matchedPatterns.Contains(patternId))
                        {
                            continue;
                        }

                        matchedPatterns.Add(patternId);

                        ulong matchEnd = baseOffset + (ulong)i + 1;
                        int result = callback(patternId, 0, matchEnd, 0, context);

                        if (result != 0)
                        {
                            return result;
                        }
                    }
                }
            }

            var temp = currentStates;
            currentStates = nextStates;
            nextStates = temp;

            foreach (var state in _nfa.StartState.ComputeEpsilonClosure())
            {
                currentStates.Add(state);
            }
        }

        return 0;
    }
}
