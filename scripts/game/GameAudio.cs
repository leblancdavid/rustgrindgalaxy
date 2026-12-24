using Godot;
using System;
using System.Collections.Generic;

// Short mono cues, synthesized once at startup. One voice per sound bounds rapid hits.
public partial class GameAudio : Node
{
    public enum Cue { Click, Probe, Launch, Jump, Land, Grind, Trick, Cast, Hit, Damage, Crash, Reform, Loot, Ultimate, Extract, Break, Alarm, Perfect, Knock }
    private readonly Dictionary<Cue, AudioStreamPlayer> _voices = new();
    private readonly Dictionary<Cue, ulong> _next = new();
    private bool _playback;

    public override void _Ready()
    {
        // Fixed-FPS headless runs can shut down before the dummy mixer releases active voices.
        _playback = DisplayServer.GetName() != "headless";
        foreach (string bus in new[] { "SFX", "UI", "Music", "Ambience" })
        {
            if (AudioServer.GetBusIndex(bus) >= 0) continue;
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
        }
        void Voice(Cue cue, float from, float to, float duration, float noise = 0, float db = -14, bool ui = false)
        {
            var voice = new AudioStreamPlayer
            {
                Name = cue.ToString(), Bus = ui ? "UI" : "SFX", VolumeDb = db,
                Stream = Sweep(from, to, duration, noise),
                ProcessMode = ui ? ProcessModeEnum.Always : ProcessModeEnum.Pausable
            };
            AddChild(voice);
            _voices.Add(cue, voice);
        }
        Voice(Cue.Click, 720, 960, .065f, db: -21, ui: true);
        Voice(Cue.Knock, 485, 302, .14f, .38f, -15, true);
        Voice(Cue.Probe, 390, 1170, .32f, db: -18, ui: true);
        Voice(Cue.Launch, 105, 420, .48f, .15f, ui: true);
        Voice(Cue.Jump, 145, 590, .22f, .14f);
        Voice(Cue.Land, 140, 48, .12f, .28f);
        Voice(Cue.Grind, 1250, 450, .24f, .55f, -19);
        Voice(Cue.Trick, 430, 770, .11f, .28f, -20);
        Voice(Cue.Cast, 1046, 262, .18f, .08f, -18);
        Voice(Cue.Hit, 240, 70, .095f, .42f);
        Voice(Cue.Break, 320, 38, .32f, .73f, -13);
        Voice(Cue.Alarm, 185, 370, .55f, .04f, -16);
        Voice(Cue.Perfect, 660, 1320, .22f, db: -19);
        Voice(Cue.Damage, 170, 44, .28f, .36f, -11);
        Voice(Cue.Crash, 260, 35, .37f, .68f, -11);
        Voice(Cue.Reform, 260, 780, .26f, db: -17);
        Voice(Cue.Loot, 990, 1485, .13f, db: -21);
        Voice(Cue.Ultimate, 110, 880, .63f, .08f);
        Voice(Cue.Extract, 523, 1046, .65f, db: -15);
    }

    internal static ReadOnlySpan<float> KnockIntervals => [.1f,.24f,.75f,.24f];

    internal void Signal(Node owner, bool open)
    {
        if (!_playback) return;
        var pattern = owner.CreateTween();
        ReadOnlySpan<float> intervals = open ? [.1f,.24f,.24f] : KnockIntervals;
        foreach (float delay in intervals)
        {
            pattern.TweenInterval(delay);
            pattern.TweenCallback(Callable.From(() => Play(Cue.Knock)));
        }
    }

    public void Play(Cue cue)
    {
        if (!_playback) return;
        ulong now = Time.GetTicksMsec();
        if (now < _next.GetValueOrDefault(cue)) return;
        _next[cue] = now + 75;
        _voices[cue].Play();
    }

    private static AudioStreamWav Sweep(float from, float to, float seconds, float noise)
    {
        const int rate = 22050;
        int count = (int)(rate * seconds);
        var bytes = new byte[count * 2];
        var random = new Random(731);
        double phase = 0, hiss = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            phase += Math.Tau * (from + (to - from) * t) / rate;
            hiss = .5 * hiss + random.NextDouble() - .5;
            double wave = .78 * Math.Sin(phase) + .22 * Math.Sin(2 * phase);
            double envelope = Math.Min(1, i / 80d) * (1 - t) * (1 - t);
            short sample = (short)(30000 * envelope * (wave * (1 - noise) + hiss * noise));
            bytes[i * 2] = (byte)sample;
            bytes[i * 2 + 1] = (byte)(sample >> 8);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = bytes };
    }
}
