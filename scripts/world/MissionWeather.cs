using Godot;
using System.Collections.Generic;

internal readonly record struct WeatherState(float Cloud = 0, float Fog = 0, float Sun = 0,
    float Rain = 0, float Snow = 0, float Sand = 0, float Wind = 0)
{
    public WeatherState Blend(WeatherState b,float t) => new(
        Mathf.Lerp(Cloud,b.Cloud,t),Mathf.Lerp(Fog,b.Fog,t),Mathf.Lerp(Sun,b.Sun,t),
        Mathf.Lerp(Rain,b.Rain,t),Mathf.Lerp(Snow,b.Snow,t),Mathf.Lerp(Sand,b.Sand,t),
        Mathf.Lerp(Wind,b.Wind,t));
}

internal sealed class MissionWeather
{
    private static readonly WeatherState Clear = new(Sun:1,Wind:12);
    private static readonly WeatherState Overcast = new(Cloud:.88f,Wind:33);
    private static readonly WeatherState Rain = new(Cloud:1,Fog:.24f,Rain:1,Wind:56);
    private static readonly WeatherState Snow = new(Cloud:.72f,Fog:.32f,Snow:1,Wind:42);
    private static readonly WeatherState Storm = new(Cloud:.92f,Fog:.64f,Sand:1,Wind:165);
    private static readonly WeatherState Mist = new(Cloud:.44f,Fog:1,Wind:9);
    private static readonly WeatherState Haze = new(Fog:.25f,Wind:4);
    private static readonly WeatherState[] Showers = [Overcast,Rain,Mist,Clear];
    private static readonly WeatherState[] Meadow = [Mist,Clear,Overcast,Rain];
    private static readonly WeatherState[] Alpine = [Overcast,Snow,Mist,Clear];
    private static readonly WeatherState[] Dunes = [Clear,Storm,Overcast,Clear];
    private static readonly WeatherState[] Interior = [Haze,Mist,Haze,default];
    private static readonly WeatherState[] Reef = [Haze,new(Fog:.48f,Sun:.46f),Mist,Haze];
    private static readonly WeatherState[] Foundry = [Rain,Overcast,Clear,Mist];
    private readonly int _seed;
    private readonly bool _orbital;
    private readonly GameSettings _settings;
    private readonly MeshInstance3D _veil, _foreground, _sky, _clouds;
    private readonly ShaderMaterial _horizon = SurfaceMaps.Sky();
    // The panorama spans the whole route. Distance sorting its center against
    // a nearby lamp can paint distant hills over the lamp's transparent glow.
    internal const int CloudPriority = -1;
    private readonly ShaderMaterial _bank = new() { Shader = GD.Load<Shader>("res://scripts/world/CloudBank.gdshader"),
        RenderPriority = CloudPriority };
    private readonly ShaderMaterial _material = new(), _near = new();
    private float _lastTime;
    public float WindTravel { get; private set; }
    public Vector4 Sunlight { get; private set; }
    internal bool SteadyLights => _settings.ReducedMotion || _settings.ReducedFlash;
    internal bool ReducedMotion => _settings.ReducedMotion;

