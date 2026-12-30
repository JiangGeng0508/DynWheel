using System.Text.Json;
using DynWheel;

namespace Comet;

public sealed class Pilot : IGameModule
{
    private readonly Flight _state = new();
    private IModuleContext _context = null!;
    private float _speed, _thrust, _spacing, _velocity;
    private int _direction, _next;

    public void OnLoad(IModuleContext context)
    {
        _context = context;
        using var document = JsonDocument.Parse(context.Assets.Load<string>("flight.json").Asset);
        var config = document.RootElement;
        _speed = config.GetProperty("scrollSpeed").GetSingle();
        _thrust = config.GetProperty("thrust").GetSingle();
        _spacing = config.GetProperty("spacing").GetSingle();
        if (_speed is not (>= 30 and <= 240) || _thrust is not (>= 50 and <= 350) || _spacing is not (>= 46 and <= 80))
            throw new InvalidDataException("Invalid flight parameters");

        for (int i = 0; i < _state.Stars.Length; i++)
            _state.Stars[i] = Spawn(120 + i * _spacing);
        context.Subscribe<Steer>(input => _direction = Math.Clamp(input.Direction, -1, 1));
        context.Subscribe<ReadFlight>(request => request.Result = _state);
        context.Subscribe<FixedUpdate>(Update);
    }

    private Star Spawn(float x)
    {
        int i = _next++;
        return new Star { X = x, Y = 112 + 54 * MathF.Sin(i * 1.26f), Hazard = i % 4 == 3 };
    }

    private void Update(FixedUpdate step)
    {
        float dt = (float)step.DeltaSeconds;
        _state.Time++;
        _state.PreviousY = _state.ShipY;
        _velocity += (_direction * _thrust - _velocity) * Math.Min(1, 12 * dt);
        _state.ShipY = Math.Clamp(_state.ShipY + _velocity * dt, 32, Flight.Height - 18);
        _state.Distance += _speed * dt;
        if (_state.Flash > 0) _state.Flash--;
        foreach (ref var star in _state.Stars.AsSpan())
        {
            star.X -= _speed * dt;
            if (star.X < -12) star = Spawn(star.X + _state.Stars.Length * _spacing);
            if (star.Taken || MathF.Abs(star.X - Flight.ShipX) > 12 || MathF.Abs(star.Y - _state.ShipY) > 12) continue;
            star.Taken = true;
            int value = star.Hazard ? -1 : 1;
            _state.Score = Math.Max(0, _state.Score + value);
            _state.Flash = 12;
            _context.Publish(new Pickup(value));
        }
    }

    public void OnUnload() { }
}
