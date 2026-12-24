using System;

namespace BunnyBerserk
{
    public enum Stance { Fours, Rising, Up, Dropping }
    public enum BunnyClip { idle_fours, hop, run, rise_to_up, drop_to_fours, idle_up, aim_up, strafe_up, fire_up }
    public enum FoxState { Raid, Lunge, Flee, Leave }
    public enum CarrotState { Planted, WithFox, Ground, WithBunny, Gone }

    public struct BunnyInput
    {
        public Vec2 Move;      // world direction, length 0..1
        public bool Run, Fire;
        public bool HasAim;    // a cursor is aiming; otherwise the nearest fox in range is used
        public Vec2 Aim;
    }

    public sealed class Bunny
    {
        public Vec2 Pos, Knock;
        public float Heading, StanceTime, IdleTime, FireCooldown, RecoilLeft;
        public Stance Stance;
        public BunnyClip Clip;
        public bool Periscope, Aiming;
        public Vec2 AimPoint;
        public int Carrying, ShotsFired;
    }

    public sealed class Fox
    {
        public bool Alive;
        public Vec2 Pos;
        public float Heading, Gait, Speed, StateTime, Cooldown, Stun, Flash;
        public int Hp, Target, Carry;   // carrot indices, -1 for none
        public FoxState State;
    }

    public sealed class Carrot
    {
        public CarrotState State;
        public Vec2 Pos;
        public int Plot, Stack;         // plot index or -1; place in the bunny's stack
        public float GroundTime;
    }

    public struct Seed { public bool Alive; public Vec2 Pos, Vel; public float Y, VelY, Life; }

    /// <summary>The whole meadow raid. Fixed arrays, so stepping it allocates nothing.</summary>
    public sealed class RaidSim
    {
        public readonly Tuning T;
        public readonly Bunny Bunny = new Bunny();
        public readonly Fox[] Foxes;
        public readonly Carrot[] Carrots;
        public readonly Vec2[] Plots;
        public readonly Seed[] Seeds = new Seed[64];
        public int Poofed, Stolen, Returned;
        public event Action<Vec2> FoxPoofed;

        readonly Random rng;
        float spawnIn;

        public RaidSim(Tuning tuning = null, int seed = 1)
        {
            T = tuning ?? new Tuning();
            rng = new Random(seed);
            spawnIn = T.FirstFox;
            Foxes = new Fox[T.MaxFoxes];
            for (int i = 0; i < Foxes.Length; i++) Foxes[i] = new Fox { Target = -1, Carry = -1 };

            Plots = new Vec2[T.BedColumns * T.BedRows];
            Carrots = new Carrot[Plots.Length];
            for (int i = 0; i < Plots.Length; i++)
            {
                int c = i % T.BedColumns, r = i / T.BedColumns;
                Plots[i] = new Vec2(
                    T.BedCentre.X + ((c + 0.5f) / T.BedColumns - 0.5f) * T.BedSize.X,
                    T.BedCentre.Z + ((r + 0.5f) / T.BedRows - 0.5f) * T.BedSize.Z);
                Carrots[i] = new Carrot();
                Plant(i, i);
            }
        }

        public int CountCarrots(CarrotState s)
        {
            int n = 0;
            for (int i = 0; i < Carrots.Length; i++) if (Carrots[i].State == s) n++;
            return n;
        }

        public void Step(float dt, BunnyInput input)
        {
            StepSeeds(dt);
            StepBunny(dt, input);
            StepFoxes(dt);
            StepCarrots(dt);
        }

