using Godot;
using System.Linq;

public enum Passage { None, Falls, Lift, Gravity, Portal, Hatch, ZeroG, Rapids, LiftFalls, GateFalls, PowderFalls,
    LowGravity, ReefJets, Geyser, Sandstorm, Avalanche, Landslide, Roots }
internal enum FlowSurface { Water, Lava, Ice, Snow }

public partial class PassageTile : LevelTile
{
    public Passage Kind { get; private set; }
    public float Travel { get; private set; }
    internal const float LiftWidth = 196, LiftDepth = 14;
    internal const float FieldStart = 128, FieldEnd = MissionRoute.Width-FieldStart, FlightHeight = 174;
    internal const float WindLine = 64, JetRadius = 54, JetHeight = 86, GeyserHeight = 150;
    public int Variant { get; private set; }
    internal float[] Vents { get; private set; } = [];
    internal TerrainHazard[] Hazards { get; private set; } = [];
    internal (float Start,float End,float Height)[] Gusts { get; private set; } = [];
    internal float WindHeight(float x)
    {
        foreach (var gust in Gusts)
            if (x-Position.X >= gust.Start && x-Position.X < gust.End) return gust.Height;
        return 0;
    }
    internal bool InsideField(float x) => x-Position.X is >= FieldStart and < FieldEnd;
    internal bool InsideOutage(float x) => Kind == Passage.ZeroG && InsideField(x);
    internal bool HasField => Kind >= Passage.LowGravity;
    internal static Passage LocalField(Biome zone,bool expanded = true) => zone switch
    {
        Biome.Asteroid => Passage.LowGravity, Biome.Underwater => Passage.ReefJets,
        Biome.Caldera => Passage.Geyser, Biome.Desert or Biome.SunDunes => Passage.Sandstorm,
        Biome.Mountain or Biome.IceFjord when expanded => Passage.Avalanche,
        Biome.Jungle or Biome.Wildwood or Biome.Hills when expanded => Passage.Roots,
        Biome.Barrens or Biome.Caves or Biome.Ruins or Biome.Abyss when expanded => Passage.Landslide,
        _ => Passage.None
    };

    private static float[] Mouths(Passage kind,int variant) => (kind,variant) switch
    {
        (Passage.ReefJets,0) => [360,794],
        (Passage.ReefJets,1) => [228,604,980],
        (Passage.ReefJets,2) => [272,948],
        (Passage.Geyser,0) => [536],
        (Passage.Geyser,1) => [266,764],
        (Passage.Geyser,2) => [215,584,953],
        _ => []
    };
    private static (float Start,float End,float Height)[] Wind(int variant) => variant switch
    {
        1 => [(FieldStart,496,48),(708,FieldEnd,85)],
        2 => [(FieldStart,384,80),(462,784,46),(888,FieldEnd,68)],
        _ => [(FieldStart,FieldEnd,WindLine)]
    };

