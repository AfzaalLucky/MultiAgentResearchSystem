namespace MultiAgentAI.Models;

public enum AgentType
{
    Research,
    Planning,
    Developer,
    Data,
    Security,
    QA
}

public enum AgentTaskStatus
{
    Pending,
    InProgress,
    Completed,
    Failed
}

public class AgentTask
{
    public string Id { get; init; } = Guid.NewGuid().ToString("n");

    public required AgentType AgentType { get; init; }

    public required string Objective { get; init; }

    public string? Input { get; init; }

    public IReadOnlyList<string> DependsOn { get; init; } = [];

    public AgentTaskStatus Status { get; set; } = AgentTaskStatus.Pending;
}
