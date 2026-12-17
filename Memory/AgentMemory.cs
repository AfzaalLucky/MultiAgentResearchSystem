using System.Collections.Concurrent;
using MultiAgentAI.Models;

namespace MultiAgentAI.Memory;

public record MemoryEntry(string Value, DateTimeOffset RecordedAt);

/// <summary>
/// Long-term, cross-conversation notes an agent keeps about facts it has learned
/// (e.g. "the repo uses .NET 9", "staging DB is read-only"). Separate from
/// <see cref="ConversationMemory"/>, which only holds one run's raw transcript.
/// </summary>
public class AgentMemory
{
    private readonly ConcurrentDictionary<AgentType, ConcurrentDictionary<string, MemoryEntry>> _store = new();

    public void Remember(AgentType agentType, string key, string value)
    {
        var bucket = _store.GetOrAdd(agentType, _ => new());
        bucket[key] = new MemoryEntry(value, DateTimeOffset.UtcNow);
    }

    public string? Recall(AgentType agentType, string key) =>
        _store.TryGetValue(agentType, out var bucket) && bucket.TryGetValue(key, out var entry) ? entry.Value : null;

    public IReadOnlyDictionary<string, MemoryEntry> RecallAll(AgentType agentType) =>
        _store.TryGetValue(agentType, out var bucket) ? bucket : new Dictionary<string, MemoryEntry>();

    public void Forget(AgentType agentType, string key)
    {
        if (_store.TryGetValue(agentType, out var bucket)) bucket.TryRemove(key, out _);
    }
}
