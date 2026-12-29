namespace Host.Contracts;

public interface IEventBus
{
    IDisposable Subscribe<TEvent>(Action<TEvent> handler);
    void Publish<TEvent>(TEvent evt);
    int SubscriptionCount { get; }
}

public readonly record struct WaveStartEvent(int Wave)
{
    // 试玩模式下，订阅者把本波的纯数据交给宿主。这里不保存模块对象或委托。
    public WaveSetup? Setup { get; init; }
}

public sealed class WaveSetup
{
    public EnemyPlan? Enemy { get; set; }
    public string? Banner { get; set; }
}

public sealed record EnemyPlan(string Name, int Hp, int[] Damage);
