using Host.Contracts.Sky;
using static System.MathF;

namespace SkyPilotModule;

public sealed partial class Pilot
{
    private const int Owl = 3, Warden = 4, Raider = 5, Pylon = 6, Ray = 7, Colossus = 8;
    private static int Tier(int stage) => stage switch
    {
        Route.Docks or Route.Reef => 1,
        Route.Forge or Route.Belfry => 2,
        _ => stage
    };

    private static bool CanHit(Foe f) => f.Delay == 0 && f.Hp > 0 && !f.Shielded;

    private static void Escort(Flight a, Island map, List<Cue> cues)
    {
        var ship = a.Ship!;
        ship.Moving = Range(a, ship.X, ship.Y) <= 152;
        if (!ship.Moving) return;
        var goal = ship.Waypoint < map.Nodes.Length ? map.Nodes[ship.Waypoint] : map.Gate;
        float dx = goal.X - ship.X, dy = goal.Y - ship.Y;
        float length = Distance(dx, dy);
        const float speed = 1.18f;
        if (length > speed)
        {
            ship.X += speed * dx / length;
            ship.Y += speed * dy / length;
            return;
        }

        ship.X = goal.X;
        ship.Y = goal.Y;
        if (ship.Waypoint == map.Nodes.Length)
        {
            ship.Moving = false;
            a.Ready = true;
            return;
        }
        ship.Waypoint++;
        a.Trip.Coins += 3;
        a.Trip.Score += 250;
        cues.Add(new("node", ship.X, ship.Y));
    }

    private static void ChaseSkiff(Flight a, Foe f, List<Cue> cues)
    {
        if (a.Ready) return;
        var ship = a.Ship!;
        float dx = ship.X - f.X, dy = ship.Y - f.Y;
        float length = Distance(dx, dy);
        f.Heading = Atan2(dy, dx);
        // Once armed, the raider stays put. Keep sailing or dash through it to save the ship.
        if (f.Pattern == 0 && length > 54)
        {
            f.X += dx / length * 2.95f;
            f.Y += dy / length * 2.95f;
            return;
        }
        if (++f.Pattern == 1) cues.Add(new("alarm", f.X, f.Y));
        if (f.Pattern < 60) return;
        f.Pattern = -1;
        f.Hp = 0;
        cues.Add(new("storm", f.X, f.Y));
        if (Range(a, f.X, f.Y) < 95) Hurt(a, 16, cues);
        if (length >= 95) return;
        ship.Hull = Math.Max(0, ship.Hull - 1);
        ship.Flash = 36;
        cues.Add(new("breach", ship.X, ship.Y));
    }

    private static void ForgeAttack(Flight a, Foe f, List<Cue> cues)
    {
        if (f.Shielded && !a.Foes.Any(e => e.Kind == Pylon && e.Hp > 0))
        {
            f.Shielded = false;
            f.Age = 0;
            a.Enraged = true;
            cues.Add(new("exposed", f.X, f.Y));
        }

        // Alternate locked lanes, then crossfire. Warnings never track the player after lock.
        if (f.Age % (f.Shielded ? 150 : 124) == 32)
        {
            bool vertical = f.Pattern++ % 2 == 0;
            if (!f.Shielded || vertical) a.Beams.Add(new(true, a.X));
            if (!f.Shielded || !vertical) a.Beams.Add(new(false, a.Y));
            cues.Add(new("lock", a.X, a.Y));
        }
        if (f.Shielded)
        {
            if (f.Age % 96 != 48) return;
            for (int i = 0; i < 10; i++)
                a.Bolts.Add(new(f.X, f.Y, f.Age * .009f + i * Tau / 10, 2.6f, 10, true));
        }
        else
        {
            float orbit = f.Age * .014f;
            f.X += Math.Clamp(640 + 360 * Sin(orbit) - f.X, -3, 3);
            f.Y += Math.Clamp(315 + 143 * Sin(orbit * 2) - f.Y, -2.5f, 2.5f);
            if (f.Age % 72 != 48) return;
            float dir = Atan2(a.Y - f.Y, a.X - f.X);
            for (int i = -2; i <= 2; i++)
                a.Bolts.Add(new(f.X, f.Y, dir + i * .21f, 4.3f, 12, true));
        }
        cues.Add(new("enemy", f.X, f.Y));
    }

