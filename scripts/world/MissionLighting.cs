using Godot;
using System.Collections.Generic;

// One sun per destination. The sky, fill and strength of the sun change along the route.
internal sealed class MissionLighting
{
    private readonly record struct RegionLight(Color Sky, Color Fill, float Ambient, Color Key, float Sun, Color Rim);
    private readonly record struct Site(Vector3 Center, Color Tint, float Range, float Energy, float Pulse);
    private readonly RegionLight[] _regions = new RegionLight[MissionRoute.Regions.Length];
    private readonly List<Site> _sites = new();
    private readonly OmniLight3D[] _pool = new OmniLight3D[8];
    private const int ReflectedLights = 8 + CombatLighting.Capacity;
    private readonly Vector4[] _sources = new Vector4[ReflectedLights], _radiance = new Vector4[ReflectedLights];
    private int _used;
    private ShaderMaterial _wetDeck;
    private readonly DirectionalLight3D _rim = new()
    {
        Name = "HorizonLight", LightSpecular = .38f, ShadowEnabled = false
    };
    private readonly Dictionary<Color,StandardMaterial3D> _lenses = new();
    private readonly Godot.Environment _environment = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth,
        FogDepthBegin = MissionView3D.RideDistance+136, FogDepthEnd = 5750, FogDepthCurve = .76f,
        FogLightEnergy = .66f, FogSkyAffect = 0,
        SsaoEnabled = true, SsaoRadius = 7, SsaoIntensity = 1.55f,
        SsaoPower = 1.45f, SsaoDetail = .77f
    };
    private readonly DirectionalLight3D _sun = Sun("PlanetSun",MissionView3D.RideDistance+250);

    // Concentrate the shadow atlas on the play surface and its actors.
    internal static DirectionalLight3D Sun(string name,float reach) => new()
    {
        Name = name, ShadowEnabled = true, DirectionalShadowMaxDistance = reach,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
        ShadowBias = .014f, ShadowNormalBias = .86f, ShadowBlur = 1.12f
    };

    internal static void Glow(Godot.Environment sky)
    {
        // Spend most of the bloom within a few screen pixels of the actual
        // silhouette. Broad mip levels wash out the rider and the rail lip.
        sky.GlowEnabled = true;
        sky.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
        sky.GlowIntensity = .64f;
        sky.GlowStrength = 1;
        sky.GlowBloom = 0;
        sky.GlowHdrThreshold = 1.08f;
        sky.GlowHdrScale = .94f;
        sky.GlowHdrLuminanceCap = 5;
        for (int i=0;i<7;i++)
            sky.SetGlowLevel(i,i switch { 0 => .72f, 1 => .46f, 2 => .24f, 3 => .095f, _ => 0 });
    }

    internal Vector3 SunDirection => _sun.Basis.Z;
    internal Color SkyReflection { get; private set; }
    // Start at the same local hour on each retry. One cycle fits a typical ride.
    internal const float DaySeconds = 96;
    internal readonly record struct Daylight(Color Zenith,Color Horizon,float Tint,float Energy,float Elevation,float Night);
    private static readonly Daylight[] Hours =
    [
        new(new("634981"),new("ffad87"),.54f,.83f,39,.22f),
        new(new("4286c6"),new("ffefc3"),.46f,1.09f,60,0),
        new(new("502a61"),new("ff8353"),.65f,.79f,36,.27f),
        new(new("0b1231"),new("729dff"),.78f,.49f,48,1)
    ];
    private readonly float _start, _pitchOffset, _yaw;
    private readonly bool _orbital;
    internal Daylight Hour { get; private set; }
    internal readonly List<ShaderMaterial> OrbitMaterials = new();

    internal void SetTime(float elapsed)
    {
        float phase = _start + elapsed * Hours.Length / DaySeconds;
        int index = (int)phase;
        var a = Hours[index % Hours.Length];
        var b = Hours[(index+1) % Hours.Length];
        float t = Mathf.SmoothStep(0,1,phase-index);
        Hour = new(a.Zenith.Lerp(b.Zenith,t),a.Horizon.Lerp(b.Horizon,t),
            Mathf.Lerp(a.Tint,b.Tint,t),Mathf.Lerp(a.Energy,b.Energy,t),
            Mathf.Lerp(a.Elevation,b.Elevation,t),Mathf.Lerp(a.Night,b.Night,t));
        // Cast along the narrow catwalk even at dawn and sunset.
        float yaw = _yaw + 9*Mathf.Cos(phase*Mathf.Pi*.5f);
        _sun.RotationDegrees = new(-Hour.Elevation-_pitchOffset,yaw,0);
        _rim.RotationDegrees = new(-17,180+yaw,0);
        var direction = SunDirection;
        foreach (var surface in OrbitMaterials) surface.SetShaderParameter("sun_dir",direction);
    }

    public MissionLighting(Node3D view, MissionRunData mission)
    {
        var route = mission.Route;
        var rng = new System.Random(route.LandscapeSeed ^ 0x298c);
        Glow(_environment);
        _orbital = route.InOrbit;
        _start = (route.LandscapeSeed >> 9)&3;
        _pitchOffset = rng.Next(-3,4);
        _yaw = rng.Next(54,69)*(rng.Next(2)==0 ? -1 : 1);
        SetTime(0);
        Color sunlight = route.Theme switch
        {
            EnvironmentTheme.Frozen => new("c5e4ff"),
            EnvironmentTheme.Derelict => new("ffbea3"),
            EnvironmentTheme.Industrial => new("ffdaab"),
            _ => new("fff1d7")
        };
        float exposure = .91f + .18f*rng.NextSingle();
        bool low = mission.Modifiers.Contains(MissionModifierType.LowVisibility);
        foreach (Biome zone in System.Enum.GetValues<Biome>())
        {
            var (fill, ambient, key, sun) = zone switch
            {
                Biome.Industrial => ("98b6ed", .43f, "ffd1a2", 1.10f),
                Biome.Station => ("a6a2ec", .35f, "c4d8ff", .78f),
                Biome.Jungle => ("8ed3c9", .41f, "fff2b2", 1.06f),
                Biome.Hills => ("bfdfff", .58f, "ffe8c4", 1.28f),
                Biome.Desert => ("d4b8c0", .47f, "ffce90", 1.48f),
                Biome.Mountain => ("aedaff", .56f, "e7f6ff", 1.32f),
                Biome.Underwater => ("66bce0", .45f, "8ff6ff", .74f),
                Biome.Caves => ("b39fe8", .34f, "cab9ff", .61f),
                Biome.Ruins => ("c2a7c5", .43f, "ffdb9d", 1.03f),
                Biome.City => ("96b2f8", .42f, "d2deff", .87f),
                Biome.Asteroid => ("8c9bde", .37f, "ecf3ff", 1.29f),
                Biome.Barrens => ("cfacaf", .45f, "ffe0b3", 1.38f),
                Biome.Outpost => ("a9bce7", .41f, "ffe4c2", 1.12f),
                Biome.Hangar => ("88aff8", .45f, "c6eaff", .98f),
                Biome.GunDeck => ("b4a4da", .38f, "ffd0b7", .94f),
                Biome.Reactor => ("75ccd9", .38f, "b4edff", .85f),
                Biome.Caldera => ("e0826b", .44f, "ffa060", 1.04f),
                Biome.Dynamo => ("a9acff", .43f, "ffde87", .98f),
                Biome.SunDunes => ("fff0c7", .59f, "fff1bd", 1.61f),
                Biome.Abyss => ("a67fe4", .23f, "c3a3ff", .39f),
                Biome.IceFjord => ("92d6fc", .55f, "dcffff", 1.22f),
                Biome.Wildwood => ("a1dbc0", .47f, "f2ffae", 1.13f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
            };
            var sky = new Color(MissionRoute.Regions[(int)zone].Sky);
            var reflected = zone switch
            {
                Biome.Industrial => "78cfff", Biome.Station => "ef94d6",
                Biome.Jungle => "5fffc1", Biome.Hills => "ffe699",
                Biome.Desert => "ff9572", Biome.Mountain => "80cbff",
                Biome.Underwater => "4fffd6", Biome.Caves => "e683ff",
                Biome.Ruins => "ffae5a", Biome.City => "ff66ac",
                _ => MissionRoute.Regions[(int)zone].Accent
            };
            _regions[(int)zone] = new(sky,new(fill),ambient*(low ? .65f : 1),
                new Color(key).Lerp(sunlight,.38f),sun*exposure*(low ? .8f : 1),new(reflected));
        }
        SetRegion(route.Segments[0].Zone,route.Segments[0].Zone,1);
        var rig = new Node3D { Name = "MissionLighting" };
        view.AddChild(rig);
        rig.AddChild(new WorldEnvironment { Name = "PlanetSky", Environment = _environment });
        rig.AddChild(_sun);
        rig.AddChild(_rim);
        for (int i=0;i<_pool.Length;i++)
        {
            // Mission units are pixels. A gentle attenuation keeps the deck lit 80 px below a lamp.
            _pool[i] = new OmniLight3D { Name = $"LocalLight{i}", Visible = false,
                ShadowEnabled = false, OmniAttenuation = .22f, LightSpecular = .52f };
            rig.AddChild(_pool[i]);
        }
    }

    public void SetRegion(Biome previous,Biome current,float t,WeatherState weather = default)
    {
        var a = _regions[(int)previous];
        var b = _regions[(int)current];
        // Blend the influence of outside light at biome boundaries too.
        static float Outdoors(Biome zone) => zone switch
        {
            Biome.Abyss or Biome.Caldera or Biome.Caves => 0,
            Biome.Underwater or Biome.Station or Biome.Hangar or Biome.Reactor or Biome.GunDeck => .35f,
            _ => 1
        };
        float outside = Mathf.Lerp(Outdoors(previous),Outdoors(current),t);
        float tint = Hour.Tint*outside;
        var sky = a.Sky.Lerp(b.Sky,t).Lerp(Hour.Zenith,_orbital ? 0 : tint);
        var haze = new Color("8795ae").Lerp(new Color("db934e"),weather.Sand);
        _environment.BackgroundColor = sky.Lerp(haze,.21f*weather.Cloud+.18f*weather.Fog);
        _environment.AmbientLightColor = a.Fill.Lerp(b.Fill,t).Lerp(Hour.Zenith,.39f*tint).Lerp(haze,.32f*weather.Cloud);
        _environment.AmbientLightEnergy = Mathf.Lerp(a.Ambient,b.Ambient,t)*(1+.11f*weather.Cloud);
        // Start scattering behind the track so the rider and approaching
        // rail keep their full local contrast.
        _environment.FogLightColor = sky.Lerp(_environment.AmbientLightColor,.42f).Lerp(haze,.51f*weather.Sand);
        _environment.FogDensity = .27f+.12f*weather.Cloud+.18f*weather.Fog;
        _sun.LightColor = a.Key.Lerp(b.Key,t).Lerp(Hour.Horizon,tint).Lerp(new Color("b9d8ff"),weather.Cloud*.28f);
        _sun.LightEnergy = Mathf.Lerp(a.Sun,b.Sun,t)*Mathf.Lerp(1,Hour.Energy,outside)*(1+.12f*weather.Sun-.48f*weather.Cloud);
        // Low, opposing light picks out bevels even in the sun's shadow.
        _rim.LightColor = a.Rim.Lerp(b.Rim,t).Lerp(a.Fill.Lerp(b.Fill,t),.18f);
        _rim.LightEnergy = (.61f+.33f*weather.Cloud+.24f*weather.Fog)*_environment.AmbientLightEnergy*2;
        SkyReflection = _rim.LightColor.Lerp(_environment.AmbientLightColor,.36f+.28f*weather.Cloud);
    }

    public StandardMaterial3D Lens(Color tint)
    {
        if (!_lenses.TryGetValue(tint,out var lens))
            _lenses[tint] = lens = new StandardMaterial3D
            {
                AlbedoColor = tint, EmissionEnabled = true, Emission = tint,
                EmissionEnergyMultiplier = 2.85f
            };
        return lens;
    }

    public void Register(Vector3 center,Color tint,float range,float energy,float pulse = 0)
        => _sites.Add(new(center,tint,range,energy,pulse));

    public void UpdateFixtures(Vector3 focus,float time,WeatherState weather,ShaderMaterial deck)
    {
        // Four sites per tile, with at least 180 px between anchors. Fade outside the play view.
        _used = 0;
        _wetDeck = weather.Rain > .001f ? deck : null;
        foreach (var site in _sites)
        {
            float distance = Mathf.Abs(site.Center.X-focus.X);
            if (distance >= 680 || Mathf.Abs(site.Center.Y-focus.Y)>440) continue;
            float pulse = 1+site.Pulse*Mathf.Sin(time*2.3f+site.Center.X*.071f);
            float energy = site.Energy*1.18f*pulse*(1-Mathf.SmoothStep(500,680,distance))
                *(1+.35f*weather.Cloud+.28f*weather.Fog);
            Illuminate(site.Center,site.Tint,site.Range,energy);
            if (_used == _pool.Length) break;
        }
        if (deck == null) return;
        deck.SetShaderParameter("rain",weather.Rain);
        _wetDeck?.SetShaderParameter("clock",time);
    }

    // Reserve the pool for track fixtures first. Nearby drops in the same
    // pile share a single spare light and never compete with combat effects.
    internal void LightSalvage(Vector3 center,Color tint,float range,float energy)
    {
        if (_used == _pool.Length || energy < .04f) return;
        for (int i=0;i<_used;i++)
            if (center.DistanceSquaredTo(_pool[i].Position)<26*26) return;
        Illuminate(center,tint,range,energy);
    }

    private void Illuminate(Vector3 center,Color tint,float range,float energy)
    {
        var light = _pool[_used];
        light.Position = center;
        light.LightColor = tint;
        light.OmniRange = range;
        light.LightEnergy = energy;
        light.Visible = true;
        if (_wetDeck != null)
        {
            _sources[_used] = new(center.X,center.Y,center.Z,range);
            var color = tint.SrgbToLinear();
            _radiance[_used] = new(color.R,color.G,color.B,energy);
        }
        _used++;
    }

    internal void ReflectLights(CombatLighting combat)
    {
        for (int i=_used;i<_pool.Length;i++) _pool[i].Visible = false;
        if (_wetDeck == null) return;
        int count = combat.Reflections(_sources,_radiance,_used);
        _wetDeck.SetShaderParameter("source_count",count);
        _wetDeck.SetShaderParameter("sources",_sources);
        _wetDeck.SetShaderParameter("radiance",_radiance);
    }
}
