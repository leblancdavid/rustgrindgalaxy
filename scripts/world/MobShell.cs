using Godot;
using System.Collections.Generic;

public enum MobJoint { Frame, Sensor, Left, Right, Barrel, Rotor, Tail, Shield, Crown }

// Parts and hardware share the same rest coordinates. Rotate around an authored
// hinge in that space so the fittings never drift from the underlying hull.
internal partial class MobShell : Node3D
{
    private readonly Dictionary<MobJoint,Node3D> _joints = new();
    internal MeshInstance3D Optic { get; set; }
    private float _stride, _spin, _lastCharge, _kick, _aim, _brightness, _lensPitch;

    internal Node3D Joint(MobJoint key)
    {
        if (key==MobJoint.Frame) return this;
        if (_joints.TryGetValue(key,out var existing)) return existing;
        var node = new Node3D { Name = key.ToString() };
        AddChild(node);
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
        float motion = Mathf.Clamp(Mathf.Abs(speed)/70,0,1)*(reduced ? .4f : 1);
        float brightness = dim ? 0 : charge;
        if (_brightness!=brightness) Optic.SetInstanceShaderParameter("windup",_brightness=brightness);
        _stride = Mathf.PosMod(_stride+speed*dt*.31f,Mathf.Tau);
        _kick *= Mathf.Exp(-18*dt);
        if (_lastCharge>.85f && !mob.Telegraphing && mob.Recoil<=0) _kick=1;
        _lastCharge = charge;
        var look = mob.Telegraphing && mob.AttackPath!=Vector2.Zero ? mob.AttackPath : target-mob.GlobalPosition;
        float pitch = Mathf.Atan2(-look.Y,Mathf.Max(20,Mathf.Abs(look.X)));
        _aim = Mathf.Lerp(_aim,Mathf.Clamp(pitch,-.65f,.65f),1-Mathf.Exp(-10*dt));
        if (Mathf.Abs(_aim-_lensPitch)>.02f) Optic.SetInstanceShaderParameter("pitch",_lensPitch=_aim);
        float bank = mob.IsFlyer ? .04f*Mathf.Sin(cycle)-.00045f*speed : 0;
        Rotation = new(0,0,bank-.065f*charge+.08f*_kick);
        Scale = Vector3.One*mob.Species.Size;
        Position = new(-1.6f*charge-1.4f*_kick,mob.IsFlyer ? .65f*Mathf.Sin(cycle) : 0,0);
        Pose(MobJoint.Sensor,new(1,2),_aim*.31f-bank,charge*1.3f-_kick,-.55f*charge);
        switch (mob.Species.Body)
        {
            case MobBody.Cannon or MobBody.SiegeWalker:
                Pose(MobJoint.Barrel,new(1,7),_aim*.4f+.17f*charge+.15f*_kick,-2*_kick,-2.4f*_kick);
                if (mob.Species.Body == MobBody.SiegeWalker)
                {
                    float brace = Mathf.Max(charge,_kick);
                    float walk = Mathf.Clamp(motion*2.6f,0,1);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float lift = Mathf.Max(0,s*Mathf.Cos(_stride))*walk;
                        Pose(s<0 ? MobJoint.Left : MobJoint.Right,new(s*10,-3),
                            -.13f*lift,s*(Mathf.Sin(_stride)*walk*3+brace*2),lift*2.6f);
                    }
                }
                break;
            case MobBody.Rotor:
                _spin = Mathf.PosMod(_spin+dt*(reduced ? 1 : 3+charge*9),Mathf.Tau);
                Pose(MobJoint.Rotor,default,_spin);
                break;
            case MobBody.Tread:
                Pose(MobJoint.Shield,new(13,-4),-.16f*charge,1.8f*charge, .36f*motion*Mathf.Sin(_stride*2));
                break;
            case MobBody.Serpent or MobBody.Bell:
                Pose(MobJoint.Tail,mob.Species.Body==MobBody.Bell ? default : new(1,6),
                    .19f*Mathf.Sin(cycle)-.24f*charge);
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
                            float beat = mob.Species.Body switch {
                                MobBody.Moth => .32f*Mathf.Sin(cycle*3.4f),
                                MobBody.Ray => .19f*Mathf.Sin(cycle*1.2f),
                                _ => .1f*Mathf.Sin(cycle*2)
                            };
                            Pose(side,new(-2,s*3),s*(beat*(1-charge)+.33f*charge));
                            break;
                        case MobBody.Crab or MobBody.Beast or MobBody.Beetle:
                            float step = s*Mathf.Sin(_stride);
                            Pose(side,new(s*(mob.Species.Body==MobBody.Crab ? 11 : 8),-4),
                                step*.35f*motion+s*.18f*charge,0,Mathf.Max(0,s*Mathf.Cos(_stride))*2.4f*motion);
                            break;
                        case MobBody.Carrier:
                            Pose(side,new(s*15,4),.0015f*speed+s*.22f*charge,0,.5f*s*Mathf.Sin(cycle));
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
