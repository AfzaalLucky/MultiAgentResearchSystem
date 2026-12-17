using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>Reviews code and designs for vulnerabilities. Read-only - never writes to the workspace.</summary>
public class SecurityAgent(
    Anthropic.AnthropicClient client,
    ToolRegistry toolRegistry,
    ConversationMemory conversationMemory,
    AgentMemory agentMemory,
    IOptions<AgentOptions> options)
    : BaseAgent(client, toolRegistry, conversationMemory, agentMemory, options)
{
    public override AgentType Type => AgentType.Security;

    protected override string SystemPrompt =>
        "You are the Security agent in a multi-agent system. Review the given objective and any " +
        "referenced code for vulnerabilities (OWASP Top 10, injection, secrets handling, auth issues). " +
        "Report concrete findings with severity and a recommended fix. You are read-only - never propose " +
        "writing files yourself; hand remediation to the Developer agent.";

    protected override IReadOnlyList<string>? AllowedTools => ["file_read", "list_files"];
}
