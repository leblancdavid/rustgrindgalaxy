using Godot;
using System.Collections.Generic;

public partial class GameAudio : Node
{
    public enum Cue
    {
        Click, Focus, Probe, Launch, Equip, Vent, Knock, Docks,
        Jump, Charged, Land, Perfect, Trick, Catch, Grab, Release, Grind, Leave, Creak, Snap,
        Crash, Reform, Boost, Spring, Crate, Quartz, Loot, Mineral, Salvage, Spill,
        Beacon, Count, Go, Denied, Extract,
        Hit, Break, Block, Damage, LowHull, Shield, Ice, Fire, Shock, Light, Acid, Void,
        Ready, Ultimate, Down, Alarm, Shot, Tick, Press, Pounce, Dive, Tread, Fuse, Blast, PulseHit,
        LandRock, LandSand, LandSnow, LandLeaf, LandReef, Joint, JointSoft, Whiz,
        Spot, Snarl, Sputter, BreakLight, BreakHeavy, BreakCrystal,
        KeeperDrive, FangDrive, SporeDrive, SunDrive, HollowDrive, CrownDrive,
        HitPlate, HitBloom, HitCrystal, Crack, Critical, Debris,
        Ignite, Mortar, MortarAir, MortarBurst, Spores, BloomPop, AcidSplash, Wake, WakeDrop,
        IceTrail, Nova, Shatter, ChainArc, Cannon, BoltTrail, Discharge, RayTrail,
        Mark, Blades, BladeSweep, Sever, VoidSlice, Well, Combo, Hydraulic, Seal,
        ShieldBreak, Suspension, Hammer
    }

    private sealed class Effect(float db, int delay, bool ui, AudioStreamPlayer[] takes)
    {
        public readonly AudioStreamPlayer[] Takes = takes;
        public readonly bool UI = ui;
        public readonly float Db = db;
        public readonly ulong Delay = (ulong)delay;
        public ulong Next;
        public int Index;
    }

    private readonly Dictionary<Cue, Effect> _effects = new();
    private readonly System.Random _variation = new(731);
    private bool _playback;
    private GameSettings _settings;
    private const string Folder = "res://assets/audio/";
    private readonly AudioEffectPanner _left = new(), _right = new();
    private int _nightEffect;
    private bool Headphones => _settings.Preset == ListeningPreset.Headphones;
    private bool CombatFocus => _settings.Preset == ListeningPreset.Combat;

