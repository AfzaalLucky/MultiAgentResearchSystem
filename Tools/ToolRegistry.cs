using System.Text.Json;
using Anthropic.Models.Messages;

namespace MultiAgentAI.Tools;

/// <summary>
/// Holds every <see cref="IAgentTool"/> registered in DI, turns a subset of them into
/// Claude tool definitions for a request, and dispatches tool_use blocks back to the
/// matching implementation.
/// </summary>
public class ToolRegistry
{
    private readonly Dictionary<string, IAgentTool> _tools;

    public ToolRegistry(IEnumerable<IAgentTool> tools)
    {
        _tools = tools.ToDictionary(t => t.Name, t => t);
    }

    public IReadOnlyCollection<IAgentTool> All => _tools.Values;

    /// <summary>Builds the Tools list for a MessageCreateParams. Pass null to allow every registered tool.</summary>
    public List<ToolUnion> BuildToolDefinitions(IReadOnlyList<string>? allowList)
    {
        var allowed = allowList is null ? null : new HashSet<string>(allowList);
        var definitions = new List<ToolUnion>();

        foreach (var tool in _tools.Values)
        {
            if (allowed is not null && !allowed.Contains(tool.Name)) continue;

            definitions.Add(new Tool
            {
                Name = tool.Name,
                Description = tool.Description,
                InputSchema = new()
                {
                    Properties = tool.Properties.ToDictionary(p => p.Key, p => p.Value),
                    Required = tool.Required,
                },
            });
        }

        return definitions;
    }

    public async Task<string> ExecuteAsync(string name, JsonElement input, CancellationToken cancellationToken = default)
    {
        if (!_tools.TryGetValue(name, out var tool))
        {
            return $"Error: unknown tool '{name}'.";
        }

        try
        {
            return await tool.ExecuteAsync(input, cancellationToken);
        }
        catch (Exception ex)
        {
            return $"Error executing tool '{name}': {ex.Message}";
        }
    }
}
