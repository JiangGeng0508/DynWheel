using System.Diagnostics;

namespace DynWheel;

public sealed partial class GameEngine
{
    // Units are TimeSpan ticks multiplied by TickRate, preserving fractional steps at e.g. 60 Hz.
    private long _remainder;
    private bool _running;

    public int TickRate { get; }
    public int MaxStepsPerFrame { get; }
    public long Tick { get; private set; }
    public long DroppedSteps { get; private set; }
    public double Interpolation => (double)_remainder / TimeSpan.TicksPerSecond;

    /// <summary>Advance exactly one simulation step for deterministic tests, replay or a fixed-rate host.</summary>
    public void Step()
    {
        CheckBoundary();
        UpdateOnce();
    }

    private void UpdateOnce() => Events.Publish(new FixedUpdate(++Tick, 1.0 / TickRate));

    /// <summary>Consume an external frame. Drop excess whole steps on long stalls and retain fractional time.</summary>
    public int Advance(TimeSpan elapsed)
    {
        CheckBoundary();
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        const long scale = TimeSpan.TicksPerSecond;
        long seconds = Math.DivRem(elapsed.Ticks, scale, out long fraction);
        long due = seconds * TickRate + Math.DivRem(fraction * TickRate + _remainder, scale, out _remainder);
        int steps = (int)Math.Min(due, MaxStepsPerFrame);
        DroppedSteps += due - steps;
        for (int i = 0; i < steps; i++) UpdateOnce();
        return steps;
    }

    /// <summary>Run a standalone, paced loop until cancellation. Call Advance instead when a host owns timing.</summary>
    public void Run(CancellationToken cancellation)
    {
        CheckBoundary();
        if (_running) throw new InvalidOperationException("引擎已经在运行");
        _running = true;
        try
        {
            long start = Stopwatch.GetTimestamp();
            TimeSpan previous = TimeSpan.Zero;
            while (!cancellation.IsCancellationRequested)
            {
                var now = Stopwatch.GetElapsedTime(start);
                Advance(now - previous);
                previous = now;
                long remaining = (TimeSpan.TicksPerSecond - _remainder) / TickRate
                    - (Stopwatch.GetElapsedTime(start) - now).Ticks;
                if (remaining > 0)
                    cancellation.WaitHandle.WaitOne((int)Math.Max(1, remaining / TimeSpan.TicksPerMillisecond));
            }
        }
        finally { _running = false; }
    }
}
