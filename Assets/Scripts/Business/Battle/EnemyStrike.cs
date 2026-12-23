namespace RainPost
{
    public sealed class EnemyStrike
    {
        public const float Impact = .72f;
        public const float Duration = 1.32f;
        public float Start { get; }
        public int HealthBefore { get; }
        public int ShieldBefore { get; }
        public int Damage { get; private set; }
        public int Absorbed { get; private set; }
        public bool Broken => Absorbed > 0 && Absorbed == ShieldBefore;
        public bool Resolved { get; private set; }
        internal bool Started { get; set; }

        internal EnemyStrike(Combat fight, float start)
        {
            Start = start;
            HealthBefore = fight.Hp;
            ShieldBefore = fight.Shield;
        }

        internal void Resolve(Combat fight)
        {
            if (Resolved) return;
            if (!fight.ResolveStrike()) throw new System.InvalidOperationException(fight.Message);
            Absorbed = ShieldBefore - fight.Shield;
            Damage = HealthBefore - fight.Hp;
            Resolved = true;
        }
    }
}
