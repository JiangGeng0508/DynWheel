using DynWheel;

namespace Comet;

// The two executables share exactly the same host setup and replay. Neither links the plugin DLL.
internal sealed class CometGame : IDisposable
{
    public GameEngine Engine { get; } = new(Path.Combine(AppContext.BaseDirectory, "modules"),
        new EngineOptions { SharedAssemblies = [typeof(Flight).Assembly] });
    public ModuleLease Module { get; }
    public Flight State { get; private set; }
    public const int ReplayTicks = 360;

    public CometGame(bool replay)
    {
        if (replay) Engine.Events.Subscribe<FixedUpdate>(Replay);
        Module = Engine.Load("comet");
        State = Read();
    }

    private Flight Read()
    {
        var request = new ReadFlight();
        Engine.Events.Publish(request);
        return request.Result ?? throw new InvalidDataException("Missing flight state");
    }

    public void Steer(int direction) => Engine.Events.Publish(new Steer(direction));

    private void Replay(FixedUpdate step)
    {
        float closest = float.MaxValue, target = Flight.Height / 2;
        foreach (var star in State.Stars)
        {
            if (star.Taken || star.X < Flight.ShipX - 4 || star.X >= closest) continue;
            closest = star.X;
            target = star.Y;
        }
        float error = target - State.ShipY;
        Steer(Math.Abs(error) < 8 ? 0 : Math.Sign(error));
    }

    public void Reload(PreparedModule? snapshot = null, Action<AssetScope>? prepare = null)
    {
        var previous = Module.Lifetime;
        try
        {
            if (snapshot is null) Engine.Reload("comet", prepare);
            else Engine.Reload(snapshot, prepare);
        }
        finally
        {
            // A retiring module's OnUnload may fail after the replacement has committed.
            if (Module.Lifetime != previous) State = Read();
        }
    }

    public void PrintResult()
    {
        Console.WriteLine(FormattableString.Invariant(
            $"COMET tick={State.Time} y={State.ShipY:F4} distance={State.Distance:F4} score={State.Score} stars={State.Stars[0].X:F4}"));
    }

    public void Dispose() => Engine.Dispose();
}
