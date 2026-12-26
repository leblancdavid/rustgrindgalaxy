using Godot;
using System.Collections.Generic;

public enum MobJoint
{
    Frame, Sensor, Left, Right, Barrel, Rotor, Tail, Shield, Crown,
    PortFan, StarboardFan, LeftClaw, RightClaw, TailTip
}

// Parts and hardware share the same rest coordinates. Rotate around an authored
// hinge in that space so the fittings never drift from the underlying hull.
internal partial class MobShell : Node3D
{
    private readonly Dictionary<MobJoint,Node3D> _joints = new();
    internal MeshInstance3D Optic { get; set; }
    private float _spin, _lastCharge, _kick, _aim, _brightness, _lensPitch;
    private float _bank, _brace;
    private GroundStride _walk;

    internal Vector3 Muzzle(MobBody body, Vector2 direction)
    {
        return body switch
        {
            MobBody.SiegeWalker => _joints[MobJoint.Barrel].ToGlobal(new(13,25,6)),
            MobBody.Cannon => _joints[MobJoint.Barrel].ToGlobal(new(13,21,5)),
            MobBody.Bloom or MobBody.Fungus => _joints[MobJoint.Crown].ToGlobal(new(3,10,6)),
            MobBody.Bell when direction.Y>.45f => _joints[MobJoint.TailTip].ToGlobal(new(0,-13,4)),
            MobBody.Tread => _joints[MobJoint.Shield].ToGlobal(new(15,1,8)),
            _ => Optic.GlobalPosition
        };
    }

    internal void Fire() => _kick = 1;

    internal Node3D Joint(MobJoint key)
    {
        if (key==MobJoint.Frame) return this;
        if (_joints.TryGetValue(key,out var existing)) return existing;
        var node = new Node3D { Name = key.ToString() };
        // Children's rest coordinates use the same model space, so the hub
        // follows the tilting engine and the last segments follow the tail.
        var parent = key switch
        {
            MobJoint.PortFan => MobJoint.Left, MobJoint.StarboardFan => MobJoint.Right,
            MobJoint.TailTip => MobJoint.Tail, _ => MobJoint.Frame
        };
        Joint(parent).AddChild(node);
        _joints.Add(key,node);
        return node;
    }

    private void Pose(MobJoint key, Vector2 hinge, float angle, float dx=0, float dy=0)
    {
        var p = new Vector3(hinge.X,hinge.Y,0);
        var turn = new Basis(Vector3.Back,angle);
        _joints[key].Transform = new(turn,p-turn*p+new Vector3(dx,dy,0));
    }

