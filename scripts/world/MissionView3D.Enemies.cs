using Godot;
using System.Collections.Generic;

public partial class MissionView3D
{
    private readonly List<(Node3D Board,MobShell Rider,Transform3D Deck,Transform3D Hull,float Born,int Side)> _ejected = new();
    private ShaderMaterial _riderEdge;
    private MeshInstance3D[] _bossArmor;
    private readonly Vector3[] _joints = new Vector3[15];
    private bool _tracing;

    internal void TraceRider(bool close)
    {
        if (_bossArmor == null) return;
        if (close != _tracing)
        {
            _tracing = close;
            foreach (var part in _bossArmor)
                part.MaterialOverlay = close ? _riderEdge : null;
        }
        if (close) _rider.TracePose(_camera,_riderEdge,_joints);
    }

    private void DropRivals()
    {
        // The encounter is already settled. Only the discarded model remains.
        for (int i=_ejected.Count-1;i>=0;i--)
        {
            var (board,rider,deck,hull,born,side) = _ejected[i];
            float t = _wearTime-born;
            if (t>1.08f || _preferences.ReducedMotion)
            {
                board.QueueFree();
                _ejected.RemoveAt(i);
                continue;
            }
            board.Transform = new(new Basis(Vector3.Back,side*t*8)*deck.Basis,
                deck.Origin+new Vector3(side*90,40-548*t,-29)*t);
            rider.GlobalTransform = new(new Basis(Vector3.Back,-side*t*5.5f)*hull.Basis,
                hull.Origin+new Vector3(-side*104,134-510*t,-65)*t);
        }
    }

    private void UpdateMobWarning(BiomeMob mob)
    {
        var warning = _warnings[mob];
        if (mob.FiresBurst)
        {
            // Keep the sensor lit between rounds without extending the interrupt window.
            warning.Visible = mob.Telegraphing || mob.ShotsPending;
            if (warning.Visible)
            {
                warning.SetInstanceShaderParameter("charge",mob.ShotsPending ? 1f : mob.Charge);
                warning.SetInstanceShaderParameter("dim",_preferences.ReducedFlash);
            }
            return;
        }
        warning.Visible = mob.Telegraphing;
        if (warning.Visible) ShowWarning(warning,mob.WarningCenter,mob.WarningRadius,mob.Charge);
        if (warning.GetChildCount()==0) return;
        var path = mob.AttackPath;
        var beam = warning.GetChild<MeshInstance3D>(0);
        beam.Visible = warning.Visible && path != Vector2.Zero;
        if (!beam.Visible) return;
        var start = _feedback.Plane(Point(mob.GlobalPosition));
        var end = _feedback.Plane(Point(mob.GlobalPosition+path));
        beam.Position = Point((start+end)*.5f,CombatFeedback.FrontDepth);
        beam.Rotation = new(0,0,-path.Angle());
        beam.Scale = new(start.DistanceTo(end),9,1);
        ChargeWarning(beam,mob.Charge);
    }

    private void ShowWarning(MeshInstance3D ring,Vector2 center,float radius,float charge)
    {
        // Keep the outer edge on the attack radius through camera motion.
        // Both endpoints lie on the simulation plane, even on a banked hull.
        var p = _feedback.Plane(Point(center));
        var edge = _feedback.Plane(Point(center+Vector2.Right*radius));
        float diameter = 2*p.DistanceTo(edge);
        ring.Position = Point(p,CombatFeedback.FrontDepth);
        ring.Scale = new(diameter,diameter,1);
        ChargeWarning(ring,charge);
    }

    private void ChargeWarning(MeshInstance3D cue,float charge)
    {
        cue.SetInstanceShaderParameter("charge",charge);
        cue.SetInstanceShaderParameter("dim",_preferences.ReducedFlash);
        cue.SetInstanceShaderParameter("contrast",_preferences.Contrast);
    }

    // A side fall accelerates down, settles on the armor, then pushes back
    // up before the stagger ends. Damage and collision stay on EnemyBase.
    private static float FallPose(EnemyBase enemy)
    {
        if (enemy.FallDirection==0 || enemy.StaggerAge<0) return 0;
        float time = enemy.StaggerAge;
        float tip = Mathf.Min(1,time/.15f);
        float bounce = Mathf.Sin(Mathf.Clamp((time-.15f)/.073f,0,1)*Mathf.Pi);
        return enemy.FallDirection*(tip*tip-.071f*bounce)*(1-Mathf.SmoothStep(.225f,.395f,time));
    }

