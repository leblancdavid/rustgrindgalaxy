public sealed class ResolvedModuleEffects
{
    private readonly float[] _strength = new float[System.Enum.GetValues<TrickEffect>().Length];
    public float this[TrickEffect effect] => _strength[(int)effect];
    internal void Add(TrickEffect effect, float value)
    {
        _strength[(int)effect] += value;
        // Preserve multiplicative stacking on older gear with duplicate rolls.
        if (effect == TrickEffect.HangTime)
            HangTimeGravityMultiplier = System.Math.Clamp(HangTimeGravityMultiplier * (1 - 0.18f * value), 0.45f, 1f);
        if (effect == TrickEffect.MagLockStability)
            BalanceDifficultyRate *= System.Math.Clamp(1 - 0.30f * value, 0.1f, 1f);
        if (effect == TrickEffect.LaunchHeight)
            LaunchHeightBonus += 32f * value;
    }

    public float LandingDamage => 2 * this[TrickEffect.LandingShockwave];
    public float LandingArmorSeconds => 0.25f * this[TrickEffect.HeatShieldLanding];
    public float FlipDamage => 2 * this[TrickEffect.FlipImpact];
    public float FlipGuardSeconds => 0.16f * this[TrickEffect.EmberGuardFrame];
    public float FlipSpeedBonus => 48 * this[TrickEffect.SpeedLoop];
    public float GrabReleaseDamage => 2 * this[TrickEffect.AcidVentRelease];
    public float GrabShield => this[TrickEffect.ShieldHold];
    public float LaunchHeightBonus { get; set; }
    public float BurstTakeoffSpeedBonus => 22 * this[TrickEffect.BurstTakeoff];
    public float HangTimeGravityMultiplier { get; private set; } = 1;
    public float RailSpeedBonus => 30 * this[TrickEffect.RailSpeed];
    public float RailEntryArmorSeconds => 0.18f * this[TrickEffect.ArmorOnRailEntry];
    public float GrindContactDamage => 2 * this[TrickEffect.SparkTrail];
    public float BalanceDifficultyRate { get; private set; } = 1;
}
