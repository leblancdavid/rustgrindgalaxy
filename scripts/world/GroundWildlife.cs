using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private sealed record AnimalRig(ArrayMesh Body,ArrayMesh Head,ArrayMesh Tail,ArrayMesh Left,ArrayMesh Right,
        ArrayMesh Eyes,ArrayMesh Ear,Vector3 Neck,Vector3 Hip,float EyeHeight,float Height);

    private sealed class GroundAnimal
    {
        public LevelTile Tile;
        public Walker Kind;
        public Node3D Root, Body, Head, Tail, Left, Right, Eyes, NearEar, FarEar;
        public Vector3 Neck;
        public System.Random Random;
        public readonly FacingTurn Turn = new();
        public float Height, Size, Center, Radius, Speed, Phase;
        public float X, Direction, Goal, Pace, SpeedNow, Distance, HopLength;
        public float Rest, Pause, Blink, Alert, Stride, Escape;
        public float? NoticedAt;
        public bool Bolting, Listening;

        public float Surface(float x) => -Tile.Position.Y-Tile.GetGroundYAt(x)+
            (Tile.NaturalGround ? DownhillRun.RearShoulder(Tile.Position.X+x) : 3);
    }

    private Node3D _groundWildlife;
    private readonly List<GroundAnimal> _animals = new();
    private readonly Dictionary<Biome,AnimalRig> _animalMeshes = new();

    private void PlaceGroundAnimal(LevelTile tile,List<float> clear,List<float> posts)
    {
        if (tile.HasNode("UpperPlatform")) return;
        var rng = new System.Random(TileSeed(tile)^0x50415753);
        // Visit each 8 px site once per length, starting at a seeded offset.
        // The shortest run fits between adjacent rail uprights. Include the
        // tail at either end in the reservation against gaps and scenery.
        int start = rng.Next(128);
        foreach (float radius in new[] { 58,31,21 })
        for (int attempt=0;attempt<128;attempt++)
        {
            float x = 128+8*((start+attempt*49)%128);
            float reach = radius+26;
            if (posts.Exists(post=>Mathf.Abs(post-x)<radius+35)) continue;
            if (clear.Exists(obstacle=>Mathf.Abs(obstacle-x)<reach+35)) continue;
            if (!tile.NaturalGround && !System.Array.Exists(tile.FloorSegments,s =>
                s.StartX<=x-reach && s.EndX>=x+reach && Mathf.Abs(s.EndY-s.StartY)<.61f*(s.EndX-s.StartX))) continue;
            float site = tile.Position.X+x;
            if (!_deckProps.Reserve(site,reach,reach)) continue;

            var pair = Fauna[tile.Zone];
            var finish = pair.Walker switch
            {
                Walker.Lizard when tile.Zone is Biome.Caves or Biome.Reactor or Biome.Caldera => AnimalSurface.Skin,
                Walker.Lizard or Walker.Tortoise => AnimalSurface.Scales,
                Walker.Crab => AnimalSurface.Chitin, Walker.Penguin => AnimalSurface.Feathers,
                _ => AnimalSurface.Fur
            };
            var tailFinish = pair.Walker switch
            {
                Walker.Panda or Walker.Fox or Walker.Cat => AnimalSurface.Brush,
                Walker.Mouse when tile.Zone==Biome.Station => AnimalSurface.Brush,
                Walker.Mouse => AnimalSurface.Skin,
                Walker.Hare when tile.Zone==Biome.SunDunes => AnimalSurface.Skin,
                _ => finish
            };
            if (!_animalMeshes.TryGetValue(tile.Zone,out var rig))
                _animalMeshes[tile.Zone] = rig = BuildAnimal(tile.Zone,pair,tailFinish);
            var root = new Node3D { Name = $"{pair.Animal} {_animals.Count}" };
            _groundWildlife.AddChild(root);
            var body = AnimalPart(root,rig.Body,pair.Walker==Walker.Tortoise ? AnimalSurface.Shell : finish);
            var head = AnimalPart(body,rig.Head,finish);
            var tail = AnimalPart(body,rig.Tail,tailFinish);
            head.Position = rig.Neck;
            tail.Position = rig.Hip;
            float speed = pair.Walker switch
            {
                Walker.Mouse or Walker.Lizard => 37, Walker.Hare => 44,
                Walker.Tortoise => 11, Walker.Penguin => 20, _ => 29
            };
            var animal = new GroundAnimal {
                Tile = tile, Kind = pair.Walker, Center = x, Radius = radius,
                X = x+(rng.NextSingle()-.5f)*radius, Random = rng,
                Size = .70f*(.99f+.15f*rng.NextSingle()), Speed = speed*(.9f+.2f*rng.NextSingle()),
                Phase = rng.NextSingle()*Mathf.Tau, Height = rig.Height, Root = root, Neck = rig.Neck,
                Body = body, Head = head, Tail = tail,
                Left = AnimalPart(root,rig.Left,finish), Right = AnimalPart(root,rig.Right,finish),
                Eyes = AnimalPart(pair.Walker==Walker.Crab ? body : head,rig.Eyes,AnimalSurface.Eyes),
                Blink = .5f+3*rng.NextSingle()
            };
            animal.Eyes.Position = Vector3.Up*rig.EyeHeight;
            if (rig.Ear!=null)
            {
                animal.NearEar = AnimalPart(head,rig.Ear,finish);
                animal.FarEar = AnimalPart(head,rig.Ear,finish);
                animal.NearEar.Position = new(-.69f,2.37f,1.87f);
                animal.FarEar.Position = new(-.69f,2.37f,-1.87f);
            }
            _animals.Add(animal);
            PlanWalk(animal);
            animal.Turn.Advance(animal.Direction,0,0,true);
            PoseAnimal(animal);
            return;
        }
    }

    private void MoveGroundAnimals(Vector3 focus,Vector3 rider,float velocityX,float dt)
    {
        if (dt<=0) return;
        foreach (var animal in _animals)
        {
            if (Mathf.Abs(animal.Tile.Position.X+animal.Center-focus.X)<740)
            {
                if (!animal.Root.Visible) continue;
                RunAnimal(animal,rider,velocityX,dt);
                PoseAnimal(animal);
            }
            else if (animal.Alert>0 || animal.NoticedAt.HasValue || Mathf.Abs(animal.X-animal.Center)>WalkRange*animal.Radius)
            {
                // Clear the previous approach, including an interrupted
                // sprint, only once the whole run has left the camera.
                animal.X = animal.Center;
                animal.Rest = animal.Alert = animal.Stride = animal.Escape = animal.SpeedNow = 0;
                animal.NoticedAt = null;
                animal.Bolting = false;
                PlanWalk(animal);
                animal.Turn.Advance(animal.Direction,0,0,true);
                PoseAnimal(animal);
                animal.Root.Show();
            }
        }
    }

    private const float GatherSeconds = .09f;
    private const float WalkRange = .62f;

    // Draw once per outing from this animal's tile seed. Short trips can
    // continue in the same direction after a stop, even on the smallest deck.
    private static void PlanWalk(GroundAnimal a)
    {
        float left = a.Center-WalkRange*a.Radius, right = a.Center+WalkRange*a.Radius;
        if (a.NoticedAt is float rider)
        {
            // A rider waiting nearby can watch the animal settle down. Use
            // the far shoulder if necessary to keep a safe distance from them.
            if (rider<a.X)
            {
                left = Mathf.Max(left,rider+72);
                right = Mathf.Min(a.Center+a.Radius,Mathf.Max(right,left+14));
            }
            else
            {
                right = Mathf.Min(right,rider-72);
                left = Mathf.Max(a.Center-a.Radius,Mathf.Min(left,right-14));
            }
        }
        float minTrip = Mathf.Min(8,(right-left)*.30f);
        float back = a.X-left, ahead = right-a.X;
        a.Direction = back<minTrip || ahead>=minTrip && a.Random.Next(2)==0 ? 1 : -1;
        float room = a.Direction>0 ? ahead : back;
        a.Pace = a.Speed*a.Size*(.78f+.49f*a.Random.NextSingle());
        float seconds = a.Kind switch
        {
            Walker.Tortoise => 1.38f, Walker.Mouse or Walker.Lizard => .48f,
            Walker.Hare => .63f, _ => .71f
        };
        float trip = a.Pace*seconds*(1+1.28f*a.Random.NextSingle());
        // Vary the turnaround even when a short run cuts a long trip short.
        trip = Mathf.Max(minTrip,Mathf.Min(trip,room*(.48f+.51f*a.Random.NextSingle())));
        a.Goal = Mathf.Clamp(a.X+a.Direction*trip,left,right);
        if (a.Kind==Walker.Hare)
        {
            float span = Mathf.Abs(a.Goal-a.X)/a.Size;
            a.HopLength = span/Mathf.Max(1,Mathf.Round(span/23));
            a.Distance = 0;
        }
    }

    private static void PauseWalk(GroundAnimal a)
    {
        a.SpeedNow = 0;
        a.Listening = a.Bolting || a.Random.Next(2)==0;
        a.Bolting = false;
        a.Pause = a.Rest = (a.Kind==Walker.Mouse ? .31f : .44f)+.85f*a.Random.NextSingle();
    }

    private void RunAnimal(GroundAnimal a,Vector3 rider,float velocityX,float dt)
    {
        float riderX = rider.X-a.Tile.Position.X;
        float dx = a.X-riderX;
        // At speed, let the animal clear the bank before the rider masks
        // the landing. On rollers, compare heights at the rider's feet.
        float lead = Mathf.Clamp(Mathf.Sign(dx)*velocityX*.24f,0,94);
        float groundX = a.Tile.NaturalGround ? Mathf.Clamp(riderX,0,MissionRoute.Width) : a.X;
        bool level = Mathf.Abs(a.Surface(groundX)-rider.Y)<74;
        bool near = level && Mathf.Abs(dx)<148+lead;
        if (!level || Mathf.Abs(a.Center-riderX)>170+a.Radius) a.NoticedAt = null;
        bool cornered = Mathf.Abs(a.Center-riderX)+a.Radius<80;
        bool jump = near && (Mathf.Abs(dx)<68+lead || cornered);
        if (a.Escape==0 && near && (jump || a.NoticedAt==null || (riderX-a.NoticedAt.Value)*Mathf.Sign(dx)>10))
        {
            a.NoticedAt = riderX;
            a.Direction = dx<0 ? -1 : 1;
            a.Goal = a.Center+a.Direction*a.Radius;
            a.Bolting = true;
            a.Rest = 0;
        }
        // Commit even if the board passes during the windup. If there is
        // no longer space for a safe step at the end of a run, dive for cover.
        if (a.Escape>0 || jump) a.Escape += dt;
        bool fleeing = a.Bolting || a.Escape>0;
        a.Alert = Mathf.MoveToward(a.Alert,fleeing ? 1 : 0,dt*(fleeing ? 7 : 1.4f));
        if (a.Rest>0)
        {
            a.Rest = Mathf.Max(0,a.Rest-dt);
            if (a.Rest==0) PlanWalk(a);
        }
        a.Blink -= dt;
        if (a.Blink<=0) a.Blink = 1.7f+3.1f*a.Random.NextSingle();
        a.Turn.Advance(a.Direction,dt,fleeing ? .10f : .19f,false);
        float before = a.X;
        if (a.Rest==0 && a.Escape<GatherSeconds)
        {
            float pace = fleeing ? a.Speed*(a.Size+1.72f*a.Alert) : a.Pace;
            float acceleration = pace*(fleeing ? 18 : 7);
            float brake = Mathf.Sqrt(2*acceleration*Mathf.Abs(a.Goal-a.X));
            a.SpeedNow = Mathf.MoveToward(a.SpeedNow,Mathf.Min(pace,brake),dt*acceleration);
            float facing = a.Kind==Walker.Crab ? 1 : Mathf.Max(0,a.Direction*a.Turn.Side);
            a.X = Mathf.MoveToward(a.X,a.Goal,dt*a.SpeedNow*facing);
            if (a.Escape==0 && (a.X==a.Goal || a.Bolting && !near)) PauseWalk(a);
        }
        float distance = Mathf.Abs(a.X-before);
        if (distance>0)
        {
            // Count whole hops between stops. On foot, follow the surface
            // length rather than sliding sideways on steep ground.
            if (a.Kind==Walker.Hare)
                a.Distance += distance/(a.Size*(fleeing ? 29 : a.HopLength));
            else a.Distance += new Vector2(distance,a.Surface(a.X)-a.Surface(before)).Length()/(a.Size*(1+.36f*a.Alert));
        }
        a.Stride = Mathf.MoveToward(a.Stride,distance>0 ? 1 : 0,dt*11);
    }

    private void PoseAnimal(GroundAnimal a)
    {
        float time = _motionTime+a.Phase;
        bool crab = a.Kind==Walker.Crab, hop = a.Kind==Walker.Hare;
        var (duration,height) = a.Kind switch
        {
            Walker.Hare or Walker.Ibex or Walker.Cat => (.44f,38f),
            Walker.Crab or Walker.Tortoise or Walker.Penguin => (.34f,22f),
            _ => (.40f,30f)
        };
        float gather = Mathf.SmoothStep(0,GatherSeconds,a.Escape);
        float air = Mathf.Clamp((a.Escape-GatherSeconds)/duration,0,1);
        float tuck = Mathf.Sin(Mathf.Pi*air);
        float crouch = gather*(1-Mathf.SmoothStep(0,.13f,air));
        float away = .22f*gather+.78f*Mathf.SmoothStep(0,.68f,air);
        float angle = Mathf.Atan2(a.Surface(a.X+6)-a.Surface(a.X-6),12);
        var foot = new Vector3(a.Tile.Position.X+a.X,a.Surface(a.X),a.Tile.NaturalGround ? -22 : -20);
        if (air>0)
        {
            // Curve away within the reserved span. Recede along the viewing
            // axis so the arc ends under the lip even on a downhill grade.
            float room = a.Radius-a.Direction*(a.X-a.Center);
            float travel = a.Direction*Mathf.Min(36,room+14)*air*(1.5f-.5f*air);
            foot.X += travel;
            foot.Y = a.Surface(a.X+travel)+4*height*air*(1-air)-20*air*air;
            foot -= MissionView3D.RideBasis.Z*(132*air);
        }
        var turn = crab ? new Basis(Vector3.Up,a.Turn.Side*(.13f+.68f*away)) : a.Turn.Yaw(.13f-1.28f*away);
        float pitch = crab ? 0 : .48f*(1-2*air)*Mathf.SmoothStep(0,.15f,air);
        a.Root.Position = foot;
        a.Root.Basis = new Basis(Vector3.Back,angle*(1-away))*turn*new Basis(Vector3.Back,pitch)
            *Basis.FromScale(Vector3.One*(a.Size*(1-.46f*air)));
        if (air>=1) a.Root.Hide();

        float length = a.Kind switch
        {
            Walker.Hare => 1, // Already measured in whole hops.
            Walker.Mouse or Walker.Lizard or Walker.Penguin => 7.6f,
            Walker.Ibex or Walker.Panda => 11, _ => 9.4f
        };
        float cycle = Mathf.PosMod(a.Distance/length,1);
        float phase = cycle*Mathf.Tau;
        float gait = a.Stride*(1-gather);
        float swing = Mathf.Sin(phase)*gait;
        // Land on the front paws first, then bring the haunches through.
        float flight = Mathf.Clamp((cycle-.10f)/.77f,0,1);
        float bound = hop ? 23*flight*(1-flight)*gait*Mathf.Clamp(a.HopLength/19+a.Alert,.62f,1) : 0;
        float step = hop ? bound-.52f*gait : .48f*Mathf.Abs(swing);
        float rest = a.Rest>0 ? 1-a.Rest/a.Pause : 0;
        float gesture = Mathf.SmoothStep(0,.28f,rest)*(1-Mathf.SmoothStep(.69f,1,rest));
        float listen = a.Listening ? gesture : 0;
        float nose = gesture-listen;
        float breath = Mathf.Sin(time*(a.Kind==Walker.Mouse ? 6 : 3.8f));
        bool waddle = a.Kind==Walker.Penguin;
        float lean = hop ? .19f*swing : waddle ? .15f*swing : .045f*swing;
        float sway = a.Kind==Walker.Lizard ? .16f*swing : .036f*swing;
        a.Body.Position = Vector3.Up*(a.Height*(1-.22f*crouch)+step+.17f*breath+.32f*listen-.54f*nose);
        a.Body.Rotation = new(waddle ? .17f*swing : 0,sway,lean+(crab || waddle ? 0 : .08f*listen-.14f*nose));

        if (crab)
        {
            // Alternate which claw rises. The eyestalks follow the display.
            float wave = .12f*Mathf.Sin(time*4)+.19f*a.Alert-.26f*crouch;
            a.Head.Rotation = new(0,0,wave+.57f*listen+.11f*swing);
            a.Tail.Rotation = new(0,0,-wave-.57f*nose+.11f*swing);
            a.Eyes.Rotation = new(0,.15f*(listen-nose),.08f*(listen-nose));
        }
        else
        {
            float dip = a.Kind switch
            {
                Walker.Ibex => .79f, Walker.Hare or Walker.Panda => .54f, Walker.Mouse => .18f,
                Walker.Lizard or Walker.Tortoise => .25f, _ => .39f
            };
            float sniff = .065f*breath+nose*(.087f*Mathf.Sin(19*time)-dip);
            float glance = .08f*Mathf.Sin(time*2.3f)+(away*.30f-listen*.35f)*a.Direction+.38f*a.Turn.Lead;
            float reach = a.Kind==Walker.Tortoise ? 1.52f*listen-1.23f*nose : .53f*nose;
            a.Head.Position = a.Neck+Vector3.Right*reach;
            a.Head.Rotation = new(.13f*listen,glance-sway,sniff+.23f*listen+.15f*a.Alert-.26f*crouch-.56f*lean);
            float blink = Mathf.SmoothStep(.012f,.069f,Mathf.Abs(a.Blink-.071f));
            a.Eyes.Scale = new(1,.085f+.915f*blink,1);
            if (a.NearEar!=null)
            {
                float flick = gesture*Mathf.Sin(rest*14)*.24f;
                float fold = .48f*a.Alert+.24f*tuck+.24f*swing-.16f*listen+.09f*breath;
                a.NearEar.Rotation = new(.19f,0,fold+.18f+flick);
                a.FarEar.Rotation = new(-.16f,0,fold-.26f-.53f*flick);
            }
            float swish = .21f*Mathf.Sin(3*time)-sway*2;
            float flickTail = a.Kind==Walker.Cat ? .39f*gesture*Mathf.Sin(rest*8) : .13f*nose;
            a.Tail.Rotation = waddle ? new(0,0,.48f*swing-.59f*gesture-.78f*tuck) :
                new(0,swish,.12f*Mathf.Sin(time*3.7f)+flickTail+.16f*swing-.14f*a.Alert+.32f*tuck);
        }

        // The supporting feet travel backward at ground speed. Bend the
        // legs from the shoulder, leaving the other pair free to swing ahead.
        float reachX = (1-4*Mathf.Abs(cycle-.5f))*gait*length*.25f*(1+.36f*a.Alert);
        if (crab) reachX *= a.Direction;
        if (hop) reachX = -1.8f*swing-1.65f*tuck;
        float lift = hop ? .88f*swing : 1.52f*swing;
        float paws = bound+.39f*a.Height*tuck;
        void Plant(Node3D pair,float dx,float dy)
        {
            var leg = waddle ? Vector3.Up : new Vector3(-dx/a.Height,1-.63f*dy/a.Height,0);
            pair.Transform = new(new Basis(Vector3.Right,leg,Vector3.Back),new(dx,paws+dy,0));
        }
        Plant(a.Left,reachX,Mathf.Max(0,lift));
        Plant(a.Right,-reachX,Mathf.Max(0,-lift));
    }
}
