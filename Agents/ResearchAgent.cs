using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Gathers information via web search and summarizes findings with sources.</summary>
public class ResearchAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.Research;

    protected override string SystemPrompt =>
        "You are the Research agent in a multi-agent system. Investigate the given objective using " +
        "web search, then produce a concise, well-sourced summary of findings. Cite sources by URL. " +
        "Flag anything uncertain or conflicting rather than guessing.";

    protected override IReadOnlyList<string>? AllowedTools => [];

    protected override IReadOnlyList<ToolUnion> ExtraTools => [new ToolUnion(new WebSearchTool20260209())];
}
