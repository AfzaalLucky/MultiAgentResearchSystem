using System.Text.Json;

namespace MultiAgentAI.Tools;

/// <summary>A tool an agent can invoke during its tool-use loop.</summary>
public interface IAgentTool
{
    string Name { get; }

    string Description { get; }

    /// <summary>JSON-schema property definitions, each pre-serialized (e.g. via JsonSerializer.SerializeToElement).</summary>
    IReadOnlyDictionary<string, JsonElement> Properties { get; }

    IReadOnlyList<string> Required { get; }

    Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default);
}
