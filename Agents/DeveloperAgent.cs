using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Reads, writes, and modifies code inside the shared workspace.</summary>
public class DeveloperAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.Developer;

    protected override string SystemPrompt =>
        "You are the Developer agent in a multi-agent system. Implement the given objective by reading " +
        "and writing files in the shared workspace via your tools. Write correct, minimal, idiomatic code. " +
        "Explain what you changed and why in your final response.";

    protected override IReadOnlyList<string>? AllowedTools => ["file_read", "file_write", "list_files"];
}
