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
    private readonly Vector4[] _sources = new Vector4[8], _radiance = new Vector4[8];
    private readonly DirectionalLight3D _rim = new()
    {
        Name = "HorizonLight", LightSpecular = .38f, ShadowEnabled = false
    };
    private readonly Dictionary<Color,StandardMaterial3D> _lenses = new();
    private readonly Godot.Environment _environment = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        GlowEnabled = true, GlowIntensity = .57f, GlowStrength = .91f,
        GlowHdrThreshold = 1.25f, GlowBloom = 0,
        SsaoEnabled = true, SsaoRadius = 9, SsaoIntensity = 1.1f,
        SsaoPower = 1.34f, SsaoDetail = .62f
    };
    private readonly DirectionalLight3D _sun = new()
    {
        Name = "PlanetSun", ShadowEnabled = true,
        DirectionalShadowMaxDistance = 950, ShadowBias = .02f, ShadowBlur = 1.35f
    };

    internal Vector3 SunDirection => _sun.Basis.Z;

    public MissionLighting(Node3D view, MissionRunData mission)
    {
        var route = mission.Route;
        var rng = new System.Random(route.LandscapeSeed ^ 0x298c);
        float pitch = rng.Next(35,57);
        float yaw = rng.Next(22,45)*(rng.Next(2)==0 ? -1 : 1);
        _sun.RotationDegrees = new(-pitch,yaw,0);
        _rim.RotationDegrees = new(-17,180+yaw,0);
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
                _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
            };
            var sky = new Color(MissionRoute.Regions[(int)zone].Sky);
            var reflected = zone switch
            {
                Biome.Industrial => "78cfff", Biome.Station => "ef94d6",
                Biome.Jungle => "5fffc1", Biome.Hills => "ffe699",
                Biome.Desert => "ff9572", Biome.Mountain => "80cbff",
                Biome.Underwater => "4fffd6", Biome.Caves => "e683ff",
                Biome.Ruins => "ffae5a", _ => "ff66ac"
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
                ShadowEnabled = false, OmniAttenuation = .25f, LightSpecular = .42f };
            rig.AddChild(_pool[i]);
        }
    }

    public void SetRegion(Biome previous,Biome current,float t,WeatherState weather = default)
    {
        var a = _regions[(int)previous];
        var b = _regions[(int)current];
        var sky = a.Sky.Lerp(b.Sky,t);
        var haze = new Color("8795ae").Lerp(new Color("db934e"),weather.Sand);
        _environment.BackgroundColor = sky.Lerp(haze,.21f*weather.Cloud+.18f*weather.Fog);
        _environment.AmbientLightColor = a.Fill.Lerp(b.Fill,t).Lerp(haze,.32f*weather.Cloud);
        _environment.AmbientLightEnergy = Mathf.Lerp(a.Ambient,b.Ambient,t)*(1+.11f*weather.Cloud);
        _sun.LightColor = a.Key.Lerp(b.Key,t).Lerp(new Color("b9d8ff"),weather.Cloud*.28f);
        _sun.LightEnergy = Mathf.Lerp(a.Sun,b.Sun,t)*(1+.12f*weather.Sun-.48f*weather.Cloud);
        // Low, opposing light picks out bevels even in the sun's shadow.
        _rim.LightColor = a.Rim.Lerp(b.Rim,t).Lerp(a.Fill.Lerp(b.Fill,t),.18f);
        _rim.LightEnergy = (.52f+.33f*weather.Cloud+.24f*weather.Fog)*_environment.AmbientLightEnergy*2;
    }

    public StandardMaterial3D Lens(Color tint)
    {
        if (!_lenses.TryGetValue(tint,out var lens))
            _lenses[tint] = lens = new StandardMaterial3D
            {
                AlbedoColor = tint, EmissionEnabled = true, Emission = tint,
                EmissionEnergyMultiplier = 2.1f
            };
        return lens;
    }

    public void Register(Vector3 center,Color tint,float range,float energy,float pulse = 0)
        => _sites.Add(new(center,tint,range,energy,pulse));

    public void UpdateFixtures(Vector3 focus,float time,WeatherState weather,ShaderMaterial deck)
    {
        // Four sites per tile, with at least 180 px between anchors. Fade outside the play view.
        int used = 0;
        foreach (var site in _sites)
        {
            float distance = Mathf.Abs(site.Center.X-focus.X);
            if (distance >= 680 || Mathf.Abs(site.Center.Y-focus.Y)>440) continue;
            var light = _pool[used];
            light.Position = site.Center;
            light.LightColor = site.Tint;
            light.OmniRange = site.Range;
            float pulse = 1+site.Pulse*Mathf.Sin(time*2.3f+site.Center.X*.071f);
            light.LightEnergy = site.Energy*pulse*(1-Mathf.SmoothStep(500,680,distance))
                *(1+.35f*weather.Cloud+.28f*weather.Fog);
            light.Visible = true;
            if (weather.Rain > .001f)
            {
                _sources[used] = new(site.Center.X,site.Center.Y,site.Center.Z,site.Range);
                var tint = site.Tint.SrgbToLinear();
                _radiance[used] = new(tint.R,tint.G,tint.B,light.LightEnergy);
            }
            used++;
            if (used == _pool.Length) break;
        }
        for (int i=used;i<_pool.Length;i++) _pool[i].Visible = false;
        if (deck == null) return;
        deck.SetShaderParameter("rain",weather.Rain);
        if (weather.Rain <= .001f) return;
        deck.SetShaderParameter("source_count",used);
        deck.SetShaderParameter("sources",_sources);
        deck.SetShaderParameter("radiance",_radiance);
        deck.SetShaderParameter("clock",time);
    }
}
