using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using MultiAgentAI.Memory;
using MultiAgentAI.Models;
using MultiAgentAI.Tools;

namespace MultiAgentAI.Agents;

/// <summary>
/// Shared tool-use loop every specialized agent runs on top of. A subclass only needs to
/// supply its <see cref="Type"/>, <see cref="SystemPrompt"/>, and which tools it's allowed to call.
/// </summary>
public abstract class BaseAgent
{
    private readonly AnthropicClient _client;
    private readonly ToolRegistry _toolRegistry;
    private readonly ConversationMemory _conversationMemory;
    private readonly AgentOptions _options;

    protected BaseAgent(
        AnthropicClient client,
        ToolRegistry toolRegistry,
        ConversationMemory conversationMemory,
        AgentMemory agentMemory,
        IOptions<AgentOptions> options)
    {
        _client = client;
        _toolRegistry = toolRegistry;
        _conversationMemory = conversationMemory;
        AgentMemory = agentMemory;
        _options = options.Value;
    }

    protected AgentMemory AgentMemory { get; }

    public abstract AgentType Type { get; }

    protected abstract string SystemPrompt { get; }

    /// <summary>Custom tool names from the registry this agent may call. Null = all; empty = none.</summary>
    protected virtual IReadOnlyList<string>? AllowedTools => null;

    /// <summary>Anthropic-defined (server-executed) tools beyond the custom registry, e.g. web search.</summary>
    protected virtual IReadOnlyList<ToolUnion> ExtraTools => [];

    public async Task<AgentResult> RunAsync(AgentTask task, AgentContext context, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var tools = _toolRegistry.BuildToolDefinitions(AllowedTools);
            tools.AddRange(ExtraTools);

            var dependencyInput = context.BuildDependencyInput(task.DependsOn);
            var userContent = BuildUserMessage(task, dependencyInput);

            var initialHistory = _conversationMemory.GetHistory(context.ConversationId);
            var messages = new List<MessageParam>(initialHistory)
            {
                new UserMessageParam { Content = userContent },
            };

            long totalInputTokens = 0;
            long totalOutputTokens = 0;
            var finalText = string.Empty;

            for (var turn = 0; turn < _options.MaxToolTurns; turn++)
            {
                var parameters = new MessageCreateParams
                {
                    Model = _options.Model,
                    MaxTokens = _options.MaxTokens,
                    System = SystemPrompt,
                    Thinking = new ThinkingConfigAdaptive(),
                    OutputConfig = new OutputConfig { Effort = Effort.High },
                    Tools = tools,
                    Messages = messages,
                };

                var response = await _client.Messages.Create(parameters);

                totalInputTokens += response.Usage.InputTokens;
                totalOutputTokens += response.Usage.OutputTokens;
                finalText = ExtractText(response.Content);

                var assistantEcho = BuildAssistantEcho(response.Content, out var toolUses);
                messages.Add(new AssistantMessageParam { Content = assistantEcho });

                if (response.StopReason != "tool_use" || toolUses.Count == 0)
                {
                    break;
                }

                var toolResults = new List<ContentBlockParam>();
                foreach (var toolUse in toolUses)
                {
                    var inputElement = JsonSerializer.SerializeToElement(toolUse.Input);
                    var toolResultText = await _toolRegistry.ExecuteAsync(toolUse.Name, inputElement, cancellationToken);
                    toolResults.Add(new ToolResultBlockParam { ToolUseID = toolUse.ID, Content = toolResultText });
                }

                messages.Add(new UserMessageParam { Content = toolResults });
            }

            _conversationMemory.Append(context.ConversationId, messages.Skip(initialHistory.Count));

            var result = new AgentResult
            {
                TaskId = task.Id,
                AgentType = Type,
                Success = true,
                Output = finalText,
                InputTokens = totalInputTokens,
                OutputTokens = totalOutputTokens,
                Duration = stopwatch.Elapsed,
            };

            context.Results[task.Id] = result;
            return result;
        }
        catch (Exception ex)
        {
            var failure = AgentResult.Failure(task.Id, Type, ex.Message, stopwatch.Elapsed);
            context.Results[task.Id] = failure;
            return failure;
        }
    }

    protected virtual string BuildUserMessage(AgentTask task, string dependencyInput)
    {
        var sb = new StringBuilder();
        sb.AppendLine(task.Objective);

        if (!string.IsNullOrWhiteSpace(task.Input))
        {
            sb.AppendLine().AppendLine("Additional input:").AppendLine(task.Input);
        }

        if (!string.IsNullOrWhiteSpace(dependencyInput))
        {
            sb.AppendLine().AppendLine("Context from prior tasks:").AppendLine(dependencyInput);
        }

        return sb.ToString();
    }

    private static string ExtractText(IReadOnlyList<ContentBlock> content) =>
        string.Join("\n", content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));

    private static List<ContentBlockParam> BuildAssistantEcho(IReadOnlyList<ContentBlock> content, out List<ToolUseBlock> toolUses)
    {
        var echoed = new List<ContentBlockParam>();
        toolUses = [];

        foreach (var block in content)
        {
            if (block.TryPickText(out TextBlock? text))
            {
                echoed.Add(new TextBlockParam { Text = text.Text });
            }
            else if (block.TryPickThinking(out ThinkingBlock? thinking))
            {
                echoed.Add(new ThinkingBlockParam { Thinking = thinking.Thinking, Signature = thinking.Signature });
            }
            else if (block.TryPickRedactedThinking(out RedactedThinkingBlock? redacted))
            {
                echoed.Add(new RedactedThinkingBlockParam { Data = redacted.Data });
            }
            else if (block.TryPickToolUse(out ToolUseBlock? toolUse))
            {
                echoed.Add(new ToolUseBlockParam { ID = toolUse.ID, Name = toolUse.Name, Input = toolUse.Input });
                toolUses.Add(toolUse);
            }
        }

        return echoed;
    }
}
