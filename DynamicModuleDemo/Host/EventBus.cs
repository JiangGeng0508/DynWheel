using Host.Contracts;

namespace Host;

internal sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    public int SubscriptionCount { get; private set; }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var type = typeof(TEvent);
        if (!_handlers.TryGetValue(type, out var handlers))
            _handlers.Add(type, handlers = []);

        handlers.Add(handler);
        SubscriptionCount++;
        return new Subscription(() =>
        {
            handlers.Remove(handler);
            SubscriptionCount--;
            // Type 本身也可能来自可卸载程序集。
            if (handlers.Count == 0) _handlers.Remove(type);
        });
    }

    public void Publish<TEvent>(TEvent evt)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var handlers)) return;
        foreach (var handler in handlers.ToArray())
            ((Action<TEvent>)handler)(evt);
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;
        public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }
}