    // Fire once per crossing of the mouth, even when braking to a stop on it.
    private float _spentVent;
    internal float LastVentX { get; private set; }
    internal Vector2 VentContact { get; private set; }
    internal bool CatchVent(Vector2 position)
    {
        float x = position.X-Position.X;
        float center = 0;
        foreach (float vent in Vents)
            if (Mathf.Abs(x-vent)<=JetRadius) { center = vent; break; }
        if (center==0)
        {
            _spentVent = 0;
            return false;
        }
        if (_spentVent==center || Position.Y+LeftGroundY-position.Y > (Kind==Passage.Geyser ? GeyserHeight : JetHeight))
            return false;
        _spentVent = LastVentX = center;
        VentContact = new(x-center,Position.Y+LeftGroundY-position.Y);
        Travel = 1; // A short spray burst on the same clock as the launch.
        return true;
    }
    private const float LiftX = 540;
    internal Vector2 LiftTop => _lift.Position - Vector2.Down*(LiftDepth/2);
    internal float LiftStopX => FloorSegments[1].StartX-20;
    internal float DockY => FloorSegments[1].StartY;
    internal Vector2 PortalEntry => new(FloorSegments[^2].EndX-138,FloorSegments[^2].EndY);
    internal Vector2 PortalExit => new(FloorSegments[^1].StartX+74,RightGroundY);
    private const float PulseSeconds = .48f;
    // The camera and the light in transit share the gate's physics clock.
    internal float PhaseProgress => Mathf.SmoothStep(0,.30f,(1-Travel)*PulseSeconds);
    internal float PhaseFlight => Mathf.Min(1,PhaseProgress/.8f);
    internal bool DropsToPool => Kind is Passage.LiftFalls or Passage.GateFalls or Passage.PowderFalls;
    internal bool BigDrop => DropsToPool || Kind == Passage.LowGravity && FloorSegments.Length>1;
    internal bool HasPool => DropsToPool || Kind == Passage.Rapids;
    internal FloorSegment Lip => FloorSegments[Kind == Passage.LiftFalls ? 1 : 0];
    internal const int CurrentStart = 144, LakeStart = 784;
    internal FloorSegment Basin => Kind switch
    {
        Passage.Rapids => new(LakeStart,MissionRoute.Width,RightGroundY,RightGroundY),
        Passage.LiftFalls => FloorSegments[2],
        _ => FloorSegments[1]
    };
    internal float PoolX => Basin.StartX;
    internal float PoolEnd => Basin.EndX;
    internal FlowSurface Surface => Kind == Passage.PowderFalls ? FlowSurface.Snow : SurfaceFor(Zone);
    private static FlowSurface SurfaceFor(Biome zone) => zone switch
    {
        Biome.Caldera => FlowSurface.Lava,
        Biome.Mountain or Biome.IceFjord => FlowSurface.Ice,
        _ => FlowSurface.Water
    };
    internal bool OnChannel(float localX) => HasPool && localX >= (Kind == Passage.Rapids ? 0 : PoolX) && localX < PoolEnd;
    // A few pixels of the board can overhang the lip while still on the upper deck.
    internal bool OnSurface(Vector2 position) => OnChannel(position.X-Position.X)
        && (!BigDrop || Mathf.Abs(position.Y-Position.Y-Basin.StartY) < 2);
    internal bool Occupied => _ride != null;
    private StaticBody2D _door;
    private AnimatableBody2D _lift;
    private World _ride;
    private bool _announced;
    private float _startX;

    public static TraversalTile Pick(Biome zone, Passage last, System.Random rng)
    {
        Passage[] options = zone switch
        {
            Biome.Industrial => [Passage.Lift, Passage.Hatch, Passage.Falls],
            Biome.Station => [Passage.Gravity, Passage.Portal, Passage.Hatch],
            Biome.Asteroid => [Passage.Gravity, Passage.Portal, Passage.Lift],
            Biome.Barrens => [Passage.Lift, Passage.Hatch],
            Biome.Caldera or Biome.Caves => [Passage.Rapids, Passage.Rapids, Passage.GateFalls,
                Passage.Falls, Passage.Hatch, zone == Biome.Caldera ? Passage.LiftFalls : Passage.Portal],
            Biome.Mountain or Biome.IceFjord => [Passage.Rapids, Passage.Rapids, Passage.LiftFalls,
                Passage.GateFalls, Passage.PowderFalls, Passage.Falls, Passage.Hatch, Passage.Lift],
            Biome.Jungle or Biome.Wildwood or Biome.Hills =>
                [Passage.Rapids, Passage.Rapids, Passage.LiftFalls, Passage.GateFalls, Passage.Falls, Passage.Hatch, Passage.Lift],
            Biome.Dynamo => [Passage.Gravity, Passage.Portal, Passage.Lift],
            Biome.Abyss => [Passage.Hatch, Passage.Portal],
            Biome.Outpost or Biome.Hangar or Biome.GunDeck or Biome.Reactor => [Passage.Lift, Passage.Portal, Passage.Hatch],
            Biome.City => [Passage.Lift, Passage.Gravity, Passage.Portal],
            Biome.Underwater => [Passage.Gravity, Passage.Portal, Passage.Falls],
            Biome.Ruins => [Passage.Hatch, Passage.Portal, Passage.Falls],
            _ => [Passage.Falls, Passage.Falls, Passage.Hatch, Passage.Lift]
        };
        var choices = options.Where(p => p != last).ToArray();
        return Design(choices[rng.Next(choices.Length)],zone);
    }

