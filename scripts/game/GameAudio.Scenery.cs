using Godot;
using System;
using System.Collections.Generic;

public partial class GameAudio
{
    private List<(Vector3 Point, Biome Zone)> _sites;
    private AudioStreamPlayer3D _local, _pass;
    private AudioStreamWav[][] _localTakes;
    private AudioStreamWav[] _passTakes;
    private Random _scenery;
    private float _localDelay, _passDelay, _lastX;

    private void PrepareScenery(MissionView3D view, List<(Vector3 Point, Biome Zone)> sites, int seed)
    {
        // Keep variation independent of route generation, AI and reward rolls.
        _sites = sites;
        _scenery = new(seed ^ 0x534658);
        _localDelay = 2 + 2*_scenery.NextSingle();
        _passDelay = .25f;
        AudioStreamPlayer3D Source(string name)
        {
            var voice = new AudioStreamPlayer3D
            {
                Name = name, Bus = "Ambience", AreaMask = 0, PanningStrength = 1.65f, VolumeDb = -24,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled,
                AttenuationFilterDb = -12
            };
            view.AddChild(voice);
            return voice;
        }
        _local = Source("Landmark");
        _pass = Source("Slipstream");
        AudioStreamWav[] Pair(string name) => [GD.Load<AudioStreamWav>($"{Folder}{name}.wav"),
            GD.Load<AudioStreamWav>($"{Folder}{name}2.wav")];
        _passTakes ??= Pair("Pass");
        _localTakes ??= Array.ConvertAll(Array.FindAll(Enum.GetValues<Biome>(), z => Soundscape(z)==z),
            zone => Pair("Local"+zone));
    }

    private void StopScenery()
    {
        if (IsInstanceValid(_local))
        {
            _local.Stop();
            _pass.Stop();
        }
        _local = _pass = null;
        _sites = null;
    }

    private void UpdateScenery(PlayerController rider, WeatherState weather, float dt)
    {
        if (_local == null) return;
        var ear = _listener.Position with { Z = 0 };
        float dx = ear.X - _lastX;
        _lastX = ear.X;
        if (rider.IsDead)
        {
            _local.Stop();
            _pass.Stop();
            _passDelay = .3f;
            return;
        }
        _passDelay -= dt;
        _localDelay -= dt;
        float vx = rider.Velocity.X;
        bool quiet = _lastThreat == 0 && _duck < 1 && !rider.IsRecovering;
        bool nearby = quiet && _localDelay <= 0;
        bool rushing = quiet && _passDelay <= 0 && Mathf.Abs(vx) >= 245 &&
            vx*dx > 0 && Mathf.Abs(dx) < 48;
        if (nearby || rushing)
        {
            float best = float.PositiveInfinity;
            int index = -1;
            for (int i = 0; i < _sites.Count; i++)
            {
                var offset = _sites[i].Point - ear;
                if (Mathf.Abs(offset.X) > 340) continue;
                // Start just ahead of the prop so the puff peaks at the crossing.
                // Leave the emitter on the prop as the rider continues past.
                if (rushing && offset.X/vx is >= 0 and <= .12f && Mathf.Abs(offset.Y) < 70)
                {
                    _pass.Position = _sites[i].Point;
                    _pass.Stream = _passTakes[_scenery.Next(2)];
                    _pass.PitchScale = Mathf.Clamp(.76f + Mathf.Abs(vx-weather.Wind*.6f)/1300, .9f, 1.28f);
                    _pass.Play();
                    _passDelay = .78f;
                    rushing = false;
                }
                if (!nearby || offset.LengthSquared() > 340*340) continue;
                // Prefer upcoming sites. When idling, let a different site answer.
                float score = offset.LengthSquared() * (.55f + _scenery.NextSingle());
                if (offset.X*vx < 0) score *= 3;
                if (_local.Position == _sites[i].Point) score += 340*340;
                if (score < best) { best = score; index = i; }
            }
            if (nearby)
            {
                _localDelay = .35f;
                if (index >= 0)
                {
                    var (point, zone) = _sites[index];
                    _local.Position = point;
                    var pair = _localTakes[(int)Soundscape(zone)];
                    int take = _local.Stream == pair[0] ? 1 : _local.Stream == pair[1] ? 0 : _scenery.Next(2);
                    _local.Stream = pair[take];
                    _local.PitchScale = .91f + .18f*_scenery.NextSingle();
                    _local.Play();
                    _localDelay = 5 + 5*_scenery.NextSingle();
                }
            }
        }
        // Distance includes height and scenery depth. Keep these on Ambience
        // so its mute also removes the distant tails printed into the clips.
        void Track(AudioStreamPlayer3D voice, float level, float range)
        {
            if (!voice.Playing) return;
            float depth = Mathf.Clamp(voice.Position.DistanceTo(ear)/range, 0, 1);
            float upwind = Mathf.Clamp((voice.Position.X-ear.X)*weather.Wind/36000, -1, 1);
            float loss = Mathf.Clamp((weather.Rain*.5f + weather.Snow + weather.Sand*.8f)*depth + .5f*upwind, 0, 1);
            voice.PanningStrength = Headphones ? 1.95f : 1.65f;
            voice.VolumeDb = level - 14*depth*depth - 38*Mathf.SmoothStep(.76f, 1, depth)
                - _duck - (_lastThreat != 0 ? 5 : 0) - 4*loss - upwind;
            voice.AttenuationFilterCutoffHz = Mathf.Lerp(9200, 1200, depth)*(1-.54f*loss);
        }
        Track(_local, -16, 525);
        Track(_pass, -18, 270);
    }
}
