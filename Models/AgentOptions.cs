namespace MultiAgentAI.Models;

/// <summary>Runtime configuration for every agent, bound from the "Anthropic" config section.</summary>
public class AgentOptions
{
    public string Model { get; set; } = "claude-opus-5";

    public int MaxTokens { get; set; } = 16000;

    public int MaxToolTurns { get; set; } = 8;
}
