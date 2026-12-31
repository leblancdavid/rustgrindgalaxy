using Godot;
using System;

public partial class GameAudio
{
    // The opening's trace uses the same intervals as the physical knocks.
    internal static ReadOnlySpan<float> KnockIntervals => [.1f, .24f, .75f, .24f];

    // Keep these players in the presenting scene. Advancing replaces the sound;
    // skipping or closing the scene also removes any tails and pending callbacks.
    private static AudioStreamPlayer Local(Node owner, string name, string bus)
    {
        var voice = owner.GetNodeOrNull<AudioStreamPlayer>(name);
        if (voice == null)
        {
            voice = new AudioStreamPlayer { Name = name, Bus = bus };
            owner.AddChild(voice);
        }
        return voice;
    }

    private void Line(Node owner, string clip, bool radio = false)
    {
        var voice = Local(owner, "Dialogue", "UI");
        voice.Stream = GD.Load<AudioStreamWav>($"{Folder}{clip}.wav");
        bool overMusic = RadioMix && owner is World;
        if (overMusic)
        {
            _speech = voice;
            // Protect the first syllable before the next mixer update.
            _speechDip = Mathf.Max(_speechDip, 2);
            ApplyRadioLevel();
        }
        voice.VolumeDb = overMusic ? -8 : -11;
        voice.Play();
        if (radio)
        {
            var noise = Local(owner, "Receiver", "UI");
            noise.Stream = GD.Load<AudioStreamWav>($"{Folder}Radio.wav");
            noise.VolumeDb = -26;
            noise.Play();
        }
    }

    internal void Preview(Node owner, int speaker)
    {
        if (_playback) Line(owner, speaker switch { 0 => "Ren", 1 => "Iva", _ => "Crew" });
    }

    internal void Opening(Node owner, int shot)
    {
        if (!_playback) return;
        if (shot == 0) StopScore();
        var scene = Local(owner, "Foley", "SFX");
        scene.Stop();
        owner.GetNodeOrNull<AudioStreamPlayer>("Dialogue")?.Stop();
        if (shot == 3)
        {
            Signal(owner, false);
            return;
        }
        string name = shot switch { 0 => "OreRail", 1 => "Raid", _ => "Wreck" };
        scene.Stream = GD.Load<AudioStreamOggVorbis>($"{Folder}{name}.ogg");
        scene.VolumeDb = shot switch { 0 => -11, 1 => -9, _ => -12 };
        scene.Play();
        if (_settings.Chirps)
            Line(owner, shot switch { 0 => "Ren", 1 => "RenShort", _ => "RenQuiet" });
    }

    internal void Transmission(Node owner, string message, int sector, int objective, bool approach = false)
    {
        if (!_playback) return;
        void Speak()
        {
            if (!_settings.Chirps || (approach && _lastThreat != 0)) return;
            var speaker = message.Split(" / ", 2)[0];
            string clip = speaker switch
            {
                "Ren" when sector == 4 && objective == 0 && owner is not ShipDeck => "Decoy",
                "Ren" when approach => "RenShort",
                "Ren" => objective switch { 7 or 14 => "RenQuiet", 1 or 20 => "RenShort", _ => "Ren" },
                "Iva" when approach => "IvaQuick",
                "Iva" when sector == 3 && objective == 1 => "IvaDry",
                "Iva" => "Iva",
                "Yard receipt" => "Receipt",
                "Fleet channel" => "Fleet",
                _ => "Crew"
            };
            bool remote = speaker == "Iva" && sector < 3 && owner is not ShipDeck ||
                clip == "Crew" && speaker is not ("Ma" or "Pa");
            Line(owner, clip, remote);
        }
        if (!approach) { Speak(); return; }
        Signal(owner, false, Speak);
    }

    internal void Signal(Node owner, bool open, Action? after = null)
    {
        if (!_playback) return;
        var pattern = owner.CreateTween();
        var knocks = Local(owner, "RailSignal", "UI");
        knocks.Stream = _effects[Cue.Knock].Takes[0].Stream;
        knocks.MaxPolyphony = 4;
        knocks.VolumeDb = _effects[Cue.Knock].Db;
        ReadOnlySpan<float> intervals = open ? [.1f, .24f, .24f] : KnockIntervals;
        foreach (float delay in intervals)
        {
            pattern.TweenInterval(delay);
            pattern.TweenCallback(Callable.From(() => knocks.Play()));
        }
        if (open)
        {
            var docks = Local(owner, "DockLatches", "UI");
            docks.Stream = _effects[Cue.Docks].Takes[0].Stream;
            docks.VolumeDb = _effects[Cue.Docks].Db;
            pattern.TweenInterval(.46);
            pattern.TweenCallback(Callable.From(() => docks.Play()));
        }
        if (after != null)
        {
            pattern.TweenInterval(.43);
            pattern.TweenCallback(Callable.From(after));
        }
    }
}
