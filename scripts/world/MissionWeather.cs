using Godot;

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
    private readonly GameSettings _settings;
    private readonly MeshInstance3D _veil, _foreground, _sky, _clouds;
    private readonly ShaderMaterial _horizon = SurfaceMaps.Sky();
    private readonly ShaderMaterial _bank = new() { Shader = GD.Load<Shader>("res://scripts/world/CloudBank.gdshader") };
    private readonly ShaderMaterial _material = new(), _near = new();
    private float _lastTime;
    private readonly float _sunSlope;
    public float WindTravel { get; private set; }
    public Vector4 Sunlight { get; private set; }
    internal bool SteadyLights => _settings.ReducedMotion || _settings.ReducedFlash;
    internal bool ReducedMotion => _settings.ReducedMotion;

    public MissionWeather(Node3D view,int seed,Vector3 sun)
    {
        _seed = seed;
        _settings = view.GetNode<GameState>("/root/GameState").Settings;
        _near.Shader = _material.Shader = GD.Load<Shader>("res://scripts/world/Weather.gdshader");
        _sunSlope = sun.X/Mathf.Max(.25f,sun.Y);
        _bank.SetShaderParameter("sun_slope",_sunSlope);
        _bank.SetShaderParameter("seed_offset",seed&255);
        _horizon.SetShaderParameter("seed_offset",seed&255);
        _near.SetShaderParameter("foreground",true);
        var quad = new QuadMesh { Size = new(1800,540) };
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
        _sky.Mesh = _clouds.Mesh = new QuadMesh { Size = new(3000,1000) };
        _sky.Basis = _clouds.Basis = MissionView3D.RideBasis;
    }

    internal static WeatherState Sample(int seed,Biome zone,float time)
    {
        var pattern = zone switch
        {
            Biome.Hills or Biome.Ruins => Meadow,
            Biome.Mountain => Alpine, Biome.Desert => Dunes,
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

    public WeatherState Update(Vector3 focus,float elevation,Vector3 rider,float time,Biome previous,Biome zone,float blend)
    {
        var state = Sample(_seed,previous,time).Blend(Sample(_seed,zone,time),blend);
        // Integrate wind so a new front never teleports the particles.
        if (!ReducedMotion) WindTravel += state.Wind*(time-_lastTime)*(1+.27f*Mathf.Sin(time*1.63f));
        _lastTime = time;
        _veil.Position = focus + Vector3.Forward*48;
        // Keep the particles in front of the entire moving fringe. The view
        // axis offset leaves the rider fade and the low fog in the same place.
        _foreground.Position = focus + Vector3.Back*164 + MissionView3D.RideBasis.Z*150;
        _sky.Position = focus-MissionView3D.RideBasis.Z*2120;
        _clouds.Position = focus-MissionView3D.RideBasis.Z*1700;
        _foreground.Visible = state.Fog+state.Rain+state.Snow+state.Sand > .001f;
        void Apply(ShaderMaterial material,float speed,float wind)
        {
            material.SetShaderParameter("sky",new Vector3(state.Cloud,state.Fog,state.Sun));
            material.SetShaderParameter("storm",new Vector3(state.Rain,state.Snow,state.Sand));
            material.SetShaderParameter("travel",new Vector2(focus.X*speed-WindTravel*wind,-focus.Y*speed));
            material.SetShaderParameter("clock",ReducedMotion ? 0 : time);
        }
        Apply(_material,.69f,1);
        float Weight(Biome target) => Mathf.Lerp(previous==target ? 1 : 0,zone==target ? 1 : 0,blend);
        _material.SetShaderParameter("depth_light",new Vector2(Weight(Biome.Underwater),Weight(Biome.Caves)));
        // Keep the beam and its footprint on the trail in world coordinates.
        float land = 1-Weight(Biome.Caves)-Weight(Biome.Underwater)-Weight(Biome.Station);
        Sunlight = new(_sunSlope,WindTravel*.24f+(_seed&255)*23,
            land*(.36f+.64f*state.Sun)*(1-.79f*state.Cloud),Weight(Biome.Underwater));
        _material.SetShaderParameter("sunlight",Sunlight);
        _material.SetShaderParameter("drift",_settings.ReducedMotion ? 0 : time);
        var accent = new Color(MissionRoute.Regions[(int)previous].Accent)
            .Lerp(new Color(MissionRoute.Regions[(int)zone].Accent),blend);
        _material.SetShaderParameter("horizon",accent);
        var sky = new Color(MissionRoute.Regions[(int)previous].Sky)
            .Lerp(new Color(MissionRoute.Regions[(int)zone].Sky),blend);
        // Express movement in the same projected units used by the sky
        // shaders. Wind only moves clouds, never the dust band or the stars.
        var pan = new Vector2(focus.X,-elevation*MissionView3D.RideBasis.Y.Y)/400;
        void SkyLayer(ShaderMaterial surface)
        {
            surface.SetShaderParameter("zenith",sky);
            surface.SetShaderParameter("dusk",accent);
            surface.SetShaderParameter("weather",new Vector3(state.Cloud,state.Fog,state.Sun));
            surface.SetShaderParameter("open_sky",1-Weight(Biome.Underwater)-Weight(Biome.Caves));
            surface.SetShaderParameter("pan",pan);
        }
        SkyLayer(_horizon);
        SkyLayer(_bank);
        _horizon.SetShaderParameter("polar",Weight(Biome.Mountain));
        _bank.SetShaderParameter("wind",-WindTravel*.00036f);
        if (_foreground.Visible)
        {
            Apply(_near,1.16f,1.5f);
            _near.SetShaderParameter("rider",rider);
        }
        return state;
    }
}