    internal void Animate(BiomeMob mob, Vector2 target, float clock, float dt, bool reduced, bool dim=false)
    {
        float charge = mob.Charge;
        float cycle = reduced ? 0 : clock*6+mob.GetInstanceId()%29;
        float speed = Mathf.Clamp(mob.Velocity.X*mob.Facing/mob.Species.Size,-230,230);
        float pace = _walk.Advance(mob.GlobalPosition.X,mob.Facing,mob.Species.Size,.31f,58,dt);
        float stride = _walk.Phase;
        float motion = pace*(reduced ? .4f : 1);
        float brightness = dim ? 0 : charge;
        if (_brightness!=brightness) Optic.SetInstanceShaderParameter("windup",_brightness=brightness);
        _kick = reduced ? 0 : _kick*Mathf.Exp(-18*dt);
        if (!reduced && _lastCharge>.85f && !mob.Telegraphing && mob.Recoil<=0) _kick=1;
        _lastCharge = charge;
        var look = mob.Telegraphing && mob.AttackPath!=Vector2.Zero ? mob.AttackPath : target-mob.GlobalPosition;
        float pitch = Mathf.Atan2(-look.Y,Mathf.Max(20,Mathf.Abs(look.X)));
        _aim = Mathf.Lerp(_aim,Mathf.Clamp(pitch,-.65f,.65f),1-Mathf.Exp(-10*dt));
        if (Mathf.Abs(_aim-_lensPitch)>.02f) Optic.SetInstanceShaderParameter("pitch",_lensPitch=_aim);
        _brace = Mathf.Lerp(_brace,charge,1-Mathf.Exp(-18*dt));
        _bank = Mathf.Lerp(_bank,-speed*.00074f,1-Mathf.Exp(-7*dt));
        float bank = mob.IsFlyer && !reduced ? .047f*Mathf.Sin(cycle)+_bank : 0;
        float walkBob = !reduced && mob.Species.Body is MobBody.Beast or MobBody.Crab or MobBody.Beetle or MobBody.SiegeWalker
            ? .69f*motion*Mathf.Cos(2*stride) : 0;
        float brace = reduced ? charge : _brace;
        Rotation = new(0,0,bank-.069f*brace+.12f*_kick);
        Scale = Vector3.One*mob.Species.Size;
        float heave = mob.IsFlyer ? .96f*Mathf.Sin(cycle-.63f) : walkBob;
        Position = new(-1.6f*brace-2.3f*_kick,reduced ? 0 : heave-.82f*brace+.71f*_kick,0);
        Pose(MobJoint.Sensor,new(1,2),_aim*.31f-bank,charge*1.3f-_kick,-.55f*charge);
        switch (mob.Species.Body)
        {
            case MobBody.Cannon or MobBody.SiegeWalker:
                Pose(MobJoint.Barrel,new(1,7),_aim*.4f+.17f*charge+.15f*_kick,-2*_kick,-2.4f*_kick);
                if (mob.Species.Body == MobBody.SiegeWalker)
                {
                    float stance = Mathf.Max(brace,_kick);
                    float walk = Mathf.Clamp(motion*2.6f,0,1);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float lift = Mathf.Max(0,s*Mathf.Cos(stride))*walk;
                        Pose(s<0 ? MobJoint.Left : MobJoint.Right,new(s*10,-3),
                             -.13f*lift,s*(Mathf.Sin(stride)*walk*3+stance*2),lift*2.6f-walkBob/mob.Species.Size);
                    }
                }
                break;
            case MobBody.Rotor:
                _spin = Mathf.PosMod(_spin+dt*(reduced ? 1 : 3+charge*9),Mathf.Tau);
                Pose(MobJoint.Rotor,default,_spin);
                break;
            case MobBody.Tread:
                Pose(MobJoint.Shield,new(13,-4),-.16f*charge,1.8f*charge, .36f*motion*Mathf.Sin(stride*2));
                break;
            case MobBody.Serpent or MobBody.Bell:
                bool bell = mob.Species.Body==MobBody.Bell;
                Pose(MobJoint.Tail,bell ? default : MobShapes.SerpentSegment(1),.19f*Mathf.Sin(cycle)-.24f*charge);
                float sweep = (reduced ? 0 : .21f*Mathf.Sin(cycle-1.27f))+.12f*charge;
                Pose(MobJoint.TailTip,bell ? new(0,-8) : MobShapes.SerpentSegment(2),bell ? sweep*.32f : sweep);
                break;
            case MobBody.Carrier:
                if (!reduced) _spin = Mathf.PosMod(_spin+dt*(4.5f+charge*5),Mathf.Tau);
                for (int s=-1;s<=1;s+=2)
                {
                    var hub = new Vector2(s*15,4);
                    Pose(s<0 ? MobJoint.Left : MobJoint.Right,hub,-1.8f*bank+s*.22f*brace,0,.72f*s*Mathf.Sin(cycle));
                    Pose(s<0 ? MobJoint.PortFan : MobJoint.StarboardFan,hub,s*_spin);
                }
                break;
            case MobBody.Bloom or MobBody.Fungus:
                Pose(MobJoint.Crown,new(0,1),.07f*Mathf.Sin(cycle*.6f),0,-2*charge+1.7f*_kick);
                break;
            default:
                for (int s=-1;s<=1;s+=2)
                {
                    var side = s<0 ? MobJoint.Left : MobJoint.Right;
                    switch (mob.Species.Body)
                    {
                        case MobBody.Wing or MobBody.Moth or MobBody.Ray:
                            var (rate,arc) = mob.Species.Body switch {
                                MobBody.Moth => (3.4f,.32f),
                                MobBody.Ray => (1.2f,.19f),
                                _ => (2f,.1f)
                            };
                            // A short downstroke followed by a longer glide.
                            float phase = cycle*rate;
                            float beat = arc*Mathf.Sin(phase-.31f*Mathf.Sin(phase))*(1-brace);
                            Pose(side,new(-2,s*3),s*(beat+.33f*brace),-3*Mathf.Abs(beat),beat*2);
                            break;
                        case MobBody.Crab or MobBody.Beast or MobBody.Beetle:
                            float step = s*Mathf.Sin(stride);
                            Pose(side,new(s*(mob.Species.Body==MobBody.Crab ? 11 : 8),-4),
                                 step*.35f*motion+s*.18f*brace,0,Mathf.Max(0,s*Mathf.Cos(stride))*2.4f*motion-walkBob/mob.Species.Size);
                            if (mob.Species.Body==MobBody.Crab)
                            {
                                float open = reduced ? 0 : .075f*Mathf.Sin(cycle+s);
                                Pose(s<0 ? MobJoint.LeftClaw : MobJoint.RightClaw,new(s*15,3),
                                    -s*(open+.35f*charge-.24f*_kick));
                            }
                            break;
                        case MobBody.Sentry:
                            Pose(side,new(0,s*8),0,0,s*(charge*2+.25f*Mathf.Sin(cycle)));
                            break;
                        case MobBody.Crystal or MobBody.Mask or MobBody.Idol:
                            Pose(side,new(s*10,-2),-s*(.07f*Mathf.Sin(cycle)+.26f*charge),s*charge,charge);
                            break;
                    }
                }
                break;
        }
    }
}
