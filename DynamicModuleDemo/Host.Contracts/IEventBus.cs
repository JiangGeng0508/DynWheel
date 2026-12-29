namespace Host.Contracts;

public interface IEventBus
{
    IDisposable Subscribe<TEvent>(Action<TEvent> handler);
    void Publish<TEvent>(TEvent evt);
    int SubscriptionCount { get; }
}

public readonly record struct WaveStartEvent(int Wave);
