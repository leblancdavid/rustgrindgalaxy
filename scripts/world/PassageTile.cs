using Godot;
using System.Linq;

public enum Passage { None, Falls, Lift, Gravity, Portal, Hatch }

public partial class PassageTile : LevelTile
{
    public Passage Kind { get; private set; }
    public float Travel { get; private set; }
    private StaticBody2D _door;
    private AnimatableBody2D _lift;
    private bool _carrying, _announced;
    private float _startX;

    public static TraversalTile Pick(Biome zone, Passage last, System.Random rng)
    {
        Passage[] options = zone switch
        {
            Biome.Industrial => [Passage.Lift, Passage.Hatch, Passage.Falls],
            Biome.Station => [Passage.Gravity, Passage.Portal, Passage.Hatch],
            Biome.City => [Passage.Lift, Passage.Gravity, Passage.Portal],
            Biome.Underwater => [Passage.Gravity, Passage.Portal, Passage.Falls],
            Biome.Caves or Biome.Ruins => [Passage.Hatch, Passage.Portal, Passage.Falls],
            _ => [Passage.Falls, Passage.Falls, Passage.Hatch, Passage.Lift]
        };
        var choices = options.Where(p => p != last).ToArray();
        return Design(choices[rng.Next(choices.Length)],zone);
    }

    public static TraversalTile Design(Passage kind, Biome zone)
    {
        string title = kind switch
        {
            Passage.Falls => zone switch
            {
                Biome.Desert => "Sandfall", Biome.Mountain => "Glacial Falls",
                Biome.Industrial => "Coolant Spill", Biome.Underwater => "Reef Trench",
                _ => "Cascade"
            },
            Passage.Hatch => zone is Biome.Station or Biome.Industrial ? "Hidden Depot" : "Crystal Hollow",
            Passage.Gravity => "Gravity Inverter", Passage.Portal => "Phase Gate", _ => "Freight Lift"
        };
        FloorSegment[] floor = kind switch
        {
            Passage.Falls => [new(0,420,164,164),new(420,800,524,524),new(800,960,524,734),new(960,1280,734,734)],
            Passage.Hatch => [new(0,360,164,164),new(360,860,364,364),new(860,1160,364,164),new(1160,1280,164,164)],
            _ => [new(0,640,164,164),new(640,1280,-96,-96)]
        };
        var prize = kind switch
        {
            Passage.Falls => new Vector2(1090,718), Passage.Hatch => new Vector2(754,348),
            _ => new Vector2(920,-112)
        };
        return new($"{zone} {title}",floor,prize,[],[],Passage:kind);
    }

    public static PassageTile Create(TraversalTile line)
    {
        var tile = new PassageTile { Name = "Passage", Kind = line.Passage, FloorSegments = line.Floor,
            LeftGroundY = line.Floor[0].StartY, RightGroundY = line.Floor[^1].EndY };
        var ground = new StaticBody2D();
        tile.AddChild(ground);
        foreach (var f in line.Floor)
        {
            float bottom = Mathf.Max(f.StartY,f.EndY)+420;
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
        if (line.Passage == Passage.Lift)
        {
            tile._lift = new AnimatableBody2D { Name = "Lift", Position = new(540,171), SyncToPhysics = false };
            tile._lift.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new(196,14) } });
            tile.AddChild(tile._lift);
        }
        return tile;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_carrying && Travel > 0 && Kind != Passage.Hatch)
        {
            Travel = Mathf.MoveToward(Travel,0,(float)delta*.8f);
            if (_lift != null) _lift.Position = new(540,171-260*Mathf.SmoothStep(0,.78f,Travel));
        }
    }

    public bool Carry(PlayerController rider, World world, float dt)
    {
        var p = rider.Position-Position;
        if (!_announced && p.X > 65)
        {
            _announced = true;
            world.HudLayer.Notify(Kind switch
            {
                Passage.Hatch => "Trapdoor  •  Ride into the cache or jump across",
                Passage.Falls => "Cliff ahead  •  Release direction to stay level",
                Passage.Gravity => "Gravity inverter  •  Ride into the field",
                Passage.Portal => "Phase gate  •  Ride through to the upper level",
                _ => "Freight lift  •  Roll aboard to ascend"
            },1.8f);
        }
        if (Kind == Passage.Falls) return false;
        if (Kind == Passage.Hatch)
        {
            if (p.X is > 370 and < 516 && p.Y is > 154 and < 170) _door.CollisionLayer = 0;
            if (_door.CollisionLayer == 0) Travel = Mathf.Min(1,Travel+dt*5);
            return false;
        }
        if (!_carrying)
        {
            if (p.X is < 490 or > 640 || p.Y is < 145 or > 170 || !rider.IsOnFloor()) return false;
            _startX = p.X;
            _carrying = true;
            Travel = 0;
        }
        bool gravity = Kind == Passage.Gravity;
        Travel = Kind == Passage.Portal ? 1 : Mathf.Min(1,Travel+dt/(gravity ? 1.05f : 1.45f));
        float t = Travel;
        float rise = Mathf.SmoothStep(0,.78f,t);
        float x = Mathf.Lerp(_startX,540,Mathf.SmoothStep(0,.22f,t));
        x = Mathf.Lerp(x,gravity ? 800 : 714,Mathf.SmoothStep(.76f,1,t));
        // Clear the rim before crossing it; release the inverted rider upright in midair.
        float arc = gravity ? 52*Mathf.SmoothStep(.35f,.8f,t) : 0;
        rider.Position = Position+new Vector2(x,164-260*rise-arc);
        rider.Rotation = gravity ? Mathf.Pi*(Mathf.SmoothStep(0,.27f,t)-Mathf.SmoothStep(.58f,.88f,t)) : 0;
        rider.Velocity = Vector2.Zero;
        if (_lift != null) _lift.Position = new(540,171-260*rise);
        if (t >= 1)
        {
            _carrying = false;
            rider.Velocity = gravity ? new(360,-60) : new(220,0);
        }
        return true;
    }
}