    public static TraversalTile Design(Passage kind, Biome zone, bool gravityDrop = true, int variant = 0)
    {
        string title = kind switch
        {
            Passage.Falls => zone switch
            {
                Biome.Desert or Biome.SunDunes => "Sandfall", Biome.Mountain or Biome.IceFjord => "Glacial Falls",
                Biome.Caldera => "Lava Falls",
                Biome.Industrial => "Coolant Spill", Biome.Underwater => "Reef Trench",
                _ => "Cascade"
            },
            Passage.Hatch => HasDepot(zone) ? "Hidden Depot" : "Crystal Hollow",
            Passage.Rapids => SurfaceFor(zone) switch
            {
                FlowSurface.Lava => "Lava Run", FlowSurface.Ice => "Frozen Lake",
                _ => "River Rapids"
            },
            Passage.LiftFalls => "High Falls Lift", Passage.GateFalls => "Plunge Gate",
            Passage.PowderFalls => "Powder Falls",
            Passage.ZeroG => "Gravity Outage",
            Passage.LowGravity => "Gravity Pocket", Passage.ReefJets => "Reef Jets",
            Passage.Geyser => "Lava Geyser", Passage.Sandstorm => "Sandstorm",
            Passage.Avalanche => "Avalanche", Passage.Landslide => "Landslide", Passage.Roots => "Thorn Roots",
            Passage.Gravity => "Gravity Inverter", Passage.Portal => "Phase Gate", _ => "Freight Lift"
        };
        // Leave extra room for a mid-drop flip before gravity returns on the deepest shelf.
        var (lip,depth) = variant switch { 1 => (244,556), 2 => (486,360), _ => (352,480) };
        FloorSegment[] floor = kind switch
        {
            Passage.LowGravity when gravityDrop => [new(0,lip,164,164),new(lip,1280,164+depth,164+depth)],
            Passage.ZeroG or >= Passage.LowGravity =>
                [new(0,MissionRoute.Width,164,164)],
            Passage.Rapids => CurrentProfile(zone),
            Passage.LiftFalls => [new(0,640,164,164),new(640,760,-224,-224),new(760,1280,464,464)],
            Passage.GateFalls => [new(0,248,164,164),new(248,936,788,788),new(936,1280,404,404)],
            Passage.PowderFalls => [new(0,360,164,164),new(360,1280,724,724)],
            Passage.Falls => [new(0,420,164,164),new(420,800,524,524),new(800,960,524,734),new(960,1280,734,734)],
            Passage.Hatch => [new(0,360,164,164),new(360,860,364,364),new(860,1160,364,164),new(1160,1280,164,164)],
            _ => [new(0,640,164,164),new(640,1280,-96,-96)]
        };
        var prize = kind switch
        {
            // A rider holding Up against the flight ceiling can still collect it.
            Passage.ZeroG => new Vector2(MissionRoute.Width/2, floor[0].StartY-FlightHeight-4),
            // Put the crystal along the arc of an unassisted ride off the lip.
            Passage.LowGravity when gravityDrop => new Vector2(floor[0].EndX+356,floor[0].EndY+208),
            Passage.LowGravity => new Vector2(670,-46),
            Passage.ReefJets => new Vector2(Mouths(kind,variant)[^1]+76,16),
            Passage.Geyser => new Vector2(Mouths(kind,variant)[^1]+113,-80),
            Passage.Sandstorm => new Vector2(variant==1 ? 832 : 678,164-Wind(variant)[variant==0 ? 0 : 1].Height-39),
            Passage.Avalanche or Passage.Landslide or Passage.Roots =>
                new Vector2(TerrainHazard.Sites(variant)[^1],60),
            Passage.Rapids or Passage.LiftFalls or Passage.GateFalls or Passage.PowderFalls => new Vector2(1160,floor[^1].EndY-16),
            Passage.Falls => new Vector2(1090,718), Passage.Hatch => new Vector2(754,348),
            _ => new Vector2(920,-112)
        };
        return new($"{zone} {title}",floor,prize,[],[],Passage:kind,Variant:variant);
    }

    private static FloorSegment[] CurrentProfile(Biome zone)
    {
        float depth = SurfaceFor(zone) switch { FlowSurface.Lava => 528, FlowSurface.Ice => 576, _ => 464 };
        var floor = new FloorSegment[MissionRoute.Width/DownhillRun.Step];
        float y = 164;
        for (int i=0;i<floor.Length;i++)
        {
            int x = (i+1)*DownhillRun.Step;
            float next = 164+depth*Mathf.SmoothStep(CurrentStart,LakeStart,x);
            floor[i] = new(x-DownhillRun.Step,x,y,next);
            y = next;
        }
        return floor;
    }

    internal static bool HasDepot(Biome zone) =>
        zone is Biome.Station or Biome.Industrial or Biome.Outpost || MissionRoute.ShipDeck(zone);

