namespace MultiAgentAI.Models;

public class AgentResult
{
    public required string TaskId { get; init; }

    public required AgentType AgentType { get; init; }

    public bool Success { get; init; }

    public string Output { get; init; } = string.Empty;

    public string? Error { get; init; }

    public long InputTokens { get; init; }

    public long OutputTokens { get; init; }

    public TimeSpan Duration { get; init; }

    public static AgentResult Failure(string taskId, AgentType agentType, string error, TimeSpan duration) => new()
    {
        TaskId = taskId,
        AgentType = agentType,
        Success = false,
        Error = error,
        Duration = duration,
    };
}
