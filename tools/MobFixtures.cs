using Godot;
using System;
using System.Collections.Generic;

public partial class MobFixtures : Node
{
    private readonly List<(MobSpecies Species, bool Air)> _roster = new();
    private BiomeMob _mob = null!;
    private int _shots;
    private Vector2 _start;

    public int Prepare()
    {
        foreach (var zone in Enum.GetValues<Biome>())
        {
            var pair = MobRoster.Locals[zone];
            _roster.Add((pair.Ground, false));
            _roster.Add((pair.Air, true));
            if (MissionRoute.Habitat(zone) != zone) continue; // Shared reinforcements already covered.
            var alternate = MobRoster.Alternates[zone];
            _roster.Add((alternate.Ground, false));
            _roster.Add((alternate.Air, true));
            var extra = MobRoster.Reinforcements[zone];
            _roster.Add((extra.Heavy, false));
            _roster.Add((extra.Runner, false));
            _roster.Add((extra.Swarm, true));
            _roster.Add((MobRoster.GroundPacks[zone], false));
        }
        _roster.Add((MobRoster.CommonGround, false));
        _roster.Add((MobRoster.CommonAir, true));
        _roster.Add((MobRoster.CommonRunner, false));
        _roster.Add((MobRoster.CommonFlyer, true));
        _roster.Add((MobRoster.SiegeWalker, false));
        _roster.Add((MobRoster.Carrier, true));
        GetTree().NodeAdded += CountShot;
        return _roster.Count;
    }

    public override void _ExitTree()
    {
        if (_roster.Count > 0) GetTree().NodeAdded -= CountShot;
    }

    private void CountShot(Node node)
    {
        if (node is BulletProjectile shot && shot.Shooter == _mob) _shots++;
    }

    public string BodyName(int index) => _roster[index].Species.Body.ToString();
    public float BodyScale(int index) => _roster[index].Species.Size;
    public int SpeciesIndex(string name) => _roster.FindIndex(p=>p.Species.Name==name);
    public bool Staggering(EnemyBase enemy) => enemy.CurrentState==EnemyState.Stagger;
    public bool Toppling(EnemyBase enemy) => enemy.FallDirection!=0;
    public void SlowWindup(EnemyBase enemy) => enemy.WindupSlow = .5f;

    // Paused gallery only: sample the same articulated rig at a fixed travel speed.
    public void PoseShell(Node3D shell, BiomeMob mob, float time, float dt, bool reduced=false)
    {
        mob.Velocity = new Vector2(mob.Facing*80,0);
        mob.GlobalPosition += mob.Velocity*dt;
        ((MobShell)shell).Animate(mob,mob.GlobalPosition+new Vector2(-100,-35),time,dt,reduced);
    }

    public void SetMissionPaint(GameState state,int mineral)
    {
        if (GameState.Smoke) state.ActiveMission.RobotColors = RobotPaint.FromMineral((MineralType)mineral);
    }

    public bool HasPaint(EnemyBase enemy,int mineral) =>
        enemy.RobotColors == RobotPaint.FromMineral((MineralType)mineral);

    public bool CheckSignalColors()
    {
        var colors = new RobotPaint(new("ff4356"),new("33eeff"),new("52ff98"),new("ffb43c"));
        var models = new PlaceholderModels();
        var shell = models.MobModel(MobRoster.SiegeWalker,colors);
        int count = 0;
        bool valid = true;
        foreach (var node in shell.FindChildren("*","MeshInstance3D",true,false))
        {
            var part = (MeshInstance3D)node;
            if (!models.IsPanel(part)) continue;
            var material = (ShaderMaterial)part.MaterialOverride;
            if (material.GetShaderParameter("lamp").AsSingle()!=0) valid = false;
            count++;
        }
        shell.Free();
        return valid && count>=5;
    }

    public BiomeMob Spawn(int index, PlayerController player, Node2D actors) =>
        SpawnPainted(index,player,actors,-1);

    public BiomeMob SpawnPainted(int index, PlayerController player, Node2D actors,int mineral)
    {
        var (species, air) = _roster[index];
        return SpawnAt(index,actors,player.Position+new Vector2(62,air ? -90 : -14*species.Size),mineral,0);
    }

