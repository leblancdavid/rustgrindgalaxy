using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class GameAudio
{
    private const string RadioFolder = "res://assets/music/GrindRadio/";
    private const string PatrolBus = "RadioPatrol";
    private const float RadioTrim = -4.5f;
    private readonly Random _shuffle = GameState.Smoke ? new(731) : new();
    private readonly Queue<string> _queue = new();
    private string[] _records;
    private string _record, _loading;
    private AudioStreamPlayer _radio, _speech;
    private float _bookmark, _musicDip, _speechDip;
    private int _missionSector = -1;
    private bool _onAir;

    // The title and ship don't need to scan the library unless Settings opens.
    internal bool HasRadio => _playback && (_records ??= FindRecords()).Length > 0;
    internal bool RadioEnabled => HasRadio && _settings.GrindRadio;
    internal string RadioTitle => System.IO.Path.GetFileNameWithoutExtension(_record);
    private bool RadioMix => _onAir && _settings.Mix[0] > 0;
    private void RoutePatrol() => _airMob?.Route(RadioMix ? PatrolBus : "SFX");
    private void ApplyRadioLevel() => _radio.VolumeDb = RadioTrim - _musicDip - _speechDip;

    private static string[] FindRecords()
    {
        if (!DirAccess.DirExistsAbsolute(RadioFolder)) return [];
        return ResourceLoader.ListDirectory(RadioFolder)
            .Where(file => file.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
            .Select(file => RadioFolder + file).Where(path => ResourceLoader.Exists(path))
            .Order(StringComparer.Ordinal).ToArray();
    }

    private void PrepareRadio()
    {
        if (_record != null || !HasRadio) return;
        Refill();
        NextRecord();

        // Widen only the moving direct source. Reflections keep their original
        // position, and both paths still go through the player's SFX fader.
        int bus = AddBus(PatrolBus);
        AudioServer.SetBusSend(bus, "SFX");
        AudioServer.SetBusVolumeDb(bus, 6);
        AudioServer.AddBusEffect(bus, new AudioEffectStereoEnhance
            { PanPullout = 1.5f, TimePulloutMs = 0, Surround = 0 });
    }

    private void Refill()
    {
        _shuffle.Shuffle(_records);
        if (_records.Length > 1 && _records[0] == _record)
            (_records[0], _records[1]) = (_records[1], _records[0]);
        foreach (string path in _records) _queue.Enqueue(path);
    }

    // Also called from pause. Only change the selection here; the pausable
    // audio node starts the new song when the game clock runs again.
    internal void NextRecord()
    {
        _record = _queue.Dequeue();
        if (_queue.Count == 0) Refill();
        _bookmark = 0;
        if (_radio != null) _radio.Stream = null;
    }

    private bool PlayRecord()
    {
        if (_radio == null)
        {
            _radio = Stem("GrindRadio", "Music");
            _radio.Finished += NextRecord;
        }
        // Keep one song ahead. A series of skips can bypass the prefetch.
        if (_radio.Stream == null)
        {
            var ready = _loading == null ? null : ResourceLoader.LoadThreadedGet(_loading);
            _radio.Stream = _loading == _record ? ready as AudioStreamOggVorbis : GD.Load<AudioStreamOggVorbis>(_record);
            _loading = null;
            if (_radio.Stream == null)
            {
                _records = [];
                _onAir = false;
                return false;
            }
            string next = _queue.Peek();
            if (ResourceLoader.LoadThreadedRequest(next) == Error.Ok) _loading = next;
        }
        _onAir = true;
        ApplyRadioLevel();
        _radio.Play(_bookmark);
        return true;
    }

    private void StopRadio()
    {
        if (!_onAir) return;
        if (_radio.Stream != null)
        {
            _bookmark = _radio.GetPlaybackPosition();
            _radio.Stop();
        }
        _speech = null;
        _musicDip = _speechDip = 0;
        _onAir = false;
    }

    public override void _Process(double delta)
    {
        if (_missionSector < 0) return;
        // Settings can change while paused. Swap only the music, leaving the
        // current ride's listener, board, warnings and ambience intact.
        if (RadioEnabled && (!_onAir || _radio.Stream == null))
        {
            StopSynth();
            if (!PlayRecord()) StartSynth(_missionSector, false);
            RoutePatrol();
        }
        else if (!RadioEnabled && _onAir)
        {
            StopRadio();
            StartSynth(_missionSector, false);
            RoutePatrol();
        }
        if (!_onAir) return;
        float dt = (float)(delta / Math.Max(.001, Engine.TimeScale));
        bool talking = IsInstanceValid(_speech) && _speech.Playing && !_speech.StreamPaused;
        _speechDip = Mathf.Lerp(_speechDip, talking ? 5 : 0, 1 - Mathf.Exp(-dt/(talking ? .022f : .16f)));
        // Keep the song 2 dB further back through all three press ticks.
        float target = _press ? _duck + 2 : _duck;
        // Leave a little stereo separation for flybys without stacking dips.
        if (_airMob?.Active == true && _settings.Mix[1] > 0) target = Mathf.Max(target, 1);
        _musicDip = Mathf.Lerp(_musicDip, target, 1 - Mathf.Exp(-(_press ? 3 : 6)*dt));
        ApplyRadioLevel();
    }
}
