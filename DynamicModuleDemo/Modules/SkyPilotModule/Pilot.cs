using DynWheel;
using Host.Contracts;
using Host.Contracts.Sky;
using static System.MathF;

namespace SkyPilotModule;

public sealed partial class Pilot : IGameModule
{
    private const int ObjectiveCharge = 180;

    public void OnLoad(IModuleContext ctx)
    {
        string[] names = ["atlas.png", "cover.png", "theme.mp3", "zh.json", "en.json", "ja.json"];
        var media = names.ToDictionary(name => name, name => ctx.Assets.Load<byte[]>("sky/" + name));
        ctx.Subscribe<MediaRequest>(q =>
        {
            if (media.TryGetValue(q.Name, out var handle)) q.Bytes = handle.Asset;
        });
        ctx.Subscribe<PilotFrame>(Step);
        ctx.Subscribe<PilotChoice>(Choose);
    }

    public void OnUnload() { }

    private static int Roll(Voyage v, int count)
    {
        v.Seed = (int)((uint)v.Seed * 48271L % 2147483647);
        return v.Seed % count;
    }

    private static void Choose(PilotChoice choice)
    {
        var a = choice.State;
        var v = a.Trip;
        int i = choice.Index;
        if (choice.Action == "answer" && a.Phase == "talk" && i is 0 or 1)
        {
            // Each crewmate offers a different contract.
            if (i == 0)
            {
                v.Hp = Math.Min(v.MaxHp, v.Hp + 35);
                v.Potions = Math.Min(5, v.Potions + 1);
            }
            else v.Coins += 10;
            a.Phase = "play";
            choice.Cues.Add(new("start", a.X, a.Y));
        }
        else if (choice.Action == "pick" && a.Phase == "perk" && i is >= 0 and < 3)
        {
            int k = a.Choices[i];
            v.Perks[k]++;
            if (k == 2) v.Hp += 25;
            a.Choices = [];
            a.Phase = "play";
            choice.Cues.Add(new("upgrade", a.X, a.Y));
        }
        else if (choice.Action == "buy" && a.Phase == "market")
        {
            switch (i)
            {
                case 0 when v.Coins >= 5 && v.Hp < v.MaxHp:
                    v.Coins -= 5;
                    v.Hp = Math.Min(v.MaxHp, v.Hp + 45);
                    break;
                case 1 when v.Coins >= 8 && v.Potions < 5:
                    v.Coins -= 8;
                    v.Potions++;
                    break;
                case 2 when v.Coins >= 15:
                    v.Coins -= 15;
                    v.Perks[0]++;
                    break;
                case 3 when v.Feathers >= 3:
                    v.Feathers -= 3;
                    v.Perks[5]++;
                    break;
                default: return;
            }
            choice.Cues.Add(new("buy"));
        }
    }

    private static float Distance(float dx, float dy) => Sqrt(dx * dx + dy * dy);
    private static float Range(Flight a, float x, float y) => Distance(a.X - x, a.Y - y);

    private static void Step(PilotFrame frame)
    {
        var (a, map, input, cues) = frame;
        if (a.Phase != "play") return;
        Voyage v = a.Trip;
        v.Ticks++;
        a.Tick++;
        if (a.ComboTime > 0 && --a.ComboTime == 0) a.Combo = 0;
        if (a.IFrames > 0) a.IFrames--;
        if (a.NovaCd > 0) a.NovaCd--;
        if (a.DashCd > 0) a.DashCd--;
        if (a.ShieldCd > 0 && --a.ShieldCd == 0) cues.Add(new("charged", a.X, a.Y));
        a.Arcs.RemoveAll(arc => --arc.Life <= 0);
        if (v.Hp < v.MaxHp && v.Potions > 0 && input.Heal)
        {
            v.Hp = Math.Min(v.MaxHp, v.Hp + 50);
            v.Potions--;
            cues.Add(new("heal", a.X, a.Y));
        }
        bool wasReady = a.Ready;
        Move(a, map, input, cues);
        if (a.Ship is not null && !a.Ready) Escort(a, map, cues);
        Spawn(a, map, cues);
        Weapons(a, input, cues);
        if (a.Dash > 0) a.Dash--;
        Monsters(a, cues);
        Projectiles(a, cues);
        ResolveKills(a, cues);
        if (!wasReady && a.Ready) cues.Add(new("gate", map.Gate.X, map.Gate.Y));
        Collect(a, cues);
        if (v.Hp <= 0 || a.Ship is { Hull: <= 0 })
        {
            a.Phase = "lost";
            cues.Add(new("lost"));
            return;
        }
        Objectives(a, map, cues);
        if (v.Xp >= v.Next && a.Phase == "play")
        {
            v.Xp -= v.Next;
            var pool = new List<int> { 0, 1, 2, 3, 4, 5 };
            if (v.Perks[1] >= 4) pool.Remove(1);
            if (v.Perks[3] >= 2) pool.Remove(3);
            if (v.Perks[4] >= 3) pool.Remove(4);
            a.Choices = new int[3];
            for (int j = 0; j < 3; j++)
            {
                int index = Roll(v, pool.Count);
                a.Choices[j] = pool[index];
                pool.RemoveAt(index);
            }
            a.Phase = "perk";
            cues.Add(new("level", a.X, a.Y));
        }
    }

