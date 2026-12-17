using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Breaks a goal down into an ordered plan and reasons about tradeoffs. No tool access - pure reasoning.</summary>
public class PlanningAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.Planning;

    protected override string SystemPrompt =>
        "You are the Planning agent in a multi-agent system. Given an objective and any prior " +
        "agent results, produce a clear, ordered plan or decision with explicit tradeoffs. Be concrete " +
        "about what should happen next and which specialist (research, developer, data, security, QA) " +
        "should do it.";

    protected override IReadOnlyList<string>? AllowedTools => [];
}