    private void TurnEnemy(EnemyBase enemy, FacingTurn turn, float riderX, float dt)
    {
        float dx = riderX-enemy.GlobalPosition.X;
        float direction = enemy switch
        {
            RaiderEnemy walker => walker.LookDirection,
            BiomeMob unit => unit.Facing,
            DroneEnemy or CombatDroneEnemy when enemy.CurrentState!=EnemyState.Patrol =>
                Mathf.Abs(dx)>4 ? Mathf.Sign(dx) : 0,
            _ => Mathf.Abs(enemy.Velocity.X)>3 ? Mathf.Sign(enemy.Velocity.X) : 0
        };
        // A swing can commit the instant a rider crosses into melee range.
        // The visible gauntlet must be on the hitbox side from that frame on.
        bool instant = _preferences.ReducedMotion || enemy is RaiderEnemy { Swinging:true };
        float duration = enemy switch
        {
            CombatDroneEnemy { IsGuardian:true } or BiomeMob { Species.Role: MobRole.Heavy } => .24f,
            RaiderEnemy => .17f,
            _ => .19f
        };
        turn.Advance(direction,dt,duration,instant);
    }

    private void PoseEnemy(EnemyBase enemy, Node3D model, Decal contact, FacingTurn facing, Vector2 push, float fall)
    {
        float down = Mathf.Abs(fall);
        bool walker = enemy is RaiderEnemy;
        float size = enemy is CombatDroneEnemy { IsGuardian:true } ? enemy.Scale.Y : 1;
        float angle = -push.X*.24f*(1-down);
        float compress = push.Length()*.075f;
        if (!_preferences.ReducedMotion)
        {
            if (enemy is RaiderEnemy raider && model is PatrolRig patrol)
                angle += facing.Side*(.12f*patrol.Windup-.185f*raider.Strike);
            if (enemy is DroneEnemy or CombatDroneEnemy)
            {
                float bank = Mathf.Clamp(enemy.Velocity.X/128,-1,1);
                float idle = Mathf.Sin(_time*3.2f+enemy.MotionPhase);
                angle += (.036f*idle-.17f*bank)*(enemy.Telegraphing ? .37f : 1);
            }
            if (enemy is BombBot bot)
                angle -= .13f*Mathf.Clamp(bot.Velocity.X/65,-1,1);
        }

        // Tilt the whole stance before yaw, including during a reversal.
        // Raiders pivot at their boots; shells and wheels pivot at the hub.
        var (foot,floorNormal,height) = enemy.GroundContact();
        var normal = Point(floorNormal);
        var slope = new Basis(new Vector3(normal.Y,-normal.X,0),normal,Vector3.Back);
        var turn = slope*new Basis(Vector3.Back,angle-(walker ? 1.49f : .48f)*fall);
        var roll = new Basis(Vector3.Right,walker ? .1f*down : 1.19f*down);
        // Scouts and gunners aim out of the broad face between the two pods.
        // Keep both charge lamps in view as they swivel across the route.
        var yaw = enemy switch
        {
            BombBot or CombatDroneEnemy { IsGuardian:true } => new Basis(Vector3.Up,.2f*facing.Side),
            DroneEnemy or CombatDroneEnemy => new Basis(Vector3.Up,.4f*facing.Side),
            _ => facing.Yaw(.25f)
        };
        var basis = turn*roll*new Basis(Vector3.Up,push.X*.11f)*yaw
            *Basis.FromScale(new Vector3(1,1-compress,1)*size);
        var offset = new Vector3(push.X*3.5f,-push.Y*3.1f,0)*(1-down);
        if (walker)
        {
            if (enemy.IsOnFloor()) offset = slope.X*offset.X;
            offset -= slope.X*(13*basis.Y.Dot(slope.X)*down);
        }
        if (down>0)
        {
            float bottom = LowestPoint(model,new Transform3D(basis,offset),normal);
            if (float.IsFinite(bottom)) offset += normal*((-height-bottom)*Mathf.SmoothStep(0,.22f,down));
        }
        model.Transform = new(basis,Point(foot,model.Position.Z)+normal*height+offset);
        contact.Position = Point(foot)+PlaceholderModels.ContactOffset;
    }

    // Only sample a falling enemy. Use the current boots, arm and shell
    // bounds so different silhouettes settle against the same floor plane.
    private static float LowestPoint(Node3D root, Transform3D pose, Vector3 normal)
    {
        float bottom = float.PositiveInfinity;
        for (int i=0;i<root.GetChildCount();i++)
        {
            if (root.GetChild(i) is not Node3D part || part.TopLevel || !part.Visible) continue;
            var local = pose*part.Transform;
            if (part is MeshInstance3D mesh)
            {
                var bounds = mesh.GetAabb();
                var axis = normal*local.Basis;
                float low = normal.Dot(local*bounds.GetCenter())-.5f*axis.Abs().Dot(bounds.Size);
                bottom = Mathf.Min(bottom,low);
            }
            else if (part.GetChildCount()>0) bottom = Mathf.Min(bottom,LowestPoint(part,local,normal));
        }
        return bottom;
    }
}
