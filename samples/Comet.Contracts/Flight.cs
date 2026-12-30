namespace Comet;

public readonly record struct Steer(int Direction);
public readonly record struct Pickup(int Value);

public sealed class ReadFlight
{
    public Flight? Result { get; set; }
}

// Shared data only. No callbacks, graphics objects or references to collectible types.
public sealed class Flight
{
    public const int Width = 384, Height = 216, ShipX = 60;
    public readonly Star[] Stars = new Star[9];
    public float ShipY = Height / 2, PreviousY = Height / 2;
    public float Distance;
    public long Time;
    public int Score;
    public int Flash;
}

public struct Star
{
    public float X, Y;
    public bool Hazard, Taken;
}