    public static PassageTile Create(TraversalTile line)
    {
        var tile = new PassageTile { Name = "Passage", Kind = line.Passage, FloorSegments = line.Floor, Variant = line.Variant,
            LeftGroundY = line.Floor[0].StartY, RightGroundY = line.Floor[^1].EndY };
        tile.Vents = Mouths(line.Passage,line.Variant);
        if (tile.Kind==Passage.Sandstorm) tile.Gusts = Wind(line.Variant);
        if (tile.Kind is Passage.Avalanche or Passage.Landslide or Passage.Roots)
            tile.Hazards = TerrainHazard.Sites(line.Variant).Select(x => new TerrainHazard(tile.Kind,x)).ToArray();
        if (tile.Kind == Passage.Rapids)
        {
            tile.NaturalGround = true;
            DownhillRun.AddSurface(tile);
            return tile;
        }
        var ground = new StaticBody2D();
        tile.AddChild(ground);
        foreach (var f in line.Floor)
        {
            float bottom = Mathf.Max(f.StartY,f.EndY)+420;
            if (tile.BigDrop) bottom = Mathf.Max(bottom,tile.Basin.StartY+80);
            Vector2[] points = [new(f.StartX,f.StartY),new(f.EndX,f.EndY),new(f.EndX,bottom),new(f.StartX,bottom)];
            ground.AddChild(new CollisionPolygon2D { Polygon = points });
            tile.AddChild(new Polygon2D { Polygon = points });
        }
        if (line.Passage == Passage.Hatch)
        {
            tile._door = new StaticBody2D { Name = "Trapdoor", Position = new(440,171) };
            tile._door.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new(160,14) } });
            tile.AddChild(tile._door);
            ground.AddChild(new CollisionShape2D { Position = new(690,171),
                Shape = new RectangleShape2D { Size = new(340,14) } });
        }
        if (line.Passage is Passage.Lift or Passage.LiftFalls)
        {
            // The right guide keeps the nose of the board clear of the wall.
            // Its top is flush with the upper deck, so a jump can clear it early.
            float rim = line.Floor[1].StartX;
            ground.AddChild(new CollisionShape2D {
                Position = new((tile.LiftStopX+rim)/2,(tile.LeftGroundY+tile.DockY)/2),
                Shape = new RectangleShape2D { Size = new(rim-tile.LiftStopX,tile.LeftGroundY-tile.DockY) }
            });
            tile._lift = new AnimatableBody2D { Name = "Lift", Position = new(LiftX,tile.LeftGroundY+LiftDepth/2) };
            // The returning car must pass a rider waiting on the lower floor.
            tile._lift.AddChild(new CollisionShape2D { OneWayCollision = true, OneWayCollisionMargin = .15f,
                Shape = new RectangleShape2D { Size = new(LiftWidth,LiftDepth) } });
            tile.AddChild(tile._lift);
        }
        return tile;
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (var hazard in Hazards) hazard.Step((float)delta);
        if (!Occupied && Travel == 0) return;
        float dt = (float)delta;
        if (Occupied)
        {
            var rider = _ride.Player;
            var p = rider.Position-Position;
            // Keep the car at the dock through an ollie or a remount. Allow
            // the whole 16 px collider to clear the edge before returning.
            bool left = _lift != null
                ? Mathf.Abs(p.X-LiftX) > LiftWidth/2+8 || p.Y > LiftTop.Y+8
                : p.X is < 490 or > 800;
            if (rider.IsDead || left)
            {
                _ride = null;
                // An interrupted inversion has no release burst at the beacon.
                if (Kind == Passage.Gravity) Travel = 0;
            }
        }
        if (_lift != null)
        {
            // Move the floor before MoveAndSlide. Godot supplies its velocity
            // to grounded riders and handles takeoff and landing normally.
            if (Occupied && Travel == 1) return;
            float duration = (Occupied ? 1.15f : 1.25f)*(LeftGroundY-DockY)/260;
            float next = Mathf.MoveToward(Travel,Occupied ? 1 : 0,dt/duration);
            if (next == 1) _ride.Sounds.Play(GameAudio.Cue.Seal);
            Travel = next;
            _lift.Position = new(LiftX,Mathf.Lerp(LeftGroundY,DockY,Mathf.SmoothStep(0,1,Travel))+LiftDepth/2);
        }
        else if (Kind == Passage.Hatch) Travel = Mathf.Min(1,Travel+dt*5);
        else if (!Occupied) Travel = Mathf.MoveToward(Travel,0,dt/PulseSeconds);
    }

    // Only the gravity inverter takes over the rider's movement for a tick.
    public bool Carry(PlayerController rider, World world, float dt)
    {
        if (Kind == Passage.ZeroG) return false; // Free flight stays under rider control.
        var p = rider.Position-Position;
        if (!_announced && p.X > 65)
        {
            _announced = true;
            world.HudLayer.Notify(Kind switch
            {
                Passage.Hatch => "Trapdoor  •  Ride into the cache or jump across",
                Passage.LowGravity when BigDrop => "Low gravity  •  Ride off the edge and float down",
                Passage.LowGravity => "Low gravity  •  Charge a jump for extra airtime",
                Passage.ReefJets => "Reef jets  •  Ride the bubbles up or jump clear",
                Passage.Geyser => "Lava geyser  •  Ride through for a high launch",
                Passage.Sandstorm => "Sandstorm  •  Jump above the headwind for a tailwind",
                Passage.Avalanche => "Avalanche  •  Jump the rolling snow or wait for it to pass",
                Passage.Landslide => "Landslide  •  Jump the boulders as they hit the trail",
                Passage.Roots => "Thorn roots  •  Charge at the rumble, jump over the sprouts",
                Passage.Rapids => Surface switch
                {
                    FlowSurface.Lava => "Lava run  •  Skim the molten slope for speed",
                    FlowSurface.Ice => "Frozen lake  •  Ride the chute and glide across the ice",
                    _ => "Rapids  •  Ride the current for speed"
                },
                Passage.LiftFalls => "High falls  •  Ride the lift, then drop into the pool",
                Passage.GateFalls => "Plunge gate  •  Drop to the ring below",
                Passage.PowderFalls => "Powder falls  •  Hold right to land level in the snow",
                Passage.Falls => "Cliff ahead  •  Release direction to stay level",
                Passage.Gravity => "Gravity inverter  •  Ride into the field",
                Passage.Portal => "Phase gate  •  Ride through to the upper level",
                _ => "Freight lift  •  Steer or jump as you ride up"
            },1.8f);
        }
        foreach (var hazard in Hazards) hazard.Approach(world,p.X,LeftGroundY-p.Y);
        if (HasField || Kind is Passage.Falls or Passage.Rapids or Passage.PowderFalls) return false;
        if (Kind == Passage.Hatch)
        {
            if (Travel == 0 && p.X is > 370 and < 516 && p.Y is > 154 and < 170)
            {
                _door.CollisionLayer = 0;
                Travel = dt*5;
                world.Sounds.Play(GameAudio.Cue.Hydraulic,-2,1.3f);
            }
            return false;
        }
        if (Kind is Passage.Portal or Passage.GateFalls)
        {
            // A low jump through the aperture keeps its height and velocity.
            // If the rider cleared the ring, catch them on the lower runout.
            var offset = p-PortalEntry;
            bool landed = p.X <= FloorSegments[^2].EndX && Mathf.Abs(offset.Y) < 2 && rider.IsOnFloor();
            if (offset.X >= 0 && (landed || (offset.X < 22 && offset.Y is >= -62 and <= 0)))
            {
                rider.InterruptTravel();
                rider.Position = Position+PortalExit+new Vector2(0,offset.Y);
                Travel = 1;
                world.Sounds.Play(GameAudio.Cue.Well,-2,1.35f);
                world.Sounds.Play(GameAudio.Cue.RayTrail,-1,.82f);
            }
            return false;
        }
        bool boarding = p.X is >= 490 and <= 640 && Mathf.Abs(p.Y-LeftGroundY) < 2 && rider.IsOnFloor();
        if (_lift != null)
        {
            if (boarding && !Occupied && Travel == 0)
            {
                _ride = world;
                world.Sounds.Play(GameAudio.Cue.Hydraulic,1,.8f);
            }
            return false;
        }
        if (!Occupied)
        {
            if (!boarding) return false;
            rider.InterruptTravel();
            _startX = p.X;
            _ride = world;
            Travel = 0;
            world.Sounds.Play(GameAudio.Cue.Well,-2,.86f);
        }
        Travel = Mathf.Min(1,Travel+dt/1.05f);
        float t = Travel;
        float rise = Mathf.SmoothStep(0,.78f,t);
        float x = Mathf.Lerp(_startX,540,Mathf.SmoothStep(0,.22f,t));
        x = Mathf.Lerp(x,800,Mathf.SmoothStep(.76f,1,t));
        // Clear the rim before crossing it; release the inverted rider upright in midair.
        float arc = 52*Mathf.SmoothStep(.35f,.8f,t);
        rider.Position = Position+new Vector2(x,Mathf.Lerp(LeftGroundY,RightGroundY,rise)-arc);
        rider.Rotation = Mathf.Pi*(Mathf.SmoothStep(.06f,.32f,t)-Mathf.SmoothStep(.58f,.88f,t));
        rider.Velocity = Vector2.Zero;
        if (t >= 1)
        {
            _ride = null;
            rider.Velocity = new(360,-60);
            world.Sounds.Play(GameAudio.Cue.Boost,-3,1.2f);
        }
        return true;
    }
}