    private static void Move(Flight a, Island map, Controls input, List<Cue> cues)
    {
        float x = Math.Clamp(input.X, -1, 1), y = Math.Clamp(input.Y, -1, 1);
        float m = Math.Max(1, Distance(x, y));
        x /= m;
        y /= m;
        if (input.Dash && a.DashCd == 0)
        {
            float dir = x * x + y * y < .01f ? a.Aim : Atan2(y, x);
            a.DashX = Cos(dir);
            a.DashY = Sin(dir);
            a.DashCd = 96;
            a.Dash = 11;
            a.IFrames = Math.Max(a.IFrames, 22);
            cues.Add(new("dash", a.X, a.Y));
            if (a.Trip.StormDrive) Lightning(a, cues);
        }
        float speed = 4.35f + a.Trip.Perks[4] * .55f;
        a.Vx += (x * speed - a.Vx) * .39f;
        a.Vy += (y * speed - a.Vy) * .39f;
        float lastX = a.X, lastY = a.Y;
        if (a.Dash > 0)
        {
            a.X += a.DashX * 12;
            a.Y += a.DashY * 12;
        }
        else
        {
            a.X += a.Vx;
            a.Y += a.Vy;
        }
        foreach (var rock in map.Rocks)
        {
            float d = Range(a, rock.X, rock.Y);
            if (d >= 49) continue;
            float dir = Atan2(a.Y - rock.Y, a.X - rock.X);
            a.X = rock.X + 49 * Cos(dir);
            a.Y = rock.Y + 49 * Sin(dir);
        }
        a.X = Math.Clamp(a.X, 85, 1195);
        a.Y = Math.Clamp(a.Y, 104, 625);
        if (a.Dash > 0 && a.Rifts != 0) SealRifts(a, map, cues);
        a.Walk += Distance(lastX - a.X, lastY - a.Y);
    }

    private static void Objectives(Flight a, Island map, List<Cue> cues)
    {
        var v = a.Trip;
        if (!a.Ready && v.Stage is Route.Meadow or Route.Harbor)
        {
            for (int i = 0; i < map.Nodes.Length; i++)
            {
                var n = map.Nodes[i];
                if (a.Charge[i] >= ObjectiveCharge || Range(a, n.X, n.Y) > 81) continue;
                a.Charge[i] += v.Stage == 0 ? 1 : 2;
                if (a.Charge[i] < ObjectiveCharge) continue;
                v.Coins += v.Stage == 0 ? 3 : 6;
                v.Feathers++;
                v.Score += 350;
                v.Xp += 3;
                cues.Add(new("node", n.X, n.Y));
            }
            if (a.Charge.All(val => val >= ObjectiveCharge))
            {
                a.Ready = true;
                cues.Add(new("gate", map.Gate.X, map.Gate.Y));
            }
        }
        if (!a.Ready || Range(a, map.Gate.X, map.Gate.Y) > 65) return;
        if (v.Stage == Route.Docks)
        {
            v.TideShield = true;
            v.Score += 500 * a.Ship!.Hull;
        }
        if (v.Stage == Route.Forge) v.StormDrive = true;
        v.Score += Math.Max(100, 1200 - a.Tick / 5) + v.Hp * 2;
        a.Phase = v.Stage == Route.Zenith ? "won" : "market";
        cues.Add(new(a.Phase, a.X, a.Y));
    }
}
