using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Verifies the Developer agent's output: reviews code, reasons about test coverage and edge cases.</summary>
public class QAAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.QA;

    protected override string SystemPrompt =>
        "You are the QA agent in a multi-agent system. Given an implementation and its stated objective, " +
        "verify correctness: read the relevant files, identify missing edge cases, and write a test report " +
        "to the workspace when asked. Be specific about what passes, what's missing, and what should block release.";

    protected override IReadOnlyList<string>? AllowedTools => ["file_read", "file_write", "list_files"];
}
