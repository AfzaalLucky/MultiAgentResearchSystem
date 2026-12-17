using MultiAgentAI.Models;

namespace MultiAgentAI.Orchestration;

/// <summary>
/// Executes a plan of <see cref="AgentTask"/>s respecting their <see cref="AgentTask.DependsOn"/> edges.
/// Tasks with no outstanding dependencies run in parallel, in waves, until the whole plan completes.
/// </summary>
public class AgentCoordinator(TaskDispatcher dispatcher)
{
    public async Task<List<AgentResult>> ExecuteAsync(IReadOnlyList<AgentTask> plan, AgentContext context, CancellationToken cancellationToken = default)
    {
        var remaining = plan.ToDictionary(t => t.Id);
        var results = new List<AgentResult>();

        while (remaining.Count > 0)
        {
            var ready = remaining.Values
                .Where(t => t.DependsOn.All(depId => !remaining.ContainsKey(depId)))
                .ToList();

            if (ready.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Cyclic dependency detected among tasks: {string.Join(", ", remaining.Keys)}.");
            }

            var wave = await Task.WhenAll(ready.Select(t => dispatcher.DispatchAsync(t, context, cancellationToken)));
            results.AddRange(wave);

            foreach (var t in ready)
            {
                remaining.Remove(t.Id);
            }
        }

        return results;
    }
}
