using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    // The ship has no region. In a border tile, mix new emissions in the same
    // proportion as the scenery. Detached particles keep their original finish.
    internal (Biome From,Biome To,float Blend)? RideBiomes { get; set; }
    private Biome? SampleBiome()
    {
        if (RideBiomes is not { } zones) return null;
        return zones.Blend >= 1 || _trailRandom.Randf() < zones.Blend ? zones.To : zones.From;
    }

    private enum Fleck { Bubble, Leaf, Cinder, Sand, Snow, Crystal, Stone, Metal, Spark }
    private readonly record struct Drift(Fleck Kind,Vector2 Start,Vector2 Travel,Vector2 Bend,
        Color Tint,float Born,float Life,float Size,float Spin);
    private const int DriftLimit = 64;
    private readonly List<Drift> _biomeTrail = new(DriftLimit);
    private float _nextPackAir, _nextBoardAir, _nextGrit;
    private static readonly Color[] Accents = System.Array.ConvertAll(MissionRoute.Regions,r => new Color(r.Accent));
    private static readonly Color Ochre = new("8f431a");

    private void AddFleck(Fleck kind,Vector2 start,Vector2 travel,Vector2 bend,Color tint,float life,float size)
    {
        if (_biomeTrail.Count == DriftLimit) _biomeTrail.RemoveAt(0);
        // Pick the turn once, so neighboring pieces can tumble independently.
        float spin = _trailRandom.RandfRange(4,11)*(_trailRandom.Randf()<.5f ? -1 : 1);
        _biomeTrail.Add(new(kind,start,travel,bend,tint,_time,life,size,spin));
    }

    private void ReleaseBubble(Vector2 start,Vector2 drift)
    {
        float life = _trailRandom.RandfRange(.67f,1.12f);
        float size = _trailRandom.RandfRange(2,5.1f);
        var rise = Vector2.Up*(55+size*9);
        AddFleck(Fleck.Bubble,start,(rise+drift*.6f)*life,drift*.13f,
            Foam.Lerp(Ion,_trailRandom.Randf()*.63f),life,size);
        // A smaller bead peels away from the larger pockets of air.
        if (size>_trailRandom.RandfRange(3,4.2f))
            AddFleck(Fleck.Bubble,start,(rise*.73f+drift)*life,drift*.23f,Foam,life*.92f,
                size*_trailRandom.RandfRange(.32f,.57f));
    }

    // Air escapes from the suit and the underside of the moving deck even
    // during a grab, a grind or a stop. Only the release follows the joint.
    private void ShedFromRider(PassageTile passage)
    {
        float Range(float a,float b) => _trailRandom.RandfRange(a,b);
        // Carry the fractional frame forward, but never catch up after a gap.
        bool Due(ref float next,float rate)
        {
            if (_time<next) return false;
            next = Mathf.Max(_previousTime,next)+Range(.64f,1.36f)/rate;
            return true;
        }
        if (RideBiomes is { } zones && (zones.To==Biome.Underwater || zones.Blend<1 && zones.From==Biome.Underwater))
        {
            if (Due(ref _nextPackAir,7.5f) && SampleBiome()==Biome.Underwater)
                ReleaseBubble(Plane(_rider.Pack),Vector2.Left*(_rider.FacingSide*Range(15,40)));
            if (Due(ref _nextBoardAir,11) && SampleBiome()==Biome.Underwater)
            {
                float side = _trailRandom.Randf()<.5f ? -1 : 1;
                var edge = BoardPose*new Vector3(side*Range(10,17),-3,Range(-4,4));
                ReleaseBubble(Plane(edge),Vector2.Right*(side*Range(12,34)));
            }
        }
        if (RideWeather.Sand>.1f && Due(ref _nextGrit,18) && _trailRandom.Randf()<RideWeather.Sand)
        {
            var wind = Vector2.Right*RideWeather.Wind;
            float line = passage?.WindHeight(_player.Position.X) ?? 0;
            if (line>0 && passage.Position.Y+passage.LeftGroundY-_player.Position.Y>=line) wind = -wind;
            var at = Plane(_rider.Pack.Lerp(BoardPose.Origin,_trailRandom.Randf()));
            AddFleck(Fleck.Sand,at,wind*Range(.38f,.62f),Vector2.Up*Range(-6,13),
                new("ffda89"),Range(.29f,.48f),Range(1,1.9f));
        }
    }

    // Return true when the local material replaces the ordinary dust. Leaves,
    // stone and deck filings can still kick up soil or splash through rain.
    private bool ScatterGround(Biome zone,Vector2 origin,Vector2 side,Vector2 up,float force)
    {
        float Range(float a,float b) => _trailRandom.RandfRange(a,b);
        bool landing = force>0;
        float power = landing ? force : Mathf.Clamp(_player.Velocity.Length()/245,.55f,1);
        var at = Plane(MissionView3D.Point(origin))+up*2;
        var wind = Vector2.Right*RideWeather.Wind;
        var tint = Accents[(int)zone];
        float size = Range(.85f,1.65f)*(landing ? 1.2f : 1);
        float spread = (landing ? Range(48,125) : Range(18,64))*power;
        float height = (landing ? Range(15,46) : Range(9,30))*power;
        var travel = side*spread;
        // A low arc returns to the slope, even on a steep descent.
        var lift = up*height;
        void Loft(Fleck kind,Vector2 drift,Vector2 bend,Color color,float life,Fleck? accent = null)
        {
            // Mix in occasional fragments in place of a regular piece. On a
            // landing keep the main arc intact and vary the low spray instead.
            var detail = accent.HasValue && _trailRandom.Randf()<(landing ? .4f : .2f) ? accent.Value : kind;
            AddFleck(landing ? kind : detail,at,drift,bend,color,life,size);
            if (landing && _trailRandom.Randf()<.78f)
                AddFleck(detail,at,drift*Range(.61f,.91f),bend*Range(.2f,.46f),
                    color.Lightened(.13f),life*Range(.48f,.68f),size*Range(.4f,.66f));
        }
        void Billow(Color color,float radius,float life,float rise,float interval,bool hot = false)
        {
            if (!landing && _time<_nextDust) return;
            // A hard impact sends the cloud outward, keeping its crest below the visor.
            var kick = side*(landing ? Range(100,310) : Range(46,105))*power+up*Range(39,107)*Mathf.Min(power,1);
            Smoke(at,kick+wind*.33f,Fade(color,color.A*.84f),radius*Range(.82f,1.08f),
                life*Range(.89f,1.06f),rise*Range(.75f,1.19f),hot,up);
            _nextDust = _time+interval*Range(.8f,1.24f);
        }
        switch (zone)
        {
            case Biome.Caldera:
                Billow(new("392f3e"),22+12*power,.88f,48,.045f,true);
                Loft(Fleck.Cinder,travel+Vector2.Up*Range(18,52)+wind*.24f,
                    lift*.55f,Ember.Lerp(Gold,_trailRandom.Randf()),Range(.43f,.75f),Fleck.Metal);
                return true;
            case Biome.Desert:
            case Biome.SunDunes:
                float storm = RideWeather.Sand;
                var sand = zone==Biome.Desert ? new Color("f2aa59") : new Color("ffdb89");
                // The lit plume picks up the track lamps. Keep the bright
                // highlights on the loose grains so the cloud retains color.
                Billow(Fade(sand.Darkened(.4f+.12f*storm),.83f+.13f*storm),
                    20+14*power+10*storm,.78f,17+13*storm,.049f-.02f*storm);
                size *= 1+.36f*storm;
                Loft(Fleck.Sand,travel+wind*.29f,lift*(.74f+storm*.52f),
                    sand.Lerp(tint,_trailRandom.Randf()),Range(.33f,.54f),
                    zone==Biome.Desert ? Fleck.Stone : Fleck.Crystal);
                return true;
            case Biome.Mountain:
            case Biome.IceFjord:
                Billow(Fade(Powder.Darkened(.46f),.74f),17+9*power,.64f,21,.054f);
                Loft(zone==Biome.Mountain ? Fleck.Snow : Fleck.Crystal,
                    travel+wind*.12f,lift,tint,Range(.29f,.52f),
                    zone==Biome.Mountain ? Fleck.Crystal : Fleck.Snow);
                return true;
            case Biome.Jungle:
            case Biome.Wildwood:
            case Biome.Hills:
                if (!landing && _trailRandom.Randf()>.73f) return false;
                float shade = _trailRandom.Randf();
                var leaf = zone switch
                {
                    Biome.Hills => new Color("ebad45"),
                    Biome.Wildwood when shade<.3f => new Color("ff7398"),
                    Biome.Wildwood => new Color("77dc32"),
                    Biome.Jungle when shade<.26f => new Color("ffab25"),
                    _ => new Color("16ad65")
                };
                Loft(Fleck.Leaf,travel+wind*.32f,lift*1.43f,
                    leaf.Lerp(tint,shade*.83f),Range(.57f,.87f));
                return false;
            case Biome.Asteroid:
                Loft(Fleck.Stone,travel+lift,lift*.45f,tint.Darkened(.29f),Range(.6f,.93f),Fleck.Crystal);
                return true;
            case Biome.Abyss:
                Loft(Fleck.Crystal,travel*.72f+lift,lift*.64f,tint,Range(.48f,.73f),Fleck.Spark);
                return false;
            default:
                if (!landing && _trailRandom.Randf()>.54f) return false;
                var (kind,accent) = zone switch
                {
                    Biome.Industrial => (Fleck.Metal,Fleck.Cinder),
                    Biome.Station => (Fleck.Metal,Fleck.Crystal),
                    Biome.Caves => (Fleck.Crystal,Fleck.Stone),
                    Biome.Ruins => (Fleck.Stone,Fleck.Sand),
                    Biome.City => (Fleck.Spark,Fleck.Metal),
                    Biome.Barrens => (Fleck.Stone,Fleck.Cinder),
                    Biome.Outpost => (Fleck.Metal,Fleck.Sand),
                    Biome.Hangar => (Fleck.Metal,Fleck.Spark),
                    Biome.GunDeck => (Fleck.Metal,Fleck.Stone),
                    Biome.Reactor => (Fleck.Spark,Fleck.Crystal),
                    Biome.Dynamo => (Fleck.Spark,Fleck.Cinder),
                    _ => (Fleck.Metal,Fleck.Metal)
                };
                if (kind==Fleck.Stone) tint = tint.Darkened(.34f);
                Loft(kind,travel,lift*.85f,tint,Range(.29f,.45f),accent);
                return false;
        }
    }

    private void DrawBiomeTrail(PassageTile passage)
    {
        if (_settings.ReducedMotion || !_player.UseDustFx)
        {
            _biomeTrail.Clear();
            return;
        }
        if (RideBiomes.HasValue && !_player.IsDead && !_player.IsRecovering) ShedFromRider(passage);
        if (_biomeTrail.Count==0) return;
        var visor = Plane(_rider.Visor);
        var deck = Plane(BoardPose.Origin);
        for (int i=_biomeTrail.Count-1;i>=0;i--)
        {
            var p = _biomeTrail[i];
            float t = (_time-p.Born)/p.Life;
            if (t>=1) { _biomeTrail.RemoveAt(i); continue; }
            var center = Bow(p.Start,p.Start+p.Travel,p.Bend,t);
            float phase = p.Size*13+t*p.Spin;
            if (p.Kind is Fleck.Bubble or Fleck.Leaf)
                center.X += (p.Kind==Fleck.Bubble ? 3 : 7)*Mathf.Sin(phase)*Mathf.Sin(t*Mathf.Pi);
            // Fade at the posed visor and board as well as the torso, even in a flip.
            float clearance = Mathf.Min(center.DistanceTo(RiderPosition),
                Mathf.Min(center.DistanceTo(visor),center.DistanceTo(deck)));
            float alpha = (_settings.ReducedFlash ? .45f : .89f)*Mathf.SmoothStep(7,20,clearance);
            if (p.Kind==Fleck.Bubble)
            {
                float pop = Mathf.SmoothStep(.84f,1,t);
                float radius = p.Size*(.57f+.52f*Mathf.Sqrt(t)+pop*.49f);
                Stamp(Brush.Bubble,center,new(radius,radius*(.96f+.08f*Mathf.Cos(phase))),Fade(p.Tint,alpha*(1-pop)));
                continue;
            }
            float size = p.Size*(1-.38f*t);
            alpha *= 1-t*t;
            var ink = Fade(p.Tint,alpha);
            var axis = Vector2.FromAngle(phase)*size;
            var tangent = (p.Travel+p.Bend*(4-8*t)).Normalized();
            switch (p.Kind)
            {
                case Fleck.Leaf:
                    // Slower leaves show a broader face as they turn.
                    var fold = axis.Orthogonal()*(.69f+(3-.12f*Mathf.Abs(p.Spin))*Mathf.Abs(Mathf.Sin(phase*1.37f)));
                    var stem = center-axis*5;
                    var tip = center+axis*6+fold*.52f;
                    Sweep(stem,center+fold*.3f,tip,fold.Length(),ink,0,0,5,Brush.Plain);
                    Face(Point(stem),Point(center-fold*.8f),Point(tip),ink.Darkened(.43f));
                    Spike(stem-axis,center+axis*3,.54f,ink.Lightened(.33f));
                    break;
                case Fleck.Cinder:
                    var heat = 1-Mathf.SmoothStep(.11f,.79f,t);
                    Filament(center-tangent*(9*size),center,.69f*size,Fade(p.Tint,alpha*heat));
                    Puff(center,7*size,Fade(p.Tint,alpha*heat*.79f));
                    Mote(center,1.55f*size,Fade(Ink.Lerp(p.Tint,heat),alpha));
                    break;
                case Fleck.Sand:
                    // Keep a warm shadow under each streak so grit still reads
                    // against both the gold headwind and the pale upper band.
                    Puff(center,12*size,Fade(Ochre,.66f*alpha));
                    Spike(center,center-tangent*size*7,size*1.4f,Fade(Ochre,alpha));
                    Spike(center,center-tangent*size*5,size*.79f,ink);
                    var grain = center+axis*4;
                    Spike(grain,grain-tangent*size*2,size*.73f,ink);
                    break;
                case Fleck.Metal:
                    // Small tumbling flakes catch the lamp on the bevel. The
                    // brightest streaks stay aligned with their flight.
                    var edge = axis.Orthogonal()*(.26f+.45f*Mathf.Abs(Mathf.Sin(phase)));
                    var end = center+axis*2;
                    Strip(center-axis,end,edge,edge*.7f,ink.Darkened(.67f),ink);
                    Strip(center-axis+edge,end+edge*.7f,edge*.31f,edge*.16f,ink,Fade(Hot,alpha));
                    if (p.Size>1.22f)
                        Filament(center-tangent*size*9,center,.65f*size,Fade(ink,alpha*(1-t)));
                    break;
                case Fleck.Spark:
                    Filament(center-tangent*size*14,center,size,ink);
                    Puff(center,5*size,ink);
                    break;
                case Fleck.Snow:
                    Mote(center,size*1.4f,ink);
                    Puff(center,size*4,Fade(Powder,.52f*alpha));
                    break;
                case Fleck.Crystal:
                    Crystal(center,axis.Normalized(),size*3.9f,size*1.3f,ink);
                    break;
                case Fleck.Stone:
                    Spike(center-axis*2,center+axis*3,size*1.7f,ink);
                    break;
            }
        }
    }
}