    public BiomeMob SpawnAt(int index, Node2D actors, Vector2 position, int mineral, int power)
        => SpawnPatrol(index,actors,position,mineral,power,0);

    public int Shots => _shots;
    public BiomeMob SpawnPatrol(int index, Node2D actors, Vector2 position, int mineral, int power,int rank)
    {
        var (species, air) = _roster[index];
        _shots = 0;
        _mob = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn").Instantiate<BiomeMob>();
        _mob.Configure(species, air, power);
        if (rank > 0) _mob.DetectionRange = .5f;
        _mob.ConfigurePatrol(rank);
        if (mineral>=0) _mob.RobotColors = RobotPaint.FromMineral((MineralType)mineral);
        _mob.Position = position;
        _start = _mob.Position;
        actors.AddChild(_mob);
        return _mob;
    }

    public bool Warning() => _mob.Telegraphing;
    public bool Attacking() => _mob.CurrentState==EnemyState.Attack;

    public bool CheckSniperPort(Node3D model)
    {
        var shell = (MobShell)model;
        if (_mob.Species.Attack!=MobAttack.Snipe) return shell.SniperBarrel==null;
        var port = shell.Muzzle(_mob.Species.Body,_mob.AttackPath);
        return shell.SniperBarrel!=null &&
            shell.Joint(MobJoint.Sensor).ToLocal(port).DistanceTo(new(24,1,0))<.001f;
    }

    public void SetVisualOptions(bool reduced) => SetFeedback(reduced,reduced);

    public void SetContrast(bool enabled) => GetNode<GameState>("/root/GameState").Settings.Contrast = enabled;

    public void SetNumbers(bool enabled) => GetNode<GameState>("/root/GameState").Settings.Numbers = enabled;

    public void SetFeedback(bool motion, bool flash)
    {
        var settings = GetNode<GameState>("/root/GameState").Settings;
        settings.ReducedMotion = motion;
        settings.ReducedFlash = flash;
    }

    public BulletProjectile SampleShot(Node2D actors, Vector2 position, int kind, PlayerController player)
    {
        var shot = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn").Instantiate<BulletProjectile>();
        actors.AddChild(shot);
        shot.Initialize(position,kind == 5 ? Vector2.Down : Vector2.Right,240);
        switch (kind)
        {
            case 1: shot.ArcGravity = 780; break;
            case 2: shot.ReverseAfter = .85f; break;
            case 3: shot.SeekTarget = player; break;
            case 4: shot.Weave = 17; break;
        }
        return shot;
    }

    public bool CheckTrail(Node3D visual, int kind, bool motion, bool flash)
    {
        var shot = (ProjectileModel)visual;
        var nose = shot.GetChild<MeshInstance3D>(1);
        var camera = shot.GetViewport().GetCamera3D();
        var center = camera.UnprojectPosition(shot.GlobalPosition);
        if (Mathf.Abs(nose.Transparency-(flash ? .65f : 0))>.01f ||
            camera.UnprojectPosition(nose.GlobalPosition).DistanceTo(center)>.05f) return false;
        if (motion) return shot.Samples==0;
        var points = shot.History;
        var head = camera.UnprojectPosition(new(points[0].X,-points[0].Y,CombatFeedback.FrontDepth));
        if (shot.Samples!=points.Length || head.DistanceTo(center)>.05f) return false;
        // Every point must match the flight path. A tangent extruded backwards
        // from the most recent sample would also be straight on a turning shot.
        var chord = points[0]-points[^1];
        float bend = Mathf.Abs(chord.Normalized().Cross(points[4]-points[0]));
        return chord.Length()>24 && (kind is 0 or 2 ? bend<.01f : bend>.2f);
    }

    public bool CheckTrailRates()
    {
        foreach (int hz in new[] { 30,60,90,120,144 })
        {
            var shot = new ProjectileModel();
            AddChild(shot);
            for (int i=0;i<=hz/2;i++)
            {
                float x = 240f*i/hz;
                shot.SamplePath(new(x,0),1f/hz);
                if (i<hz/4) continue;
                if (shot.Samples!=10) return false;
                for (int j=0;j<shot.Samples;j++)
                    if (Mathf.Abs(shot.TrailPoint(j).X-(x-4*j))>.01f) return false;
            }
            shot.SamplePath(new(300,0),.5f);
            if (shot.Samples!=1) return false;
            shot.Free();
        }
        return true;
    }

