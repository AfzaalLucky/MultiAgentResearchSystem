using MultiAgentAI.Agents;
using MultiAgentAI.Models;

namespace MultiAgentAI.Orchestration;

/// <summary>Routes a single <see cref="AgentTask"/> to the specialist agent matching its <see cref="AgentType"/>.</summary>
public class TaskDispatcher
{
    private readonly Dictionary<AgentType, BaseAgent> _agentsByType;

    public TaskDispatcher(IEnumerable<BaseAgent> agents)
    {
        _agentsByType = agents.ToDictionary(a => a.Type, a => a);
    }

    public async Task<AgentResult> DispatchAsync(AgentTask task, AgentContext context, CancellationToken cancellationToken = default)
    {
        if (!_agentsByType.TryGetValue(task.AgentType, out var agent))
        {
            var failure = AgentResult.Failure(task.Id, task.AgentType, $"No agent registered for type '{task.AgentType}'.", TimeSpan.Zero);
            task.Status = AgentTaskStatus.Failed;
            context.Results[task.Id] = failure;
            return failure;
        }

        task.Status = AgentTaskStatus.InProgress;
        var result = await agent.RunAsync(task, context, cancellationToken);
        task.Status = result.Success ? AgentTaskStatus.Completed : AgentTaskStatus.Failed;
        return result;
    }
}
