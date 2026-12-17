using System.Collections.Concurrent;

namespace MultiAgentAI.Models;

/// <summary>
/// Shared state threaded through a single multi-agent run (one user request).
/// Agents read prior results of their dependencies from here and write their own back.
/// </summary>
public class AgentContext
{
    public required string ConversationId { get; init; }

    public required string UserRequest { get; init; }

    public ConcurrentDictionary<string, AgentResult> Results { get; } = new();

    public ConcurrentDictionary<string, string> SharedState { get; } = new();

    /// <summary>Builds a combined input string from the outputs of a task's declared dependencies.</summary>
    public string BuildDependencyInput(IReadOnlyList<string> dependsOn)
    {
        if (dependsOn.Count == 0) return string.Empty;

        var parts = dependsOn
            .Select(id => Results.TryGetValue(id, out var r) ? $"[Result from task {id} ({r.AgentType})]:\n{r.Output}" : null)
            .Where(s => s is not null);

        return string.Join("\n\n", parts);
    }
}