    public bool HitFrom(PlayerController player, EnemyBase enemy, int mineral, int side) =>
        Strike(player,enemy,mineral,side,2,false);

    public bool Strike(PlayerController player, EnemyBase enemy, int mineral, int side, float damage, bool periodic)
    {
        var direction = Vector2.Right*side;
        return player.HitMob(enemy,damage,(MineralType)mineral,periodic,incoming:direction)
            && enemy.Velocity.Dot(direction)>0;
    }

    public bool CheckFormation(Node2D actors)
    {
        var tile = actors.GetParent<TileLevelIndustrial>().TileGenerator.ActiveTiles[0];
        var pool = MobRoster.Reinforcements[tile.Zone];
        bool Check(MobSpecies species, int x, int count, int hp)
        {
            int start = actors.GetChildCount();
            if (!TileLevelIndustrial.SpawnReinforcement(actors, species, tile, x, 100)
                || actors.GetChildCount() != start + count) return false;
            var center = tile.Position + new Vector2(x, tile.GetGroundYAt(x));
            for (int i = start; i < start + count; i++)
            {
                var mob = actors.GetChild<BiomeMob>(i);
                var body = mob.GetNode<CollisionShape2D>("CollisionShape2D").Shape;
                if (mob.CurrentHealth != hp || body != mob.GetNode<CollisionShape2D>("HurtArea/CollisionShape2D").Shape
                    || ((RectangleShape2D)body).Size.X != 24 * species.Size
                    || count > 1 && mob.Position.DistanceTo(center) > 80) return false;
            }
            return true;
        }
        return Check(MobRoster.GroundPacks[tile.Zone], 240, 4, 6) && Check(pool.Swarm, 240, 3, 6)
            && Check(MobRoster.SiegeWalker, 350, 1, 90) && Check(MobRoster.Carrier, 350, 1, 90);
    }

    public BulletProjectile ThrowAtFloor(PlayerController player, Node2D actors)
    {
        var shot = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn").Instantiate<BulletProjectile>();
        shot.CollisionMask = 1;
        shot.ReverseAfter = .85f;
        actors.AddChild(shot);
        shot.Initialize(player.GlobalPosition + new Vector2(62, -42), Vector2.Down, 300);
        return shot;
    }

    public string AttackReport() => $"{_mob.Species.Name} / {_mob.CurrentState} / {_shots} shots / {_start} -> {_mob.Position} / floor: {_mob.IsOnFloor()}";

    public bool Resolved() => _mob.CurrentState == EnemyState.Chase && _mob.Species.Attack switch
    {
        MobAttack.Pounce or MobAttack.Ram or MobAttack.Dive => _mob.Position.DistanceTo(_start) > 40,
        MobAttack.Pulse => _shots == 0,
        MobAttack.Volley or MobAttack.Fan => _shots == 3,
        MobAttack.Rain => _shots == 5,
        MobAttack.Nova => _shots is 6 or 10,
        MobAttack.Fork => _shots == 2,
        MobAttack.Snipe => _shots == 1,
        MobAttack.Mark => _shots == 0 && _mob.WarningCenter.DistanceTo(_start) > 30,
        MobAttack.Mortar or MobAttack.Recall or MobAttack.Seeker => _shots == 1,
        MobAttack.Sweep => _shots == 5,
        MobAttack.Spiral => _shots == 8,
        MobAttack.Helix => _shots == 2,
        MobAttack.Backflip => _shots == 1 && _mob.Position.X > _start.X + 35,
        MobAttack.RushShot => _shots == 1 && _mob.Position.X < _start.X - 35,
        MobAttack.Stomp => _shots == 2 && _mob.IsOnFloor(),
        MobAttack.Strafe => _shots == 3 && _mob.Position.DistanceTo(_start) > 45,
        _ => false
    };
}