    public override void _Ready()
    {
        // Headless checks can inspect the clips without starting the dummy mixer.
        _playback = DisplayServer.GetName() != "headless";
        _settings = GetParent<GameState>().Settings;
        foreach (string bus in GameSettings.Buses)
            AddBus(bus);
        AudioServer.SetBusSend(AudioServer.GetBusIndex(GameSettings.BoardBus), "SFX");
        PrepareReflections();
        PrepareMusic();
        // The ride camera follows a 2D simulation. Keep the board in the
        // center and pan distant attacks gently, with both sides under the SFX fader.
        foreach (var (name, panner) in new[] { ("Left", _left), ("Right", _right) })
        {
            int bus = AddBus(name);
            AudioServer.SetBusSend(bus, "SFX");
            AudioServer.AddBusEffect(bus, panner);
        }
        // Restrain the metallic edge of overlapping shots on SFX.
        // Keep the peak limiter last in every mix.
        int effects = AudioServer.GetBusIndex("SFX");
        AudioServer.AddBusEffect(effects, new AudioEffectHighShelfFilter
            { CutoffHz = 3200, Gain = .915f, Resonance = .5f, Db = AudioEffectFilter.FilterDB.Filter6Db });
        AudioServer.AddBusEffect(effects, new AudioEffectCompressor
            { Threshold = -12, Ratio = 2, AttackUs = 1400, ReleaseMs = 115, Gain = 0, Mix = .7f });
        _nightEffect = AudioServer.GetBusEffectCount(0);
        // Keep a portion of the direct attack: a flyer can already be
        // compressing the mix when a second enemy starts its warning.
        AudioServer.AddBusEffect(0, new AudioEffectCompressor
            { Threshold = -23, Ratio = 3.5f, AttackUs = 850, ReleaseMs = 175, Gain = 2, Mix = .76f });
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -2.3f, PreGainDb = 2 });
        _settings.MixChanged += ApplyPreset;

        void Add(Cue cue, float db, int delay = 75, int takes = 1, bool ui = false)
        {
            var voices = new AudioStreamPlayer[takes];
            for (int i = 0; i < takes; i++)
            {
                string name = i == 0 ? cue.ToString() : $"{cue}{i+1}";
                var voice = Stem(name, ui ? "UI" : "SFX");
                voice.ProcessMode = ui ? ProcessModeEnum.Always : ProcessModeEnum.Pausable;
                voice.Stream = GD.Load<AudioStreamWav>($"{Folder}{name}.wav");
                voices[i] = voice;
            }
            _effects.Add(cue, new(db, delay, ui, voices));
        }

        Add(Cue.Click, -17, ui:true);
        Add(Cue.Focus, -24, 85, ui:true);
        Add(Cue.Probe, -13, ui:true);
        Add(Cue.Launch, -12, ui:true);
        Add(Cue.Equip, -15, ui:true);
        Add(Cue.Vent, -16, ui:true);
        Add(Cue.Knock, -9, 0, ui:true);
        Add(Cue.Docks, -12, ui:true);
        Add(Cue.Jump, -11);
        Add(Cue.Charged, -16);
        Add(Cue.Land, -9, 95, 3);
        Add(Cue.LandRock, -10, takes:3);
        Add(Cue.LandSand, -11, takes:3);
        Add(Cue.LandSnow, -11, takes:3);
        Add(Cue.LandLeaf, -12, takes:3);
        Add(Cue.LandReef, -10, takes:3);
        Add(Cue.Joint, -17, 80, 2);
        Add(Cue.JointSoft, -18, takes:2);
        Add(Cue.Whiz, -16, 225, 3);
        Add(Cue.Perfect, -12);
        Add(Cue.Combo, -16, 600);
        Add(Cue.Trick, -15, 60, 3);
        Add(Cue.Catch, -18);
        Add(Cue.Grab, -13);
        Add(Cue.Release, -18);
        Add(Cue.Grind, -11);
        Add(Cue.Leave, -17);
        Add(Cue.Creak, -10);
        Add(Cue.Snap, -9);
        Add(Cue.Crash, -9);
        Add(Cue.Reform, -13);
        Add(Cue.Boost, -13);
        Add(Cue.Spring, -12);
        Add(Cue.Crate, -17, 150);
        Add(Cue.Quartz, -18, 150);
        Add(Cue.Loot, -19, 135, 3);
        Add(Cue.Mineral, -18, 105, 3);
        Add(Cue.Salvage, -18, 460);
        Add(Cue.Spill, -15);
        Add(Cue.Beacon, -14);
        Add(Cue.Count, -14);
        Add(Cue.Go, -11);
        Add(Cue.Denied, -13, 650);
        Add(Cue.Extract, -12);
        Add(Cue.Hit, -13, 88, 3);
        Add(Cue.HitPlate, -14, takes:3);
        Add(Cue.HitBloom, -14, takes:3);
        Add(Cue.HitCrystal, -16, takes:3);
        Add(Cue.Crack, -12, 330);
        Add(Cue.Critical, -16, 235);
        Add(Cue.Debris, -18, 460, 2);
        Add(Cue.Break, -11, 145, 3);
        Add(Cue.BreakLight, -14, takes:2);
        Add(Cue.BreakHeavy, -11, takes:2);
        Add(Cue.BreakCrystal, -13, takes:2);
        Add(Cue.Block, -9, 145);
        Add(Cue.ShieldBreak, -12, 185);
        Add(Cue.Suspension, -14, 155);
        Add(Cue.Hammer, -16, 130);
        Add(Cue.Damage, -7);
        Add(Cue.LowHull, -10);
        Add(Cue.Shield, -16, 320);
        Add(Cue.Ice, -14, 140);
        Add(Cue.Fire, -12, 170);
        Add(Cue.Shock, -13, 150);
        Add(Cue.Light, -14, 170);
        Add(Cue.Acid, -14, 170);
        Add(Cue.Void, -12, 170);
        Add(Cue.Ignite, -17, 390);
        Add(Cue.Mortar, -15, 190);
        Add(Cue.MortarAir, -20, 190);
        Add(Cue.MortarBurst, -14, 190);
        Add(Cue.Spores, -15, 210);
        Add(Cue.BloomPop, -19, 210);
        Add(Cue.AcidSplash, -19, 170);
        Add(Cue.Wake, -18, 390);
        Add(Cue.WakeDrop, -22, 310);
        Add(Cue.IceTrail, -20, 140);
        Add(Cue.Nova, -14, 225);
        Add(Cue.Shatter, -15, 225);
        Add(Cue.ChainArc, -20, 150);
        Add(Cue.Cannon, -15, 140);
        Add(Cue.BoltTrail, -19, 140);
        Add(Cue.Discharge, -15, 180);
        Add(Cue.RayTrail, -21, 290);
        Add(Cue.Mark, -17, 240);
        Add(Cue.Blades, -16, 245);
        Add(Cue.BladeSweep, -19, 245);
        Add(Cue.Sever, -14, 175);
        Add(Cue.VoidSlice, -18, 175);
        Add(Cue.Well, -16, 490);
        Add(Cue.Hydraulic, -17, 460);
        Add(Cue.Seal, -20, 460);
        Add(Cue.Ready, -14);
        Add(Cue.Ultimate, -11);
        Add(Cue.Down, -14);
        Add(Cue.Alarm, -11);
        Add(Cue.Spot, -19, 1650, 2);
        Add(Cue.Snarl, -18, 760, 2);
        Add(Cue.Sputter, -20, 1700, 2);
        Add(Cue.KeeperDrive, -15);
        Add(Cue.FangDrive, -17);
        Add(Cue.SporeDrive, -15);
        Add(Cue.SunDrive, -16);
        Add(Cue.HollowDrive, -16);
        Add(Cue.CrownDrive, -16);
        Add(Cue.Shot, -16, 92);
        Add(Cue.Tick, -7, 0);
        Add(Cue.Press, -8);
        Add(Cue.Pounce, -12, 260);
        Add(Cue.Dive, -12, 260);
        Add(Cue.Tread, -11, 320);
        Add(Cue.Fuse, -11, 60);
        Add(Cue.Blast, -11, 145);
        Add(Cue.PulseHit, -12, 145);
        PrepareLayers();
    }

    public override void _ExitTree()
    {
        _settings.MixChanged -= ApplyPreset;
        // Every threaded request needs a matching get, even on the last song.
        if (_loading != null) ResourceLoader.LoadThreadedGet(_loading);
    }

    private void ApplyPreset()
    {
        _right.Pan = Headphones ? .56f : .42f;
        _left.Pan = -_right.Pan;
        AudioServer.SetBusEffectEnabled(0, _nightEffect, _settings.Preset == ListeningPreset.Night);
        SetMusicRoom(CanProcess());
        RoutePatrol();
    }

    private static int AddBus(string name)
    {
        int index = AudioServer.GetBusIndex(name);
        if (index >= 0) return index;
        AudioServer.AddBus();
        index = AudioServer.BusCount - 1;
        AudioServer.SetBusName(index, name);
        return index;
    }

    public void Play(Cue cue, float gain = 0, float pitch = 1, float dx = 0) => TryPlay(cue, gain, pitch, dx);

    private bool TryPlay(Cue cue, float gain = 0, float pitch = 1, float dx = 0)
    {
        if (!_playback) return false;
        var effect = _effects[cue];
        // Share cooldowns across materials so a mixed pack breaking in one
        // hit stays as loud as a single target.
        var family = cue switch
        {
            Cue.BreakLight or Cue.BreakHeavy or Cue.BreakCrystal => Cue.Break,
            Cue.HitPlate or Cue.HitBloom or Cue.HitCrystal => Cue.Hit,
            Cue.LandRock or Cue.LandSand or Cue.LandLeaf or Cue.LandSnow or Cue.LandReef => Cue.Land,
            Cue.JointSoft => Cue.Joint,
            _ => cue
        };
        var group = _effects[family];
        ulong now = Time.GetTicksMsec();
        if (now < group.Next) return false;
        // Preserve the first hit of a volley or pickup run. Ease the following
        // attacks back up over 350 ms of quiet, without dropping their timing.
        if (group.Next != 0 && (family is Cue.Shot or Cue.Hit or Cue.Break or Cue.Loot or Cue.Mineral or Cue.Focus
            || IsWeapon(cue)))
            gain -= 4 * (1 - Mathf.SmoothStep(0, 350, now - group.Next));
        group.Next = now + group.Delay;
        var voice = effect.Takes[effect.Index];
        effect.Index = (effect.Index + 1) % effect.Takes.Length;
        if (!effect.UI)
        {
            voice.Bus = family switch
            {
                Cue.Joint or Cue.Combo or Cue.Suspension => GameSettings.BoardBus,
                Cue.Hydraulic or Cue.Seal => "Ambience",
                _ => Side(dx)
            };
            gain -= 8 * Mathf.SmoothStep(90, 450, Mathf.Abs(dx));
            if (family is Cue.Loot or Cue.Hit or Cue.Mineral or Cue.Break or Cue.Salvage or Cue.Crate or Cue.Quartz
                or Cue.Joint or Cue.Whiz or Cue.Spot or Cue.Snarl or Cue.Sputter or Cue.Combo or Cue.Debris
                or Cue.Crack or Cue.Critical or Cue.Hammer or Cue.Suspension || IsWeapon(cue))
                gain -= _duck;
            if (CombatFocus && (family is Cue.Hit or Cue.Break or Cue.Debris or Cue.Hammer || IsWeapon(cue))) gain -= 2;
            if (cue is Cue.Ultimate or Cue.Blast or Cue.MortarBurst or Cue.Critical or Cue.Crack)
                _duck = Mathf.Max(_duck, cue == Cue.Ultimate ? 3.4f : 2.2f);
            // Keep warnings, musical intervals and UI confirmations pitch-stable.
            if (cue is Cue.Grind or Cue.Leave or Cue.Jump or Cue.Catch or Cue.Grab or Cue.Shot or Cue.Block)
                pitch *= .96f + .08f * _variation.NextSingle();
        }
        voice.PitchScale = pitch;
        voice.VolumeDb = effect.Db + gain;
        voice.Play();
        Reflect(family, voice);
        return true;
    }

    private static bool IsWeapon(Cue cue) => cue is >= Cue.Ice and <= Cue.Void or >= Cue.Ignite and <= Cue.Well;

    private static string Side(float dx) => dx < -64 ? "Left" : dx > 64 ? "Right" : "SFX";

    internal void Impact(PlayerController.HullStrike hit)
    {
        if (hit.ShieldBroken)
        {
            Play(Cue.ShieldBreak,hit.Through>0 ? -2 : 0);
            _duck = Mathf.Max(_duck,2.6f);
        }
        if (hit.Through < 1) Play(Cue.Block,hit.ShieldBroken ? -6 : hit.Through>0 ? -3 : 0);
        if (hit.Through <= 0) return;
        _duck = 4;
        Play(Cue.Damage, -6 * (1 - hit.Through));
    }

    internal void AreaAttack(EnemyBase source, float dx)
    {
        if (Mathf.Abs(dx) > 495 || source is CombatDroneEnemy) return;
        if (source is BombBot)
        {
            if (TryPlay(Cue.Blast, dx:dx)) Play(Cue.Debris, dx:dx);
        }
        else if (source is BiomeMob { Species.Attack:MobAttack.Stomp }) Play(Cue.Press, -6, 1.32f, dx);
        else Play(Cue.PulseHit, dx:dx);
    }
}