    public MissionWeather(Node3D view,MissionRoute route,Vector3 sun,IReadOnlyList<LevelTile> tiles)
    {
        _seed = route.LandscapeSeed;
        _orbital = route.InOrbit;
        _horizon.SetShaderParameter("orbital",_orbital);
        _settings = view.GetNode<GameState>("/root/GameState").Settings;
        _near.Shader = _material.Shader = GD.Load<Shader>("res://scripts/world/Weather.gdshader");
        _bank.SetShaderParameter("seed_offset",_seed&255);
        _horizon.SetShaderParameter("seed_offset",_seed&255);
        _near.SetShaderParameter("foreground",true);
        // At 55° yaw the widest photo lens can see over 3,300 units
        // across the weather surface. Sampling is independent of its size.
        var quad = new QuadMesh { Size = new(8000,8000) };
        MeshInstance3D Layer(string name,ShaderMaterial material)
        {
            var layer = new MeshInstance3D { Name = name, Mesh = quad, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            view.AddChild(layer);
            return layer;
        }
        _veil = Layer("Weather",_material);
        _foreground = Layer("ForegroundWeather",_near);
        _sky = Layer("Horizon",_horizon);
        _clouds = Layer("CloudBank",_bank);
        // The sky and cloud bank are fixed panoramas. Cover the entire
        // route, including the highest and lowest decks and the photo lens.
        float low = 0, high = 0;
        foreach (var tile in tiles)
        {
            low = Mathf.Min(low,-tile.Position.Y-Mathf.Max(tile.LeftGroundY,tile.RightGroundY));
            high = Mathf.Max(high,-tile.Position.Y-Mathf.Min(tile.LeftGroundY,tile.RightGroundY));
        }
        float width = tiles.Count*MissionRoute.Width;
        void Panorama(MeshInstance3D surface,float scale)
        {
            surface.Mesh = new QuadMesh { Size = new(width/scale+12000,(high-low)/scale+7000) };
            surface.Basis = MissionView3D.RideBasis.Scaled(Vector3.One*scale);
            surface.Position = new Vector3(width*.5f,(low+high)*.5f,0)+MissionView3D.DepthOffset(scale);
        }
        Panorama(_sky,26);
        Panorama(_clouds,9);
        // The dunes can be at either end of a route. Place their sun once
        // over that stretch, on the same side as the directional light.
        int dunes = route.Segments.FindIndex(s => s.Zone == Biome.SunDunes);
        if (dunes >= 0)
        {
            int end = route.Segments.FindLastIndex(s => s.Zone == Biome.SunDunes)+1;
            float center = (dunes+end)*.5f*MissionRoute.Width;
            _horizon.SetShaderParameter("sun_x",(center-_sky.Position.X)/_sky.Scale.X+156*Mathf.Sign(sun.X));
        }
    }

    internal static WeatherState Sample(int seed,Biome zone,float time)
    {
        if (zone == Biome.Asteroid || MissionRoute.ShipDeck(zone)) return default;
        if (zone == Biome.SunDunes) return Clear;
        if (zone == Biome.Abyss) return new(Fog:.12f);
        if (zone == Biome.Caldera) return new(Cloud:.46f,Fog:.17f,Wind:34);
        if (zone == Biome.Dynamo) return new(Cloud:.53f,Wind:79);
        var pattern = MissionRoute.Habitat(zone) switch
        {
            Biome.Hills or Biome.Ruins => Meadow,
            Biome.Mountain => Alpine, Biome.Desert or Biome.Barrens or Biome.Outpost => Dunes,
            Biome.Caves or Biome.Station => Interior,
            Biome.Underwater => Reef, Biome.Industrial => Foundry,
            _ => Showers
        };
        float period = 19 + ((seed >> 3)&7);
        int step = Mathf.FloorToInt(time/period);
        int index = (seed+step)&3;
        float mix = Mathf.SmoothStep(period-5,period,time-step*period);
        return pattern[index].Blend(pattern[(index+1)&3],mix);
    }

    public WeatherState Update(Vector3 focus,Vector3 rider,float time,Biome previous,LevelTile tile,float blend,
        MissionLighting lighting)
    {
        var zone = tile.Zone;
        var hour = lighting.Hour;
        var sun = lighting.SunDirection;
        float slope = sun.X/Mathf.Max(.25f,sun.Y);
        _bank.SetShaderParameter("sun_slope",slope);
        var state = _orbital ? default : Sample(_seed,previous,time).Blend(Sample(_seed,zone,time),blend);
        if (tile is PassageTile { Kind:Passage.Sandstorm })
        {
            float x = rider.X-tile.Position.X;
            float front = Mathf.SmoothStep(0,PassageTile.FieldStart,Mathf.Min(x,MissionRoute.Width-x));
            state = state.Blend(Storm with { Wind = -165 },front);
        }
        // Integrate wind so a new front never teleports the particles.
        if (!ReducedMotion) WindTravel += state.Wind*(time-_lastTime)*(1+.27f*Mathf.Sin(time*1.63f));
        _lastTime = time;
        _veil.Position = focus + Vector3.Forward*48;
        // The quads bound shader work to the visible part of the weather.
        // Their textures sample world XY, so only wind needs to accumulate.
        _foreground.Position = focus + Vector3.Back*164 + MissionView3D.RideBasis.Z*150;
        _clouds.Visible = !_orbital;
        _foreground.Visible = state.Fog+state.Rain+state.Snow+state.Sand > .001f;
        void Apply(ShaderMaterial material,float wind)
        {
            material.SetShaderParameter("sky",new Vector3(state.Cloud,state.Fog,state.Sun));
            material.SetShaderParameter("storm",new Vector3(state.Rain,state.Snow,state.Sand));
            material.SetShaderParameter("wind",WindTravel*wind);
            material.SetShaderParameter("clock",ReducedMotion ? 0 : time);
        }
        Apply(_material,1);
        float Weight(Biome target) => Mathf.Lerp(previous==target ? 1 : 0,zone==target ? 1 : 0,blend);
        float cave = Weight(Biome.Caves)+Weight(Biome.Abyss);
        _material.SetShaderParameter("depth_light",new Vector2(Weight(Biome.Underwater),cave));
        _material.SetShaderParameter("atmosphere",new Vector4(Weight(Biome.Caldera),Weight(Biome.Wildwood),
            Weight(Biome.Abyss),_orbital ? 1 : 0));
        // Keep the beam and its footprint on the trail in world coordinates.
        float land = _orbital ? 0 : 1-cave-Weight(Biome.Underwater)-Weight(Biome.Station);
        Sunlight = new(slope,WindTravel*.24f+(_seed&255)*23,
            land*(.36f+.64f*state.Sun)*(1-.79f*state.Cloud)*(1-.88f*hour.Night),Weight(Biome.Underwater));
        _material.SetShaderParameter("sunlight",Sunlight);
        _material.SetShaderParameter("drift",_settings.ReducedMotion ? 0 : time);
        var accent = new Color(MissionRoute.Regions[(int)previous].Accent)
            .Lerp(new Color(MissionRoute.Regions[(int)zone].Accent),blend);
        float daylight = _orbital ? 0 : hour.Tint*(1-Weight(Biome.Underwater)-cave-Weight(Biome.Caldera));
        accent = accent.Lerp(hour.Horizon,daylight);
        _material.SetShaderParameter("horizon",accent);
        var sky = new Color(MissionRoute.Regions[(int)previous].Sky)
            .Lerp(new Color(MissionRoute.Regions[(int)zone].Sky),blend).Lerp(hour.Zenith,daylight);
        void SkyLayer(ShaderMaterial surface)
        {
            surface.SetShaderParameter("zenith",sky);
            surface.SetShaderParameter("dusk",accent);
            surface.SetShaderParameter("weather",new Vector3(state.Cloud,state.Fog,state.Sun));
            surface.SetShaderParameter("night",hour.Night);
            surface.SetShaderParameter("open_sky",1-Weight(Biome.Underwater)-cave);
        }
        SkyLayer(_horizon);
        SkyLayer(_bank);
        _horizon.SetShaderParameter("sun_y",.28f-.01f*hour.Elevation);
        _horizon.SetShaderParameter("lumen",Weight(Biome.SunDunes));
        _horizon.SetShaderParameter("polar",Weight(Biome.Mountain)+Weight(Biome.IceFjord)+Weight(Biome.Dynamo));
        _bank.SetShaderParameter("terrain",new Vector4(Weight(Biome.Desert)+Weight(Biome.SunDunes),
            Weight(Biome.Hills)+Weight(Biome.Jungle)+Weight(Biome.Wildwood),
            Weight(Biome.Mountain)+Weight(Biome.IceFjord),Weight(Biome.Barrens)+Weight(Biome.Ruins)));
        _bank.SetShaderParameter("district",Weight(Biome.City)+Weight(Biome.Industrial)+Weight(Biome.Station));
        _bank.SetShaderParameter("wind",-WindTravel*.00036f);
        if (_foreground.Visible)
        {
            Apply(_near,1.5f);
            _near.SetShaderParameter("rider",rider);
        }
        return state;
    }
}