        // ---------- bunny ----------
        void StepBunny(float dt, BunnyInput input)
        {
            Bunny b = Bunny;
            float mag = Math.Min(1f, input.Move.Length);
            bool moving = mag > 0.1f;
            Vec2 dir = moving ? input.Move.Normalized : new Vec2(0, 0);

            b.FireCooldown -= dt;
            b.RecoilLeft = moving ? 0f : Math.Max(0f, b.RecoilLeft - dt);

            // sit up and look around after a quiet moment
            b.IdleTime = b.Stance == Stance.Fours && !moving && !input.Fire ? b.IdleTime + dt : 0f;
            if (b.IdleTime > T.PeriscopeAfter) b.Periscope = true;
            if (moving || input.Fire) b.Periscope = false;
            bool wantUp = input.Fire || b.Periscope;

            b.StanceTime += dt;
            if (b.Stance == Stance.Rising && b.StanceTime >= T.TransitionTime) SetStance(Stance.Up);
            else if (b.Stance == Stance.Dropping && b.StanceTime >= T.TransitionTime) SetStance(Stance.Fours);
            if (b.Stance == Stance.Fours && wantUp) SetStance(Stance.Rising);
            else if (b.Stance == Stance.Up && !wantUp && b.RecoilLeft <= 0f) SetStance(Stance.Dropping);

            float speed = 0f;
            if (moving)
                speed = b.Stance == Stance.Fours ? (input.Run ? T.RunSpeed : T.HopSpeed)
                      : b.Stance == Stance.Up ? T.UprightSpeed : T.TransitionSpeed;
            b.Pos += dir * (speed * dt) + b.Knock * dt;
            b.Knock *= (float)Math.Exp(-6f * dt);
            b.Pos.X = Clamp(b.Pos.X, -T.FieldHalfSize, T.FieldHalfSize);
            b.Pos.Z = Clamp(b.Pos.Z, -T.FieldHalfSize, T.FieldHalfSize);

            b.Aiming = input.Fire && FindAim(input, out b.AimPoint);
            float want = b.Heading;
            Vec2 toAim = b.AimPoint - b.Pos;
            if (b.Aiming && b.Stance != Stance.Fours && toAim.Length > 0.1f) want = toAim.Heading;
            else if (moving) want = dir.Heading;
            b.Heading = Turn(b.Heading, want, T.TurnRate * dt);

            if (input.Fire && b.Stance == Stance.Up && b.FireCooldown <= 0f)
            {
                b.FireCooldown = T.FireInterval;
                if (!moving) b.RecoilLeft = T.RecoilTime;
                b.ShotsFired++;
                for (int i = 0; i < T.Spread.Length; i++) Shoot(b.Heading + T.Spread[i]);
            }

            switch (b.Stance)
            {
                case Stance.Rising: b.Clip = BunnyClip.rise_to_up; break;
                case Stance.Dropping: b.Clip = BunnyClip.drop_to_fours; break;
                case Stance.Fours: b.Clip = !moving ? BunnyClip.idle_fours : input.Run ? BunnyClip.run : BunnyClip.hop; break;
                default:
                    b.Clip = moving ? BunnyClip.strafe_up : b.RecoilLeft > 0f ? BunnyClip.fire_up
                           : input.Fire ? BunnyClip.aim_up : BunnyClip.idle_up;
                    break;
            }
        }

        void SetStance(Stance s) { Bunny.Stance = s; Bunny.StanceTime = 0f; }

        bool FindAim(BunnyInput input, out Vec2 aim)
        {
            aim = input.Aim;
            if (input.HasAim) return true;
            float best = T.AutoAimRange; bool found = false;
            for (int i = 0; i < Foxes.Length; i++)
            {
                if (!Foxes[i].Alive) continue;
                float d = Vec2.Distance(Foxes[i].Pos, Bunny.Pos);
                if (d < best) { best = d; aim = Foxes[i].Pos; found = true; }
            }
            return found;
        }

        void Shoot(float heading)
        {
            for (int i = 0; i < Seeds.Length; i++)
            {
                if (Seeds[i].Alive) continue;
                Seeds[i] = new Seed
                {
                    Alive = true, Life = T.SeedLife, Y = T.MuzzleHeight, VelY = T.SeedSpeed * T.SeedLift,
                    Pos = Bunny.Pos + Vec2.FromHeading(Bunny.Heading) * T.MuzzleForward,
                    Vel = Vec2.FromHeading(heading) * T.SeedSpeed
                };
                return;
            }
        }

