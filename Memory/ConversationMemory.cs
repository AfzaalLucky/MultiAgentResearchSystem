using System.Collections.Concurrent;
using Anthropic.Models.Messages;

namespace MultiAgentAI.Memory;

/// <summary>
/// Per-conversation message history, keyed by conversation id. Each agent run appends its own
/// turns so a later agent in the same conversation can continue from prior context.
/// </summary>
public class ConversationMemory
{
    private readonly ConcurrentDictionary<string, List<MessageParam>> _conversations = new();

    public IReadOnlyList<MessageParam> GetHistory(string conversationId)
    {
        lock (GetLock(conversationId))
        {
            return _conversations.TryGetValue(conversationId, out var history)
                ? [.. history]
                : [];
        }
    }

    public void Append(string conversationId, IEnumerable<MessageParam> messages)
    {
        var list = _conversations.GetOrAdd(conversationId, _ => []);
        lock (GetLock(conversationId))
        {
            list.AddRange(messages);
        }
    }

    public void Clear(string conversationId) => _conversations.TryRemove(conversationId, out _);

    private readonly ConcurrentDictionary<string, object> _locks = new();

    private object GetLock(string conversationId) => _locks.GetOrAdd(conversationId, _ => new object());
}
