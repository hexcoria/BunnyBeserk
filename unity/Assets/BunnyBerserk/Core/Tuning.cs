namespace BunnyBerserk
{
    /// <summary>Every gameplay number in one place. Metres, seconds, radians.</summary>
    public sealed class Tuning
    {
        // bunny
        public float HopSpeed = 1.4f, RunSpeed = 4f, UprightSpeed = 1.3f, TransitionSpeed = 1f;
        public float TransitionTime = 8f / 30f, RecoilTime = 0.4f, PeriscopeAfter = 3f, TurnRate = 12f;
        public float FieldHalfSize = 14f;

        // launcher
        public float FireInterval = 0.35f, SeedSpeed = 9f, SeedLift = 0.12f, SeedGravity = 3f, SeedLife = 1.2f;
        public float MuzzleHeight = 0.35f, MuzzleForward = 0.3f;
        public float[] Spread = { -0.16f, 0f, 0.16f };
        public float AutoAimRange = 7f;

        // foxes
        public int MaxFoxes = 2, FoxHp = 4;
        public float FoxWalk = 2f, FoxFlee = 3f, FoxLunge = 4.2f, FoxSight = 2.2f, FoxSpawnEvery = 5f, FirstFox = 2f;
        public float FoxStun = 0.8f, FoxHitRadius = 0.32f, FoxHitHeight = 0.6f, FoxGrab = 0.2f;
        public float NipRange = 0.35f, NipKnock = 3.5f, SpawnRadius = 13f, EscapeRadius = 15f;

        // carrots
        public int BedColumns = 4, BedRows = 3;
        public float PickupRange = 0.45f;
        public Vec2 BedCentre = new Vec2(2f, 2f), BedSize = new Vec2(2f, 1.2f);
        public float BedMargin = 0.2f;
    }
}