    private static void CrossingAttack(Flight a, Foe f, List<Cue> cues)
    {
        bool ray = f.Kind == Ray;
        if (!a.Enraged && f.Hp * 2 <= f.Max)
        {
            a.Enraged = true;
            cues.Add(new("storm", f.X, f.Y));
        }
        float dir = Atan2(a.Y - f.Y, a.X - f.X);
        void Volley(int count, float step, float speed)
        {
            for (int i = 0; i < count; i++)
                a.Bolts.Add(new(f.X, f.Y, dir + (i - (count - 1) / 2f) * step, speed, 11, true));
            cues.Add(new("enemy", f.X, f.Y));
        }
        if (ray)
        {
            int beat = f.Age % 172;
            if (beat == 48) { f.Heading = dir; cues.Add(new("lock", f.X, f.Y)); }
            if (beat < 48) f.Heading = dir + PI / 2;
            float speed = beat < 48 ? 1.7f : beat is >= 98 and < 134 ? 12 : 0;
            f.X = Math.Clamp(f.X + speed * Cos(f.Heading), 96, 1184);
            f.Y = Math.Clamp(f.Y + speed * Sin(f.Heading), 119, 602);
            if (beat == 138) Volley(a.Enraged ? 9 : 4, a.Enraged ? .21f : PI / 2, 4.1f);
            if (Range(a, f.X, f.Y) < 62) Hurt(a, 19, cues);
            return;
        }
        int clock = f.Age % 220;
        if (clock == 1) cues.Add(new("lock", f.X, f.Y));
        if (clock == 54) Volley(12, Tau / 12, 2.6f);
        // The second wave only starts on a downbeat, even if the phase changes mid-cycle.
        if (clock == 1) f.Pattern = a.Enraged ? 2 : 1;
        float distance = Range(a, f.X, f.Y);
        for (int i = 0; i < f.Pattern; i++)
        {
            int age = clock - 54 - i * 48;
            if (age == 0) cues.Add(new("bell", f.X, f.Y));
            if (age >= 0 && Abs(distance - age * 6) <= 16) Hurt(a, 17, cues);
        }
        if (distance < 54) Hurt(a, 14, cues);
    }

    private static void SealRifts(Flight a, Island map, List<Cue> cues)
    {
        for (int i = 0; i < 2; i++)
        {
            Point point = map.Nodes[i];
            if ((a.Rifts & 1 << i) == 0 || Range(a, point.X, point.Y) > 68) continue;
            a.Rifts &= ~(1 << i);
            a.DashCd = a.ShieldCd = 0;
            a.Trip.Score += 750;
            cues.Add(new("seal", point.X, point.Y));
            if (a.Rifts != 0) continue;
            var owl = a.Foes.Single(f => f.Kind == Owl);
            owl.Shielded = false;
            a.Bolts.RemoveAll(b => b.Hostile);
            a.Storms.Clear();
            cues.Add(new("unbound", owl.X, owl.Y));
        }
    }

    private static void Lightning(Flight a, List<Cue> cues)
    {
        float x = a.X, y = a.Y;
        var targets = a.Foes.Where(CanHit).ToList();
        for (int hop = 0; hop < 4 && targets.Count > 0; hop++)
        {
            var target = targets.MinBy(f => Distance(f.X - x, f.Y - y))!;
            if (Distance(target.X - x, target.Y - y) > 360) break;
            targets.Remove(target);
            a.Arcs.Add(new(x, y, target.X, target.Y));
            x = target.X;
            y = target.Y;
            Hit(a, target, 72, cues);
            if (hop == 0) cues.Add(new("arc", x, y));
        }
    }
}