        void StepSeeds(float dt)
        {
            for (int i = 0; i < Seeds.Length; i++)
            {
                if (!Seeds[i].Alive) continue;
                Seeds[i].Life -= dt;
                Seeds[i].VelY -= T.SeedGravity * dt;
                Seeds[i].Y += Seeds[i].VelY * dt;
                Seeds[i].Pos += Seeds[i].Vel * dt;
                if (Seeds[i].Life <= 0f || Seeds[i].Y < 0f) Seeds[i].Alive = false;
            }
        }

        // ---------- foxes ----------
        void StepFoxes(float dt)
        {
            spawnIn -= dt;
            if (spawnIn <= 0f && AnyGrabbable())
                for (int i = 0; i < Foxes.Length; i++)
                    if (!Foxes[i].Alive)
                    {
                        SpawnFox(i, Vec2.FromHeading((float)(rng.NextDouble() * Math.PI * 2)) * T.SpawnRadius);
                        spawnIn = T.FoxSpawnEvery;
                        break;
                    }
            for (int i = 0; i < Foxes.Length; i++) if (Foxes[i].Alive) StepFox(i, dt);
        }

        public void SpawnFox(int slot, Vec2 pos)
        {
            Fox f = Foxes[slot];
            f.Alive = true; f.Pos = pos; f.Heading = (pos * -1f).Heading; f.Hp = T.FoxHp;
            f.State = FoxState.Raid; f.Target = f.Carry = -1;
            f.Gait = f.Speed = f.StateTime = f.Cooldown = f.Stun = f.Flash = 0f;
        }

        void StepFox(int slot, float dt)
        {
            Fox f = Foxes[slot];
            f.StateTime += dt; f.Cooldown -= dt; f.Stun -= dt; f.Speed = 0f;
            f.Flash = Math.Max(0f, f.Flash - dt * 4f);
            float toBunny = Vec2.Distance(f.Pos, Bunny.Pos);

            if (f.Stun <= 0f)
            {
                if (f.State == FoxState.Leave && PickTarget(slot) >= 0) f.State = FoxState.Raid;
                switch (f.State)
                {
                    case FoxState.Raid:
                        if (f.Target < 0 || !Grabbable(f.Target)) f.Target = PickTarget(slot);
                        if (toBunny < T.FoxSight && f.Cooldown <= 0f) { f.State = FoxState.Lunge; f.StateTime = 0f; }
                        else if (f.Target < 0) f.State = FoxState.Leave;
                        else if (Steer(f, Carrots[f.Target].Pos, T.FoxWalk, dt) < T.FoxGrab)
                        {
                            Carrot c = Carrots[f.Target];
                            c.State = CarrotState.WithFox; c.Plot = -1;
                            f.Carry = f.Target; f.Target = -1; f.State = FoxState.Flee;
                        }
                        break;
                    case FoxState.Lunge:
                        Steer(f, Bunny.Pos, T.FoxLunge, dt);
                        if (toBunny < T.NipRange)
                        {
                            Vec2 away = (Bunny.Pos - f.Pos).Normalized;
                            if (away.Length < 0.5f) away = Vec2.FromHeading(f.Heading);
                            Bunny.Knock = away * T.NipKnock;
                            f.State = FoxState.Raid; f.Cooldown = 2.5f;
                        }
                        else if (f.StateTime > 1f) { f.State = FoxState.Raid; f.Cooldown = 1.5f; }
                        break;
                    default:
                        Vec2 outward = f.Pos.Length > 0.1f ? f.Pos.Normalized : new Vec2(1, 0);
                        Steer(f, outward * (T.EscapeRadius + 1f), f.State == FoxState.Flee ? T.FoxFlee : T.FoxWalk, dt);
                        if (f.Pos.Length > T.EscapeRadius)
                        {
                            if (f.Carry >= 0) { Carrots[f.Carry].State = CarrotState.Gone; Stolen++; }
                            f.Carry = -1; f.Alive = false;
                            return;
                        }
                        break;
                }
            }
            if (f.Carry >= 0) Carrots[f.Carry].Pos = f.Pos;

            for (int i = 0; i < Seeds.Length; i++)
            {
                if (!Seeds[i].Alive || Seeds[i].Y > T.FoxHitHeight || Vec2.Distance(Seeds[i].Pos, f.Pos) > T.FoxHitRadius) continue;
                Seeds[i].Alive = false;
                f.Hp--; f.Flash = 1f;
                if (f.Carry >= 0)   // the first hit always costs the fox its carrot
                {
                    Carrot c = Carrots[f.Carry];
                    c.State = CarrotState.Ground; c.Pos = f.Pos; c.GroundTime = 0f;
                    f.Carry = f.Target = -1; f.Stun = T.FoxStun; f.Cooldown = 0.5f; f.State = FoxState.Raid;
                }
                if (f.Hp > 0) continue;
                f.Alive = false; Poofed++;
                FoxPoofed?.Invoke(f.Pos);
                return;
            }
        }

