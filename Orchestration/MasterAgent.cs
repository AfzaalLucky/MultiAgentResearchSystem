using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using MultiAgentAI.Models;

namespace MultiAgentAI.Orchestration;

public record MasterAgentResponse(string ConversationId, List<AgentTask> Plan, List<AgentResult> Results, string FinalAnswer);

/// <summary>
/// Top-level entry point for a user request. Decomposes it into a plan of specialist agent
/// tasks, runs the plan through the <see cref="AgentCoordinator"/>, then synthesizes the
/// individual agent results into one coherent answer.
/// </summary>
public class MasterAgent(AnthropicClient client, AgentCoordinator coordinator, IOptions<AgentOptions> options)
{
    private readonly AgentOptions _options = options.Value;

    private static readonly Dictionary<string, JsonElement> PlanSchema = new()
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(new
        {
            tasks = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Short unique id, e.g. 't1'" },
                        agentType = new { type = "string", @enum = new[] { "Research", "Planning", "Developer", "Data", "Security", "QA" } },
                        objective = new { type = "string", description = "What this agent should accomplish" },
                        dependsOn = new { type = "array", items = new { type = "string" }, description = "Ids of tasks that must complete first" },
                    },
                    required = new[] { "id", "agentType", "objective", "dependsOn" },
                    additionalProperties = false,
                },
            },
        }),
        ["required"] = JsonSerializer.SerializeToElement(new[] { "tasks" }),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
    };

    public async Task<MasterAgentResponse> HandleRequestAsync(string userRequest, string? conversationId = null, CancellationToken cancellationToken = default)
    {
        conversationId ??= Guid.NewGuid().ToString("n");
        var context = new AgentContext { ConversationId = conversationId, UserRequest = userRequest };

        var plan = await BuildPlanAsync(userRequest, cancellationToken);
        var results = await coordinator.ExecuteAsync(plan, context, cancellationToken);
        var finalAnswer = await SynthesizeAsync(userRequest, results, cancellationToken);

        return new MasterAgentResponse(conversationId, plan, results, finalAnswer);
    }

    private async Task<List<AgentTask>> BuildPlanAsync(string userRequest, CancellationToken cancellationToken)
    {
        var response = await client.Messages.Create(new MessageCreateParams
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            System = "You are the Master agent of a multi-agent system. Decompose the user's request into " +
                     "a small, ordered set of tasks for specialist agents (Research, Planning, Developer, Data, " +
                     "Security, QA). Only include the agents actually needed - most requests need two or three, " +
                     "not all six. Use dependsOn to sequence tasks that need a prior task's output.",
            Thinking = new ThinkingConfigAdaptive(),
            OutputConfig = new OutputConfig
            {
                Effort = Effort.High,
                Format = new JsonOutputFormat { Schema = PlanSchema },
            },
            Messages = [new UserMessageParam { Content = userRequest }],
        }, cancellationToken);

        var json = response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text).FirstOrDefault()
            ?? throw new InvalidOperationException("Planning call returned no text content.");

        using var doc = JsonDocument.Parse(json);
        var tasks = new List<AgentTask>();

        foreach (var element in doc.RootElement.GetProperty("tasks").EnumerateArray())
        {
            var agentTypeName = element.GetProperty("agentType").GetString()!;
            tasks.Add(new AgentTask
            {
                Id = element.GetProperty("id").GetString()!,
                AgentType = Enum.Parse<AgentType>(agentTypeName, ignoreCase: true),
                Objective = element.GetProperty("objective").GetString()!,
                DependsOn = element.TryGetProperty("dependsOn", out var deps)
                    ? deps.EnumerateArray().Select(d => d.GetString()!).ToList()
                    : [],
            });
        }

        return tasks;
    }

    private async Task<string> SynthesizeAsync(string userRequest, List<AgentResult> results, CancellationToken cancellationToken)
    {
        var summary = string.Join("\n\n", results.Select(r =>
            $"[{r.AgentType}] ({(r.Success ? "ok" : "failed")}): {(r.Success ? r.Output : r.Error)}"));

        var response = await client.Messages.Create(new MessageCreateParams
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            System = "You are the Master agent. Synthesize the specialist agents' results into a single, " +
                     "coherent answer to the user's original request. Integrate the findings - do not just " +
                     "restate raw agent output verbatim.",
            Thinking = new ThinkingConfigAdaptive(),
            OutputConfig = new OutputConfig { Effort = Effort.High },
            Messages = [new UserMessageParam { Content = $"Original request:\n{userRequest}\n\nAgent results:\n{summary}" }],
        }, cancellationToken);

        return string.Join("\n", response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
    }
}
