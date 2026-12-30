using System.Numerics;
using System.Text.Json;
using DynWheel;
using Host.Contracts;
using static System.MathF;

namespace PlayerControllerModule;

public sealed class PlayerEntry : IGameModule
{
    private sealed class Visit(Spot spawn)
    {
        public float X = spawn.X, Z = spawn.Z, Y, Vertical, Yaw, Pitch = 0.065f, Heading;
        public int Mask, SealMask;
    }

    // 仅保存每处的坐标和进度，绝不持有旧的 World 或场景对象。
    private readonly Dictionary<string, Visit> _visits = [];
    private float _walk, _run, _jump, _gravity, _radius, _pickup;

    public void OnLoad(IModuleContext ctx)
    {
        using var data = JsonDocument.Parse(ctx.Assets.Load<string>("explore/player.json").Asset);
        float Read(string key, float low, float high)
        {
            float value = data.RootElement.GetProperty(key).GetSingle();
            return value >= low && value <= high ? value : throw new InvalidDataException($"请检查 {key}");
        }
        _walk = Read("walkSpeed", 1, 10);
        _run = Read("runSpeed", _walk, 18);
        _jump = Read("jumpSpeed", 1, 12);
        _gravity = Read("gravity", 8, 40);
        _radius = Read("radius", 0.18f, 0.55f);
        _pickup = Read("pickupDistance", 0.5f, 3);
        ctx.Subscribe<PlayerFrame>(Move);
    }

    private void Move(PlayerFrame frame)
    {
        var world = frame.World;
        var input = frame.Input;
        if (input.Restart) _visits.Clear();
        if (!_visits.TryGetValue(world.Id, out var v) || input.Home)
        {
            v = new Visit(world.Spawn)
            {
                Mask = v?.Mask ?? 0,
                SealMask = v?.SealMask ?? 0,
                Y = world.Ground(world.Spawn.X, world.Spawn.Z)
            };
            _visits[world.Id] = v;
        }

        v.Yaw = IEEERemainder(v.Yaw + Math.Clamp(input.Turn, -PI, PI), Tau);
        v.Pitch = Math.Clamp(v.Pitch + input.Tilt, -0.08f, 1.05f);
        float forward = Math.Clamp(input.Forward, -1, 1), right = Math.Clamp(input.Right, -1, 1);
        float length = Sqrt(forward * forward + right * right);
        int sealTotal = _visits.Values.Sum(visit => BitOperations.PopCount((uint)visit.SealMask));
        int mastery = (sealTotal >= 4 ? 1 : 0) | (sealTotal >= 8 ? 2 : 0) | (sealTotal >= 12 ? 4 : 0);
        float run = _run * ((mastery & 1) != 0 ? 1.1f : 1);
        float jump = _jump * ((mastery & 2) != 0 ? 1.12f : 1);
        float pickup = _pickup * ((mastery & 4) != 0 ? 1.22f : 1);
        float speed = (input.Sprint ? run : _walk) * Min(1, length);
        if (length > 0) v.Heading = v.Yaw + Atan2(right, forward);
        float dt = Math.Clamp(input.Seconds, 0, 0.1f);
        float beforeX = v.X, beforeZ = v.Z;
        if (input.Jump && v.Y <= world.Ground(v.X, v.Z) + 0.001f) v.Vertical = jump;

        // 即使帧率偏低也细分步长，避免冲刺时穿过细柱。
        int steps = Math.Max(1, (int)Ceiling(dt * 120));
        float step = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            bool grounded = v.Vertical <= 0 && v.Y <= world.Ground(v.X, v.Z) + 0.001f;
            v.X += Sin(v.Heading) * speed * step;
            v.Z -= Cos(v.Heading) * speed * step;
            Separate(v, world);
            float floor = world.Ground(v.X, v.Z);
            v.Vertical -= _gravity * step;
            v.Y += v.Vertical * step;
            if (grounded || v.Y <= floor)
            {
                v.Y = floor;
                v.Vertical = 0;
            }
        }
        for (int i = 0; i < world.Stars.Count; i++)
        {
            var star = world.Stars[i];
            float dx = v.X - star.X, dz = v.Z - star.Z;
            if (dx * dx + dz * dz <= pickup * pickup) v.Mask |= 1 << i;
        }
        if (input.Interact)
        {
            for (int i = 0; i < world.Seals.Count; i++)
            {
                var seal = world.Seals[i];
                float dx = v.X - seal.Spot.X, dz = v.Z - seal.Spot.Z;
                if ((v.SealMask & (1 << i)) == 0 && (v.Mask & seal.RequiresStars) == seal.RequiresStars &&
                    dx * dx + dz * dz <= 2.25f * 2.25f)
                    v.SealMask |= 1 << i;
            }
        }
        float movedX = v.X - beforeX, movedZ = v.Z - beforeZ;
        float actual = dt > 0 ? Sqrt(movedX * movedX + movedZ * movedZ) / dt : 0;
        int total = _visits.Values.Sum(visit => BitOperations.PopCount((uint)visit.Mask));
        sealTotal = _visits.Values.Sum(visit => BitOperations.PopCount((uint)visit.SealMask));
        mastery = (sealTotal >= 4 ? 1 : 0) | (sealTotal >= 8 ? 2 : 0) | (sealTotal >= 12 ? 4 : 0);
        frame.Result = new(v.X, v.Y, v.Z, v.Yaw, v.Pitch, v.Heading, actual, v.Vertical != 0,
            v.Mask, total)
        {
            SealMask = v.SealMask,
            SealTotal = sealTotal,
            MasteryMask = mastery
        };
    }

    private void Separate(Visit v, World world)
    {
        float edge = world.Limit - _radius;
        v.X = Math.Clamp(v.X, -edge, edge);
        v.Z = Math.Clamp(v.Z, -edge, edge);
        SeparateProps(v, world, world.Props, edge);
        SeparateProps(v, world, world.RegionalProps, edge);
    }

    private void SeparateProps(Visit v, World world, List<Prop> props, float edge)
    {
        foreach (var p in props)
        {
            if (p.Radius <= 0) continue;
            float dx = v.X - p.X, dz = v.Z - p.Z, radius = _radius;
            if (p.HalfDepth > 0)
            {
                // 转到建筑局部坐标，找到离玩家最近的墙面或墙角。
                var (sin, cos) = SinCos(p.Yaw);
                float x = Math.Clamp(dx * cos - dz * sin, -p.Radius, p.Radius);
                float z = Math.Clamp(dx * sin + dz * cos, -p.HalfDepth, p.HalfDepth);
                dx -= x * cos + z * sin;
                dz -= z * cos - x * sin;
            }
            else radius += p.Radius;
            float distance = Sqrt(dx * dx + dz * dz);
            if (distance >= radius || v.Y >= world.Ground(p.X, p.Z) + p.Height) continue;
            float push = radius / Max(0.0001f, distance) - 1;
            v.X = Math.Clamp(v.X + dx * push, -edge, edge);
            v.Z = Math.Clamp(v.Z + dz * push, -edge, edge);
        }
    }

    public void OnUnload() => _visits.Clear();
}
