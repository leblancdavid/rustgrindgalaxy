using Godot;

public partial class ShipDeck
{
    private readonly System.Random _maintenance = GameState.Smoke ? new(731) : new();
    private AudioListener3D _ear;
    private AudioStreamPlayer3D[] _bays;
    private AudioStreamPlayer3D _service;
    private AudioStreamWav[] _tools;
    private float _nextJob;
    private int _lastJob = -1;
    private bool _stationOpen;

    private void PrepareDeckAudio()
    {
        if (DisplayServer.GetName() == "headless") return;
        _ear = new AudioListener3D { Name = "DeckListener" };
        _scene.AddChild(_ear);
        _ear.MakeCurrent();
        AudioStreamPlayer3D Source(Node3D parent, string name)
        {
            var player = new AudioStreamPlayer3D
            {
                Name = name, Bus = "Ambience", AreaMask = 0, VolumeDb = -72,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled,
                AttenuationFilterDb = -15
            };
            parent.AddChild(player);
            return player;
        }
        _bays = new AudioStreamPlayer3D[Names.Length];
        for (int i=0; i<Names.Length; i++)
        {
            var source = _bays[i] = Source(_machines[i].GetParent<Node3D>(), "Machinery");
            source.Position = new(-ConsoleOffset,0,-33);
            var loop = GD.Load<AudioStreamOggVorbis>($"res://assets/audio/Bay{Names[i]}.ogg");
            loop.Loop = true;
            source.Stream = loop;
        }
        _service = Source(_scene, "Maintenance");
        _tools = System.Array.ConvertAll(new[] { "Ratchet", "Welder", "DockBot", "HullCreak" },
            name => GD.Load<AudioStreamWav>($"res://assets/audio/{name}.wav"));
        _nextJob = 3.5f + 2*_maintenance.NextSingle();
    }

    private void StopDeckAudio()
    {
        if (_ear == null) return;
        foreach (var bay in _bays) bay.Stop();
        _service.Stop();
    }

    private void UpdateDeckAudio(float dt)
    {
        if (_ear == null) return;
        var p = _player.RiderCenter;
        _ear.Position = new(p.X,-p.Y,62);
        _state.Sounds.DeckAcoustics(Mathf.Clamp((p.X-X(0))/(X(1)-X(0)),0,_bays.Length-1),dt);
        float pan = _state.Settings.Preset == ListeningPreset.Headphones ? 1.9f : 1.48f;
        float k = 1-Mathf.Exp(-9*dt);
        for (int i=0; i<_bays.Length; i++)
        {
            var voice = _bays[i];
            float distance = p.DistanceTo(new(X(i),236));
            float weight = 1-Mathf.SmoothStep(43,BayWidth*.91f,distance);
            float target = weight*Mathf.DbToLinear(i == (int)Station.Bridge ? -25 : -21);
            if (i == (int)Station.Hangar && _away.Visible) target *= .53f;
            if (target > 0 && !voice.Playing)
            {
                voice.VolumeDb = -72;
                voice.Play(_time % (float)voice.Stream.GetLength());
            }
            if (!voice.Playing) continue;
            voice.VolumeLinear = Mathf.Lerp(voice.VolumeLinear,target,k);
            if (target == 0 && voice.VolumeLinear < .0006f) { voice.Stop(); continue; }
            voice.PanningStrength = pan;
            voice.AttenuationFilterCutoffHz = 880+2800*weight;
        }

        // Leave long quiet stretches between jobs. One source behind the
        // bulkhead keeps the deck clear for station confirmations and radio.
        _nextJob -= dt;
        if (_nextJob <= 0)
        {
            int job = _maintenance.Next(_tools.Length);
            if (job == _lastJob) job = (job+1)%_tools.Length;
            _lastJob = job;
            int bay = _maintenance.Next(Names.Length);
            if (Mathf.Abs(X(bay)-p.X) < 92) bay = (bay+1)%Names.Length;
            _service.Position = new(X(bay),job == 3 ? -72 : -211,-58);
            _service.Stream = _tools[job];
            _service.PitchScale = .88f + .21f*_maintenance.NextSingle();
            _service.Play();
            _nextJob = 7 + 9*_maintenance.NextSingle();
        }
        if (!_service.Playing) return;
        float depth = Mathf.Clamp(_service.Position.DistanceTo(_ear.Position)/540,0,1);
        _service.PanningStrength = pan;
        _service.VolumeDb = -17-13*depth;
        _service.AttenuationFilterCutoffHz = Mathf.Lerp(4500,860,depth);
    }
}
