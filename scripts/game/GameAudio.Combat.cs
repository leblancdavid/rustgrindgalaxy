using Godot;

public partial class GameAudio
{
    internal void Cast(PlayerController.AttackCue cue)
    {
        if (!_playback || cue.Miss || cue.Relayed || cue.Id is "strike" or "cut") return;
        if (cue.Id == "burst") { Play(Cue.Fire); return; }
        if (cue.Activation)
        {
            var active = SubmoduleCatalog.Active(cue.Id);
            float pitch = .9f + .04f*(int)active.Mineral;
            if (active.Role == SubmoduleRole.Defense) Play(Cue.Shield, pitch:pitch);
            else if (active.Role == SubmoduleRole.Movement) Play(Cue.Boost, -5, 1.18f*pitch);
            else if (active.Role == SubmoduleRole.Utility) Play(Cue.Charged, -5, .8f*pitch);
            return;
        }
        // Refresh a held beam or jet without retriggering the ignition.
        if (cue.Follow && cue.Id is ("prism_beam" or "flamethrower"))
        {
            ref float remaining = ref (cue.Id == "prism_beam" ? ref _beam : ref _torch);
            bool running = remaining > 0;
            remaining = cue.Lifetime;
            if (running) return;
        }
        // Keep the launch at the hand. Answer on the target side with the
        // falling pitch and contact of a bolt, splash, beam or blade. A fan
        // gets one pair, even if it has several targets.
        float dx = cue.To.X - cue.From.X;
        float gain = cue.Held || cue.Follow ? -3 : 0;
        void Fire(Cue launch, Cue? trail = null, float pitch = 1)
        {
            if (TryPlay(launch, gain, pitch) && trail.HasValue && Mathf.Abs(dx) > 8)
                Play(trail.Value, gain, pitch, dx);
        }
        switch (cue.Id)
        {
            case "flamethrower": Fire(Cue.Ignite); break;
            case "blast_furnace": Fire(Cue.Fire, pitch:.84f); break;
            case "cinder_mortar": Fire(Cue.Mortar, Cue.MortarAir); break;
            case "acid_spit": Fire(Cue.Acid, Cue.AcidSplash); break;
            case "spore_bloom": Fire(Cue.Spores, Cue.BloomPop); break;
            case "caustic_wake": Fire(Cue.Wake); break;
            case "ice_lance": Fire(Cue.Ice, Cue.IceTrail); break;
            case "frost_nova": Fire(Cue.Nova); break;
            case "shatter": Fire(Cue.Shatter); break;
            case "chain_lightning": Fire(Cue.Shock, Cue.ChainArc); break;
            case "velocity_cannon": Fire(Cue.Cannon, Cue.BoltTrail); break;
            case "static_discharge": Fire(Cue.Discharge); break;
            case "prism_beam": Fire(Cue.Light, Cue.RayTrail); break;
            case "judgment_mark": Play(Cue.Mark, gain, dx:dx); break;
            case "halo_blades": Fire(Cue.Blades, Cue.BladeSweep); break;
            case "executioner": Fire(Cue.Sever, Cue.VoidSlice); break;
            case "gravity_well": Play(Cue.Well, gain, dx:dx); break;
            case "void_rupture": Fire(Cue.Void, pitch:.88f); break;
        }
    }

    internal void MortarImpact(float dx)
    {
        if (Mathf.Abs(dx) < 495 && TryPlay(Cue.MortarBurst, dx:dx))
            Play(Cue.Debris, -2, 1.1f, dx);
    }

    internal void EnemyHit(EnemyBase enemy, float dx, int dealt, bool critical, bool periodic)
    {
        if (!_playback) return;
        bool armored = enemy is CombatDroneEnemy { IsGuardian:true } or BiomeMob { Species.Role:MobRole.Heavy };
        bool crystal = enemy is BiomeMob { Species.Body:MobBody.Crystal or MobBody.Bell or MobBody.Idol };
        bool destroyed = enemy.CurrentHealth == 0;
        // Heavy plating gives way once, as the shell passes half health.
        // This is an audible wear cue; it doesn't change resistance or HP.
        bool cracked = !destroyed && armored && enemy.CurrentHealth <= enemy.MaxHealth/2 &&
            enemy.CurrentHealth + dealt > enemy.MaxHealth/2;

        Cue sound = destroyed ? enemy switch
        {
            _ when armored => Cue.BreakHeavy,
            _ when crystal => Cue.BreakCrystal,
            BiomeMob { Species.Size:< 1 } or DroneEnemy => Cue.BreakLight,
            _ => Cue.Break
        } : enemy switch
        {
            _ when armored => Cue.HitPlate,
            _ when crystal => Cue.HitCrystal,
            BiomeMob { Species.Body:MobBody.Bloom or MobBody.Fungus or MobBody.Moth or MobBody.Beast
                or MobBody.Ray or MobBody.Serpent } => Cue.HitBloom,
            _ => Cue.Hit
        };
        bool accent = critical && !periodic;
        if (!periodic && !_press && (accent || dealt>=25))
            Play(Cue.Hammer,accent ? -2 : -4,armored ? .83f : 1,dx);
        if (!(cracked && TryPlay(Cue.Crack, accent ? -2 : 0, dx:dx)))
        {
            float gain = periodic && !destroyed ? -8 : accent ? -3 : 0;
            if (TryPlay(sound, gain, accent ? .88f : 1, dx) && sound == Cue.BreakHeavy)
                Play(Cue.Debris, dx:dx);
        }
        // Keep the critical audible if another member of the pack took the
        // shared impact slot, or this same hit broke the heavy's plating.
        if (accent) Play(Cue.Critical, dx:dx);
    }
}
