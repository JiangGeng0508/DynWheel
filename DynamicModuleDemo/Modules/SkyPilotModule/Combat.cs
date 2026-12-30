using Host.Contracts.Sky;
using static System.MathF;

namespace SkyPilotModule;

public sealed partial class Pilot
{
    private static void Spawn(Flight a, Island island, List<Cue> cues)
    {
        var v = a.Trip;
        if (a.Ready) return;
        void Add(int kind, Point p, int delay)
        {
            int hp = kind switch
            {
                0 => 24, 1 => 53, 2 => 38, Owl => 2300, Warden => 1650, Raider => 130,
                Pylon => 340, Ray => 1550, Colossus => 3200, _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
            if (kind < Owl) hp += 7 * Tier(v.Stage);
            if (kind == Owl && v.TideShield && v.StormDrive) hp = 3200;
            if (v.Mode == 1) hp = kind is Owl or Warden or Ray or Colossus ? hp * 2 : hp * 13 / 10;
            a.Foes.Add(new Foe(++a.Serial, kind, p.X, p.Y, hp, delay) { Shielded = kind == Warden });
        }
        if (a.Tick == 1)
        {
            if (v.Stage == Route.Zenith) Add(Owl, island.Portals[^1], 32);
            else if (v.Stage is Route.Reef or Route.Belfry)
                Add(v.Stage == Route.Reef ? Ray : Colossus, island.Portals[^1], 32);
            else if (v.Stage == Route.Forge)
            {
                Add(Warden, island.Portals[^1], 32);
                foreach (var p in island.Nodes) Add(Pylon, p, 18);
            }
            else
                for (int i = 0; i < 4; i++) Add(island.Enemies[i], island.Portals[i], 10);
        }
        if (a.Ship is { } ship && (a.Tick - 50) % (v.Mode switch { 1 => 145, 2 => 220, _ => 175 }) == 0)
        {
            var source = island.Portals.MinBy(p => Abs(Distance(ship.X - p.X, ship.Y - p.Y) - 390))!;
            Add(Raider, source, 28);
            cues.Add(new("raider", source.X, source.Y));
        }
        int interval = Math.Max(42, island.SpawnInterval - a.Tick / 150 - (v.Mode == 1 ? 14 : 0));
        if (a.Tick % 30 == 0 && a.Tick / interval > a.Spawned && a.Foes.Count < 18)
        {
            a.Spawned++;
            int j = Roll(v, island.Portals.Length);
            if (Range(a, island.Portals[j].X, island.Portals[j].Y) < 240) j = (j + 1) % island.Portals.Length;
            Add(island.Enemies[a.Spawned % island.Enemies.Length], island.Portals[j], 34);
            if (v.Stage == Route.Harbor || v.Mode == 1 || a.Enraged)
                Add(0, island.Portals[(j + 2) % island.Portals.Length], 44);
        }
        if (island.HazardInterval > 0 && a.Tick % island.HazardInterval == 80)
        {
            a.Storms.Add(new(a.X, a.Y));
            if (a.Enraged) a.Storms.Add(new(1280 - a.X, 720 - a.Y));
            cues.Add(new("alarm", a.X, a.Y));
        }
    }

    private static void Weapons(Flight a, Controls input, List<Cue> cues)
    {
        var perks = a.Trip.Perks;
        if (input.Nova && a.NovaCd == 0)
        {
            a.NovaCd = 390;
            a.IFrames = Math.Max(a.IFrames, 25);
            foreach (var f in a.Foes)
                if (CanHit(f) && Range(a, f.X, f.Y) < 240)
                    Hit(a, f, 64 + perks[0] * 10, cues);
            a.Bolts.RemoveAll(b => b.Hostile && Range(a, b.X, b.Y) < 240);
            cues.Add(new("nova", a.X, a.Y));
        }
        if (a.Dash > 0 && a.Ship != null)
            foreach (var f in a.Foes)
                if (f.Kind == Raider && CanHit(f) && Range(a, f.X, f.Y) < 60)
                    Hit(a, f, f.Hp, cues);
        var near = a.Foes.Where(CanHit).MinBy(f => Range(a, f.X, f.Y));
        if (near != null && perks[5] > 0 && a.Tick % 26 == 0)
        {
            float x = a.X + 60 * Cos(a.Tick * .043f), y = a.Y + 42 * Sin(a.Tick * .043f);
            a.Bolts.Add(new(x, y, Atan2(near.Y - y, near.X - x), 11, 12 * perks[5], false));
        }
        bool manual = Abs(input.AimX) + Abs(input.AimY) > .15f;
        if (manual) a.Aim = Atan2(input.AimY, input.AimX);
        else if (near != null) a.Aim = Atan2(near.Y - a.Y, near.X - a.X);
        else if (Abs(a.Vx) + Abs(a.Vy) > .5f) a.Aim = Atan2(a.Vy, a.Vx);
        if (a.ShotCd > 0) a.ShotCd--;
        if (a.ShotCd != 0 || near is null && !manual) return;
        a.ShotCd = 18 - perks[1] * 3;
        int damage = 13 + perks[0] * 5;
        a.Bolts.Add(new(a.X, a.Y, a.Aim, 13, damage, false));
        for (int i = 1; i <= perks[3]; i++)
        {
            a.Bolts.Add(new(a.X, a.Y, a.Aim + .165f * i, 12, damage * 2 / 3, false));
            a.Bolts.Add(new(a.X, a.Y, a.Aim - .165f * i, 12, damage * 2 / 3, false));
        }
        cues.Add(new("shot", a.X, a.Y));
    }

    private static bool ClearsField(int stage) => stage is Route.Zenith or Route.Docks or Route.Forge or Route.Reef or Route.Belfry;

    private static void Hurt(Flight a, int damage, List<Cue> cues)
    {
        if (a.IFrames > 0 || a.Ready && ClearsField(a.Trip.Stage)) return;
        if (a.Trip.TideShield && a.ShieldCd == 0)
        {
            a.ShieldCd = 720;
            a.IFrames = 54;
            cues.Add(new("guard", a.X, a.Y));
            return;
        }
        int loss = a.Trip.Mode switch { 1 => damage * 3 / 2, 2 => damage / 2, _ => damage };
        a.Trip.Hp = Math.Max(0, a.Trip.Hp - loss);
        a.IFrames = 54;
        a.Combo = 0;
        cues.Add(new("hurt", a.X, a.Y, loss));
    }

    private static void Monsters(Flight a, List<Cue> cues)
    {
        if (a.Ship is { } ship && ship.Flash > 0) ship.Flash--;
        foreach (var beam in a.Beams)
        {
            if (--beam.Delay != 0) continue;
            if (Abs((beam.Vertical ? a.X : a.Y) - beam.Position) < 42) Hurt(a, 28, cues);
            cues.Add(new("beam", beam.Vertical ? beam.Position : a.X, beam.Vertical ? a.Y : beam.Position));
        }
        a.Beams.RemoveAll(b => b.Delay <= -12);
        foreach (var s in a.Storms)
        {
            if (--s.Delay != 0) continue;
            if (Range(a, s.X, s.Y) < 95) Hurt(a, 24, cues);
            cues.Add(new("storm", s.X, s.Y));
        }
        a.Storms.RemoveAll(s => s.Delay <= 0);

        // Airborne enemies and shots pass above the rocks. Only the pilot is grounded.
        foreach (var f in a.Foes)
        {
            if (f.Hp <= 0) continue;
            if (f.Delay > 0) { f.Delay--; continue; }
            f.Age++;
            if (f.Flash > 0) f.Flash--;
            float d = Range(a, f.X, f.Y), dir = Atan2(a.Y - f.Y, a.X - f.X);
            float speed, heading = dir;
            void Fire(float angle, float velocity) =>
                a.Bolts.Add(new(f.X, f.Y, angle, velocity, f.Kind == Owl ? 13 : 10, true));
            switch (f.Kind)
            {
                case 0:
                    speed = 1.73f + .17f * Tier(a.Trip.Stage);
                    heading += .38f * Sin(f.Age * .09f);
                    break;
                case 1:
                    // A fixed direction is telegraphed before the rush.
                    int wind = f.Age % 164;
                    if (wind == 88) { f.Heading = dir; cues.Add(new("alarm", f.X, f.Y)); }
                    speed = wind < 88 ? 1.3f : wind is >= 125 and < 151 ? 10.2f : 0;
                    if (wind >= 88) heading = f.Heading;
                    break;
                case 2:
                    heading += d < 185 ? PI : d < 360 ? PI / 2 : 0;
                    speed = 1.05f;
                    if (f.Age % 102 == 72)
                    {
                        for (int j = -1; j <= 1; j++) Fire(dir + j * .28f, 3.95f);
                        cues.Add(new("enemy", f.X, f.Y));
                    }
                    break;
                case Ray or Colossus:
                    CrossingAttack(a, f, cues);
                    continue;
                case Pylon: continue;
                case Raider:
                    ChaseSkiff(a, f, cues);
                    continue;
                case Warden:
                    ForgeAttack(a, f, cues);
                    if (!f.Shielded && d < 58) Hurt(a, 16, cues);
                    continue;
                default:
                    if (!a.Enraged && f.Hp * 2 <= f.Max)
                    {
                        a.Enraged = true;
                        a.Storms.Add(new(a.X, a.Y));
                        cues.Add(new("rage", f.X, f.Y));
                    }
                    float orbit = f.Age * .013f;
                    heading = Atan2(258 + 101 * Sin(orbit * 1.4f) - f.Y, 640 + 325 * Sin(orbit) - f.X);
                    speed = a.Enraged ? 2.45f : 1.8f;
                    if (a.Rifts != 0)
                    {
                        if (f.Age % 110 == 30)
                        {
                            for (int j = -2; j <= 2; j++) Fire(dir + j * .22f, 3.85f);
                            cues.Add(new("enemy", f.X, f.Y));
                        }
                    }
                    else if (f.Age % (a.Enraged ? 60 : 90) == 35)
                    {
                        int n = a.Enraged ? 18 : 12;
                        if (++f.Pattern % 3 == 0)
                            for (int j = -3; j <= 3; j++) Fire(dir + j * .15f, 5);
                        else
                            for (int j = 0; j < n; j++) Fire(orbit + j * Tau / n, 2.8f);
                        cues.Add(new("enemy", f.X, f.Y));
                    }
                    break;
            }
            f.X = Math.Clamp(f.X + Cos(heading) * speed, 84, 1196);
            f.Y = Math.Clamp(f.Y + Sin(heading) * speed, 105, 620);
            if (d < (f.Kind == Owl ? 61 : 34)) Hurt(a, f.Kind == 1 ? 18 : 12, cues);
        }
    }

    private static void Projectiles(Flight a, List<Cue> cues)
    {
        foreach (var b in a.Bolts)
        {
            b.X += b.Vx;
            b.Y += b.Vy;
            b.Life--;
            if (b.Hostile)
            {
                if (Range(a, b.X, b.Y) > 20) continue;
                b.Life = 0;
                Hurt(a, b.Damage, cues);
                continue;
            }
            foreach (var f in a.Foes)
            {
                if (!CanHit(f) || Distance(b.X - f.X, b.Y - f.Y) > (f.Kind is Owl or Warden or Ray or Colossus ? 57 : 26)) continue;
                Hit(a, f, b.Damage, cues);
                b.Life = 0;
                break;
            }
        }
        a.Bolts.RemoveAll(b => b.Life <= 0 || b.X is < 0 or > 1280 || b.Y is < 0 or > 720);
    }

    private static void Hit(Flight a, Foe f, int damage, List<Cue> cues)
    {
        bool crit = Roll(a.Trip, 100) < 12;
        if (crit) damage *= 2;
        if (f.Kind == Owl && !a.Enraged && a.Trip.TideShield && a.Trip.StormDrive
            && f.Hp - damage <= f.Max / 2)
        {
            damage = f.Hp - f.Max / 2;
            a.Enraged = f.Shielded = true;
            a.Rifts = 3;
            a.DashCd = 0;
            cues.Add(new("eclipse", f.X, f.Y));
        }
        f.Hp -= damage;
        f.Flash = 5;
        cues.Add(new(crit ? "crit" : "hit", f.X, f.Y, damage));
    }

    private static void ResolveKills(Flight a, List<Cue> cues)
    {
        Voyage v = a.Trip;
        foreach (var f in a.Foes)
        {
            if (f.Hp > 0) continue;
            if (f.Kind == Raider && f.Pattern < 0) continue; // Self-destructs yield no loot.
            v.Kills++;
            bool boss = f.Kind is Owl or Warden or Ray or Colossus;
            v.Xp += boss ? 0 : 1;
            a.Combo++;
            a.ComboTime = 210;
            v.BestCombo = Math.Max(v.BestCombo, a.Combo);
            v.Score += (boss ? 2500 : 50) * Math.Min(5, a.Combo);
            a.Loot.Add(new(f.X, f.Y, 0));
            if (Roll(v, 5) == 0) a.Loot.Add(new(f.X + 24, f.Y, 1));
            cues.Add(new("kill", f.X, f.Y, f.Kind));
            if (boss) a.Ready = true;
        }
        if (a.Ready && ClearsField(v.Stage))
        {
            a.Foes.Clear();
            a.Bolts.Clear();
            a.Storms.Clear();
            a.Beams.Clear();
        }
        else a.Foes.RemoveAll(f => f.Hp <= 0);
    }

    private static void Collect(Flight a, List<Cue> cues)
    {
        foreach (var l in a.Loot)
        {
            l.Life--;
            float d = Range(a, l.X, l.Y);
            if (d < 33)
            {
                if (l.Kind == 0) a.Trip.Coins++;
                else a.Trip.Feathers++;
                l.Life = 0;
                cues.Add(new("coin", l.X, l.Y, l.Kind));
            }
            else if (d < 155 + a.Trip.Perks[4] * 70)
            {
                l.X += 10 * (a.X - l.X) / d;
                l.Y += 10 * (a.Y - l.Y) / d;
            }
        }
        a.Loot.RemoveAll(l => l.Life <= 0);
    }
}
