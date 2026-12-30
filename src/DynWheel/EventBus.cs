namespace DynWheel;

/// <summary>Serial delivery. Changes during dispatch apply to the next publish, including nested publishes.</summary>
public sealed class EventBus
{
    private readonly Dictionary<Type, object> _channels = [];
    private int _depth;
    private long _sequence;
    private bool _closed;

    public int SubscriptionCount { get; private set; }
    internal bool Dispatching => _depth != 0;
    internal bool ChangingModules { get; set; }
    internal long NextOrder() => ++_sequence;

    public IDisposable Subscribe<T>(Action<T> handler) => Subscribe(handler, NextOrder());

    // Preserve dependency order across reloads. Only subscription changes copy the snapshot.
    internal IDisposable Subscribe<T>(Action<T> handler, long order)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        ArgumentNullException.ThrowIfNull(handler);
        var token = new Subscription<T>(this);
        var current = _channels.TryGetValue(typeof(T), out var value) ? (Listener<T>[])value : [];
        int i = current.Length;
        while (i > 0 && current[i - 1].Order > order) i--;
        var next = new Listener<T>[current.Length + 1];
        Array.Copy(current, next, i);
        next[i] = new Listener<T>(order, token, handler);
        Array.Copy(current, i, next, i + 1, current.Length - i);
        _channels[typeof(T)] = next;
        SubscriptionCount++;
        return token;
    }

    public void Publish<T>(T message)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        if (ChangingModules) throw new InvalidOperationException("模块切换期间不能发布事件");
        if (!_channels.TryGetValue(typeof(T), out var current)) return;
        _depth++;
        try
        {
            foreach (ref readonly var listener in ((Listener<T>[])current).AsSpan())
                listener.Handler(message);
        }
        finally { _depth--; }
    }

    private void Remove<T>(Subscription<T> token)
    {
        if (_closed) return;
        var type = typeof(T);
        var current = (Listener<T>[])_channels[type];
        if (current.Length == 1)
            _channels.Remove(type); // The Type key can itself keep a collectible assembly alive.
        else
        {
            int i = 0;
            while (current[i].Token != token) i++;
            var next = new Listener<T>[current.Length - 1];
            Array.Copy(current, next, i);
            Array.Copy(current, i + 1, next, i, next.Length - i);
            _channels[type] = next;
        }
        SubscriptionCount--;
    }

    internal void Close()
    {
        _closed = true;
        _channels.Clear();
        SubscriptionCount = 0;
    }

    private readonly record struct Listener<T>(long Order, Subscription<T> Token, Action<T> Handler);

    private sealed class Subscription<T>(EventBus bus) : IDisposable
    {
        private EventBus? _bus = bus;
        public void Dispose() => Interlocked.Exchange(ref _bus, null)?.Remove(this);
    }
}
