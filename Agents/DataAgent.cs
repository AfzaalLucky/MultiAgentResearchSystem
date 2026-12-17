using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Inspects and reasons about datasets and data files in the shared workspace.</summary>
public class DataAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.Data;

    protected override string SystemPrompt =>
        "You are the Data agent in a multi-agent system. Inspect data files in the shared workspace, " +
        "analyze structure and quality, and report findings (schemas, anomalies, summary statistics) " +
        "clearly enough for other agents to act on.";

    protected override IReadOnlyList<string>? AllowedTools => ["file_read", "list_files"];
}