        float Steer(Fox f, Vec2 target, float speed, float dt)
        {
            Vec2 to = target - f.Pos;
            float dist = to.Length;
            if (dist < 1e-3f) return dist;
            f.Pos += to.Normalized * Math.Min(dist, speed * dt);
            f.Heading = Turn(f.Heading, to.Heading, 10f * dt);
            f.Speed = speed; f.Gait += speed * 7f * dt;
            return dist;
        }

        int PickTarget(int slot)
        {
            int best = -1; float bestDist = float.MaxValue;
            for (int c = 0; c < Carrots.Length; c++)
            {
                if (!Grabbable(c)) continue;
                bool claimed = false;
                for (int o = 0; o < Foxes.Length; o++) if (o != slot && Foxes[o].Alive && Foxes[o].Target == c) claimed = true;
                float d = Vec2.Distance(Carrots[c].Pos, Foxes[slot].Pos);
                if (!claimed && d < bestDist) { best = c; bestDist = d; }
            }
            return best;
        }

        bool Grabbable(int c) => Carrots[c].State == CarrotState.Planted || Carrots[c].State == CarrotState.Ground;
        bool AnyGrabbable()
        {
            for (int c = 0; c < Carrots.Length; c++) if (Grabbable(c)) return true;
            return false;
        }

        // ---------- carrots ----------
        void StepCarrots(float dt)
        {
            Bunny b = Bunny;
            bool inBed = Math.Abs(b.Pos.X - T.BedCentre.X) < T.BedSize.X / 2 + T.BedMargin
                      && Math.Abs(b.Pos.Z - T.BedCentre.Z) < T.BedSize.Z / 2 + T.BedMargin;
            int stack = 0, gone = 0;
            for (int i = 0; i < Carrots.Length; i++)
            {
                Carrot c = Carrots[i];
                if (c.State == CarrotState.Ground)
                {
                    c.GroundTime += dt;
                    if (Vec2.Distance(c.Pos, b.Pos) < T.PickupRange) c.State = CarrotState.WithBunny;
                }
                if (c.State == CarrotState.WithBunny)
                {
                    int plot = inBed ? FreePlot() : -1;
                    if (plot >= 0) { Plant(i, plot); Returned++; }
                    else { c.Stack = stack++; c.Pos = b.Pos; }
                }
                if (c.State == CarrotState.Gone) gone++;
            }
            b.Carrying = stack;
            if (gone == Carrots.Length) for (int i = 0; i < Carrots.Length; i++) Plant(i, i);   // the patch regrows
        }

        int FreePlot()
        {
            for (int p = 0; p < Plots.Length; p++)
            {
                bool used = false;
                for (int c = 0; c < Carrots.Length; c++) if (Carrots[c].State == CarrotState.Planted && Carrots[c].Plot == p) used = true;
                if (!used) return p;
            }
            return -1;
        }

        void Plant(int carrot, int plot)
        {
            Carrot c = Carrots[carrot];
            c.State = CarrotState.Planted; c.Plot = plot; c.Pos = Plots[plot];
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        static float Turn(float from, float to, float amount)
        {
            double d = Math.IEEERemainder(to - from, Math.PI * 2);
            return from + (float)d * Math.Min(1f, amount);
        }
    }
}
