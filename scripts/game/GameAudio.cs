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
        Ready, Ultimate, Down, Alarm, Shot, Tick, Press, Pounce, Dive, Tread, Fuse, Blast, PulseHit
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

    public override void _Ready()
    {
        // Headless checks can inspect the clips without starting the dummy mixer.
        _playback = DisplayServer.GetName() != "headless";
        _settings = GetParent<GameState>().Settings;
        foreach (string bus in GameSettings.Buses)
            AddBus(bus);
        // The orthographic camera follows a 2D simulation. Keep the board in the
        // center and pan distant attacks gently, with both sides under the SFX fader.
        foreach (var (name, pan) in new[] { ("Left", -.42f), ("Right", .42f) })
        {
            int bus = AddBus(name);
            AudioServer.SetBusSend(bus, "SFX");
            AudioServer.AddBusEffect(bus, new AudioEffectPanner { Pan = pan });
        }
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1.2f, PreGainDb = 2 });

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

        Add(Cue.Click, -13, ui:true);
        Add(Cue.Focus, -21, 85, ui:true);
        Add(Cue.Probe, -10, ui:true);
        Add(Cue.Launch, -8, ui:true);
        Add(Cue.Equip, -12, ui:true);
        Add(Cue.Vent, -12, ui:true);
        Add(Cue.Knock, -7, 0, ui:true);
        Add(Cue.Docks, -10, ui:true);
        Add(Cue.Jump, -9);
        Add(Cue.Charged, -14);
        Add(Cue.Land, -7, 95, 3);
        Add(Cue.Perfect, -12);
        Add(Cue.Trick, -12, 60, 3);
        Add(Cue.Catch, -15);
        Add(Cue.Grab, -11);
        Add(Cue.Release, -15);
        Add(Cue.Grind, -8);
        Add(Cue.Leave, -13);
        Add(Cue.Creak, -10);
        Add(Cue.Snap, -7);
        Add(Cue.Crash, -6);
        Add(Cue.Reform, -11);
        Add(Cue.Boost, -10);
        Add(Cue.Spring, -9);
        Add(Cue.Crate, -13, 150);
        Add(Cue.Quartz, -14, 150);
        Add(Cue.Loot, -15, 135, 3);
        Add(Cue.Mineral, -14, 105, 3);
        Add(Cue.Salvage, -15, 460);
        Add(Cue.Spill, -11);
        Add(Cue.Beacon, -12);
        Add(Cue.Count, -13);
        Add(Cue.Go, -9);
        Add(Cue.Denied, -10, 650);
        Add(Cue.Extract, -6);
        Add(Cue.Hit, -11, 88, 3);
        Add(Cue.Break, -8, 145, 3);
        Add(Cue.Block, -9, 145);
        Add(Cue.Damage, -5);
        Add(Cue.LowHull, -8);
        Add(Cue.Shield, -13, 320);
        Add(Cue.Ice, -10, 140);
        Add(Cue.Fire, -10, 170);
        Add(Cue.Shock, -10, 150);
        Add(Cue.Light, -11, 170);
        Add(Cue.Acid, -11, 170);
        Add(Cue.Void, -10, 170);
        Add(Cue.Ready, -12);
        Add(Cue.Ultimate, -7);
        Add(Cue.Down, -12);
        Add(Cue.Alarm, -9);
        Add(Cue.Shot, -13, 92);
        Add(Cue.Tick, -7, 0);
        Add(Cue.Press, -6);
        Add(Cue.Pounce, -12, 260);
        Add(Cue.Dive, -12, 260);
        Add(Cue.Tread, -11, 320);
        Add(Cue.Fuse, -11, 60);
        Add(Cue.Blast, -8, 145);
        Add(Cue.PulseHit, -10, 145);
        PrepareLayers();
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

    public void Play(Cue cue, float gain = 0, float pitch = 1, float dx = 0)
    {
        if (!_playback) return;
        var effect = _effects[cue];
        ulong now = Time.GetTicksMsec();
        if (now < effect.Next) return;
        effect.Next = now + effect.Delay;
        var voice = effect.Takes[effect.Index];
        effect.Index = (effect.Index + 1) % effect.Takes.Length;
        if (!effect.UI)
        {
            voice.Bus = Side(dx);
            gain -= 8 * Mathf.SmoothStep(90, 450, Mathf.Abs(dx));
            if (cue is Cue.Loot or Cue.Hit or Cue.Mineral or Cue.Break or Cue.Salvage or Cue.Crate or Cue.Quartz)
                gain -= _duck;
            // Keep warnings, musical intervals and UI confirmations pitch-stable.
            if (cue is Cue.Grind or Cue.Leave or Cue.Jump or Cue.Catch or Cue.Grab or Cue.Shot or Cue.Block)
                pitch *= .96f + .08f * _variation.NextSingle();
        }
        voice.PitchScale = pitch;
        voice.VolumeDb = effect.Db + gain;
        voice.Play();
    }

    private static string Side(float dx) => dx < -64 ? "Left" : dx > 64 ? "Right" : "SFX";

    internal void Cast(PlayerController.AttackCue cue)
    {
        if (!_playback || cue.Miss || cue.Relayed || cue.Id is "strike" or "cut") return;
        if (cue.Id == "burst") { Play(Cue.Fire); return; }
        var active = SubmoduleCatalog.Active(cue.Id);
        if (cue.Activation)
        {
            if (active.Role == SubmoduleRole.Defense) Play(Cue.Shield);
            else if (active.Role == SubmoduleRole.Movement) Play(Cue.Boost, -5, 1.18f);
            else if (active.Role == SubmoduleRole.Utility) Play(Cue.Charged, -5, .8f);
            return;
        }
        if (cue.Follow && cue.Id is ("prism_beam" or "flamethrower"))
        {
            if (cue.Id == "prism_beam") _beam = cue.Lifetime;
            else _torch = cue.Lifetime;
            return;
        }
        var sound = active.Mineral switch
        {
            MineralType.Azure => Cue.Ice, MineralType.Solar => Cue.Shock,
            MineralType.Verdant => Cue.Acid, MineralType.Umbra => Cue.Void,
            MineralType.Lumen => Cue.Light, _ => Cue.Fire
        };
        Play(sound, cue.Held ? -3 : 0, cue.Radius > 0 ? .84f : 1);
    }

    internal void Impact(PlayerController.HullStrike hit)
    {
        if (hit.Through < 1) Play(Cue.Block, hit.Through > 0 ? -3 : 0);
        if (hit.Through <= 0) return;
        _duck = 4;
        Play(Cue.Damage, -6 * (1 - hit.Through));
    }

    internal void AreaAttack(EnemyBase source, float dx)
    {
        if (Mathf.Abs(dx) > 495 || source is CombatDroneEnemy) return;
        if (source is BombBot) Play(Cue.Blast, dx:dx);
        else if (source is BiomeMob { Species.Attack:MobAttack.Stomp }) Play(Cue.Press, -6, 1.32f, dx);
        else Play(Cue.PulseHit, dx:dx);
    }
}
