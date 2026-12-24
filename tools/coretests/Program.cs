// Plays the game rules without Unity:  dotnet run --project tools/coretests
using System;
using BunnyBerserk;

static class Program
{
    const float Dt = 1f / 60f;
    static int failed;

    static void Check(string name, bool ok) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + name); if (!ok) failed++; }

    static bool RunUntil(RaidSim s, float seconds, BunnyInput input, Func<bool> done)
    {
        for (float t = 0; t < seconds; t += Dt) { s.Step(Dt, input); if (done()) return true; }
        return false;
    }

    static RaidSim Quiet() => new RaidSim(new Tuning { FirstFox = 1e9f });   // no foxes unless a test adds one

    // a fox beside the bed, with the bunny too far off to provoke it
    static RaidSim WithThief()
    {
        var s = Quiet(); s.Bunny.Pos = new Vec2(-3, -3);
        s.SpawnFox(0, new Vec2(6, 2));
        if (!RunUntil(s, 10, default, () => s.Foxes[0].Carry >= 0)) throw new Exception("the fox never took a carrot");
        return s;
    }

    static int Main()
    {
        var none = default(BunnyInput);
        var right = new BunnyInput { Move = new Vec2(1, 0) };

        var s = Quiet();
        RunUntil(s, 1, right, () => false);
        Check("hops on all fours", s.Bunny.Clip == BunnyClip.hop && Math.Abs(s.Bunny.Pos.X - 1.4f) < 0.05f);
        RunUntil(s, 1, new BunnyInput { Move = new Vec2(1, 0), Run = true }, () => false);
        Check("runs", s.Bunny.Clip == BunnyClip.run && s.Bunny.Pos.X > 5f);
        Check("sits up after idling", RunUntil(s, 5, none, () => s.Bunny.Clip == BunnyClip.idle_up));
        Check("drops down to move", RunUntil(s, 1, right, () => s.Bunny.Clip == BunnyClip.hop));

        s = Quiet();
        var fireMove = new BunnyInput { Move = new Vec2(1, 0), Fire = true };
        RunUntil(s, 1, fireMove, () => false);
        float x = s.Bunny.Pos.X; int shots = s.Bunny.ShotsFired;
        RunUntil(s, 1, fireMove, () => false);
        Check("keeps moving while firing", s.Bunny.Pos.X - x > 1.2f && s.Bunny.ShotsFired > shots && s.Bunny.Clip == BunnyClip.strafe_up);
        s = Quiet();
        RunUntil(s, 1, new BunnyInput { Fire = true }, () => s.Bunny.ShotsFired == 1);
        int seeds = 0; foreach (var sd in s.Seeds) if (sd.Alive) seeds++;
        Check("each shot is three seeds", seeds == 3);

        s = WithThief();
        Check("thief gets away with one carrot", RunUntil(s, 10, none, () => s.Stolen == 1) && s.CountCarrots(CarrotState.Planted) == 11);

        s = WithThief();
        s.Bunny.Pos = s.Foxes[0].Pos + new Vec2(-2, 0);
        bool dropped = RunUntil(s, 3, new BunnyInput { Fire = true }, () => s.CountCarrots(CarrotState.Ground) == 1);
        Check("first hit drops the carrot, auto-aimed", dropped && s.Foxes[0].Alive && s.Foxes[0].Carry < 0 && s.Foxes[0].Stun > 0);
        Vec2 at = default; foreach (var c in s.Carrots) if (c.State == CarrotState.Ground) at = c.Pos;
        s.Foxes[0].Alive = false; s.Bunny.Pos = at; s.Step(Dt, none);
        Check("bunny picks it up", s.Bunny.Carrying == 1);
        s.Bunny.Pos = s.T.BedCentre; s.Step(Dt, none);
        Check("bunny replants it", s.Returned == 1 && s.Bunny.Carrying == 0 && s.CountCarrots(CarrotState.Planted) == 12);

        s = Quiet(); s.SpawnFox(0, new Vec2(5, 5)); int poofs = 0; s.FoxPoofed += _ => poofs++;
        Check("four hits poof a fox", RunUntil(s, 15, new BunnyInput { Fire = true }, () => s.Poofed == 1) && poofs == 1 && !s.Foxes[0].Alive);

        s = Quiet(); s.Bunny.Pos = new Vec2(-5, 0); s.SpawnFox(0, new Vec2(-5, 1.5f));
        Check("fox lunges and knocks the bunny back", RunUntil(s, 3, none, () => s.Bunny.Knock.Length > 1f));

        s = Quiet(); foreach (var c in s.Carrots) c.State = CarrotState.Gone; s.Step(Dt, none);
        Check("patch regrows when every carrot is gone", s.CountCarrots(CarrotState.Planted) == 12);

        // long random play: carrots are never duplicated or lost track of
        var rng = new Random(7); bool sane = true; int stolen = 0, poofed = 0, returned = 0;
        for (int game = 0; game < 20; game++)
        {
            s = new RaidSim(null, game);
            var input = none;
            for (int i = 0; i < 60 * 300; i++)
            {
                if (i % 40 == 0) input = new BunnyInput { Move = new Vec2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1), Run = rng.Next(2) == 0, Fire = rng.Next(2) == 0 };
                s.Step(Dt, input);
                int inMouths = 0; foreach (var f in s.Foxes) if (f.Alive && f.Carry >= 0) inMouths++;
                var plots = new bool[s.Plots.Length];
                foreach (var c in s.Carrots) if (c.State == CarrotState.Planted) { sane &= !plots[c.Plot]; plots[c.Plot] = true; }
                sane &= inMouths == s.CountCarrots(CarrotState.WithFox) && s.Bunny.Carrying == s.CountCarrots(CarrotState.WithBunny) && !float.IsNaN(s.Bunny.Pos.X);
            }
            stolen += s.Stolen; poofed += s.Poofed; returned += s.Returned;
        }
        Check($"100 minutes of random play stays consistent (stolen {stolen}, poofed {poofed}, returned {returned})", sane && stolen > 0 && poofed > 0);

        s = new RaidSim(); s.Step(Dt, fireMove);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 60 * 60; i++) s.Step(Dt, fireMove);
        Check("a minute of play allocates no memory", GC.GetAllocatedBytesForCurrentThread() == before);

        Console.WriteLine(failed == 0 ? "All passed" : failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
