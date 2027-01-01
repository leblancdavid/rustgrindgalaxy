using Godot;
using System.Collections.Generic;

public enum MobJoint
{
    Frame, Sensor, Left, Right, Barrel, Rotor, Tail, Shield, Crown,
    PortFan, StarboardFan, LeftClaw, RightClaw, TailTip, RearWheel, DriveWheel, FrontWheel
}

// Parts and hardware share the same rest coordinates. Rotate around an authored
// hinge in that space so the fittings never drift from the underlying hull.
internal partial class MobShell : Node3D
{
    private readonly Dictionary<MobJoint,Node3D> _joints = new();
    internal MeshInstance3D Optic { get; set; }
    internal MeshInstance3D SniperBarrel { get; set; }
    private float _spin, _lastCharge, _kick, _aim, _brightness, _lensPitch;
    private float _bank, _brace, _climb, _speed, _thrust, _surge;
    private GroundStride _walk;
    internal bool Footfall => _walk.Footfall;

    // One drive revolution advances eight links. Use the same signed travel
    // as the wheels, including knockback, pauses and changes of direction.
    internal static readonly float LinkPitch = (MobShapes.Axle(1).X-MobShapes.Axle(-1).X)/5;
    private MeshInstance3D _track;
    private float _lastStep = -1;

    internal void FitTrack(MeshInstance3D frame)
    {
        _track = frame;
        // The unposed links are all at the origin. Include the full loop in culling.
        var axle = MobShapes.Axle(0);
        var half = new Vector3(LinkPitch*2.5f+6,6,11);
        frame.CustomAabb = frame.GetAabb().Merge(new Aabb(new Vector3(axle.X,axle.Y,0)-half,2*half));
        MoveTrack(0);
    }

    private void MoveTrack(float angle)
    {
        float step = Mathf.PosMod(angle*8/Mathf.Tau,1);
        if (_lastStep==step) return;
        var axle = MobShapes.Axle(0);
        _track.SetInstanceShaderParameter("tread",new Vector4(axle.X,axle.Y,LinkPitch,step));
        _lastStep = step;
    }

    internal Vector3 Muzzle(MobBody body, Vector2 direction)
    {
        // The rifle spans the centerline. Its rolled lip is the top of
        // the unit mesh, even when the sensor is pitched or recoiling.
        if (SniperBarrel != null) return SniperBarrel.ToGlobal(Vector3.Up*.5f);
        // Each weapon has a matching port on the opposite flank. Follow the
        // one facing the play camera after the shell turns through depth.
        float side = GlobalBasis.Z.Z<0 ? -1 : 1;
        var eye = Optic.Position;
        return body switch
        {
            MobBody.SiegeWalker => _joints[MobJoint.Barrel].ToGlobal(new(13,25,6*side)),
            MobBody.Cannon => _joints[MobJoint.Barrel].ToGlobal(new(13,21,5*side)),
            MobBody.Bloom or MobBody.Fungus => _joints[MobJoint.Crown].ToGlobal(new(3,10,6*side)),
            MobBody.Bell when direction.Y>.45f => _joints[MobJoint.TailTip].ToGlobal(new(0,-13,4*side)),
            MobBody.Tread => _joints[MobJoint.Shield].ToGlobal(new(15,1,8*side)),
            _ => _joints[MobJoint.Sensor].ToGlobal(new(eye.X,eye.Y,eye.Z*side))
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

    private void Pose(MobJoint key, Vector2 hinge, float angle, float dx=0, float dy=0, float fold=0)
    {
        var p = new Vector3(hinge.X,hinge.Y,0);
        var turn = new Basis(Vector3.Back,angle);
        if (fold!=0) turn *= new Basis(Vector3.Right,fold);
        _joints[key].Transform = new(turn,p-turn*p+new Vector3(dx,dy,0));
    }

    internal void Animate(BiomeMob mob, Vector2 target, float clock, float dt, bool reduced, bool dim=false,
        Vector2 push=default, float fall=0)
    {
        var species = mob.Species;
        var body = species.Body;
        float size = species.Size;
        float cue = mob.Charge;
        // Ease the mechanical load off after release. The lens and warning
        // geometry still follow the attack timer exactly, even on interruption.
        _brace = Mathf.Lerp(_brace,cue,1-Mathf.Exp(-18*dt));
        float brace = reduced ? cue : _brace;
        float charge = Mathf.Max(cue,brace);
        float cycle = reduced ? 0 : clock*(5.3f+.84f*Mathf.Sin(mob.MotionPhase))/Mathf.Sqrt(size)+mob.MotionPhase;
        float speed = Mathf.Clamp(mob.Velocity.X*mob.Facing/size,-230,230);
        float rate = body switch { MobBody.Crab => .41f, MobBody.SiegeWalker => .21f,
            MobBody.Beetle => .35f, MobBody.Tread => Mathf.Tau/(8*LinkPitch), _ => .28f };
        // The rail pose already follows the bank. Keep claws on the board
        // instead of treating every climb and descent as a free jump.
        float pace = mob.IsFlyer || mob.Grinding ? 0 : _walk.Advance(mob,mob.Facing,size,rate,58,dt);
        float stride = _walk.Phase;
        float tuck = reduced ? 0 : _walk.Air;
        float land = reduced ? 0 : _walk.Land;
        float motion = reduced ? 0 : pace*(1-tuck)*(1-Mathf.Abs(fall))*(1-brace);
        bool rushing = species.Attack is MobAttack.Ram or MobAttack.RushShot or MobAttack.Dive;
        _surge = reduced ? 0 : Mathf.Lerp(_surge,mob.Lunging ? 1 : 0,1-Mathf.Exp(-24*dt));
        float surge = rushing ? _surge : 0;
        float idle = reduced ? 0 : (1-motion)*(1-tuck)*(1-charge)*(1-_surge);
        float breathe = idle*Mathf.Sin(.59f*cycle+.48f*Mathf.Sin(cycle*.31f));
        float scan = idle*Mathf.SmoothStep(.44f,.96f,Mathf.Sin(cycle*.46f))*Mathf.Sin(cycle*.81f);
        float brightness = dim ? 0 : cue;
        if (_brightness!=brightness) Optic.SetInstanceShaderParameter("windup",_brightness=brightness);
        _kick = reduced ? 0 : _kick*Mathf.Exp(-18*dt);
        if (!reduced && _lastCharge>.85f && !mob.Telegraphing && mob.Recoil<=0) _kick=1;
        _lastCharge = cue;
        var look = mob.Telegraphing && mob.AttackPath!=Vector2.Zero ? mob.AttackPath : target-mob.GlobalPosition;
        float pitch = Mathf.Atan2(-look.Y,Mathf.Max(20,Mathf.Abs(look.X)));
        _aim = Mathf.Lerp(_aim,Mathf.Clamp(pitch+.31f*scan,-.65f,.65f),1-Mathf.Exp(-10*dt));
        if (Mathf.Abs(_aim-_lensPitch)>.02f) Optic.SetInstanceShaderParameter("pitch",_lensPitch=_aim);
        _speed = Mathf.Lerp(_speed,speed,1-Mathf.Exp(-6*dt));
        _thrust = Mathf.Lerp(_thrust,Mathf.Clamp((speed-_speed)/82,-1,1),1-Mathf.Exp(-13*dt));
        _climb = Mathf.Lerp(_climb,Mathf.Clamp(-mob.Velocity.Y/127,-1,1),1-Mathf.Exp(-9*dt));
        _bank = Mathf.Lerp(_bank,-speed*.00083f-.14f*_thrust,1-Mathf.Exp(-7*dt));
        float bank = mob.IsFlyer && !reduced ? .045f*breathe+_bank+.24f*_climb : 0;
        if (mob.RailPatrol && mob.IsFlyer && !reduced)
            bank += .23f*_climb-.14f*_thrust+surge*.32f*_aim;
        float walkBob = !reduced && body is MobBody.Beast or MobBody.Crab or MobBody.Beetle or MobBody.SiegeWalker
            ? .82f*motion*Mathf.Cos(2*stride)*size : 0;
        bool leaping = species.Attack is MobAttack.Pounce or MobAttack.Stomp or MobAttack.Backflip;
        float load = (leaping ? 2.35f : rushing ? 1.52f : .78f)*brace*(1+.24f*mob.Stance);
        // Heavy guns lift, diving hulls tip forward, and spread weapons
        // sweep across the sight line before the emitters spring open.
        float wind = (species.Attack switch
        {
            MobAttack.Mortar or MobAttack.Backflip => .21f,
            MobAttack.Rain or MobAttack.Dive => -.22f,
            MobAttack.Fan or MobAttack.Fork or MobAttack.Sweep => .16f*(2*charge-1),
            MobAttack.Pulse or MobAttack.Nova => -.11f*Mathf.Sin(charge*Mathf.Pi),
            MobAttack.Snipe or MobAttack.Mark => .14f*_aim,
            _ => leaping ? .15f : rushing ? -.16f : -.068f
        })*brace;
        float kick = _kick*(rushing || leaping ? .52f : 1);
        float rise = reduced ? 0 : _walk.Rise;
        float spin = reduced ? 0 : mob.BackflipTurn*Mathf.Tau;
        float hit = push.X*mob.Facing;
        float recover = reduced ? 0 : Mathf.SmoothStep(.77f,1,mob.Recovery);
        float strideLean = !reduced && !mob.IsFlyer ? -.074f*_thrust-.047f*motion : 0;
        float twist = reduced ? 0 : mob.Stance*(.19f*brace-.18f*kick-.11f*tuck);
        Rotation = new(.06f*scan+.53f*twist,.12f*scan-.08f*hit+twist,
            bank+wind+.14f*kick+strideLean+spin+.31f*rise-.16f*land-.12f*surge+.042f*recover);
        Scale = Vector3.One*size;
        float heave = mob.IsFlyer ? 1.18f*breathe+.57f*scan : walkBob+.28f*breathe;
        float sink = load+2.26f*land-.85f*kick;
        if (mob.Grinding && !reduced)
        {
            float crouch = Mathf.Max(charge,mob.Transferring ? .57f : 0);
            Scale = new Vector3(1+.08f*crouch,1-.2f*crouch,1)*size;
            sink += 1.64f*crouch;
        }
        Position = new Vector3(-1.6f*brace-2.3f*kick+.92f*surge,reduced ? 0 : heave/size-sink,0)*size;
        Pose(MobJoint.Sensor,new(1,2),_aim*.36f-bank-.18f*hit-.14f*rise,
            charge*1.3f-kick+.74f*scan-.81f*hit,-.55f*charge+.38f*breathe+.48f*land);
        switch (body)
        {
            case MobBody.Cannon or MobBody.SiegeWalker:
                Pose(MobJoint.Barrel,new(1,7),_aim*.4f+.24f*charge+.15f*_kick+.05f*breathe-.12f*hit,
                    -2.6f*_kick-.68f*brace,-2.8f*_kick+.52f*breathe);
                if (body == MobBody.SiegeWalker)
                {
                    float stance = Mathf.Max(brace,_kick);
                    float walk = Mathf.Clamp(motion*2.6f,0,1);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float lift = Mathf.Max(0,s*Mathf.Cos(stride))*walk;
                        Pose(s<0 ? MobJoint.Left : MobJoint.Right,new(s*10,-3),
                             -.13f*lift+.26f*s*tuck,s*(Mathf.Sin(stride)*walk*3+stance*2+land),
                             lift*2.6f-walkBob/size+sink+2*tuck);
                    }
                }
                break;
            case MobBody.Rotor:
                _spin = reduced ? 0 : Mathf.PosMod(_spin+dt*(4+charge*10+3*_climb+7*surge),Mathf.Tau);
                Pose(MobJoint.Rotor,default,_spin);
                break;
            case MobBody.Tread:
                MoveTrack(reduced ? 0 : stride);
                for (int j=-1;j<=1;j++)
                    Pose(MobShapes.Wheel(j),MobShapes.Axle(j),reduced ? 0 : -stride);
                Pose(MobJoint.Shield,new(13,-4),-.21f*charge+.23f*tuck-.17f*land+.076f*breathe,
                    1.8f*charge+1.3f*surge-1.56f*hit,.36f*motion*Mathf.Sin(stride*2)+.57f*scan+sink*.6f);
                break;
            case MobBody.Serpent or MobBody.Bell:
                bool bell = body==MobBody.Bell;
                Pose(MobJoint.Tail,bell ? default : MobShapes.SerpentSegment(1),
                    .22f*Mathf.Sin(cycle)-.29f*charge-.8f*bank+.23f*hit);
                float sweep = (reduced ? 0 : .28f*Mathf.Sin(cycle-1.27f)-.31f*_climb)+.16f*charge+.27f*kick;
                Pose(MobJoint.TailTip,bell ? new(0,-8) : MobShapes.SerpentSegment(2),bell ? sweep*.32f : sweep);
                break;
            case MobBody.Carrier:
                _spin = reduced ? 0 : Mathf.PosMod(_spin+dt*(4.5f+charge*5+2.4f*_climb),Mathf.Tau);
                for (int s=-1;s<=1;s+=2)
                {
                    var hub = new Vector2(s*15,4);
                    Pose(s<0 ? MobJoint.Left : MobJoint.Right,hub,-1.8f*bank+s*(.28f*brace-.22f*kick),
                        s*brace,.78f*s*Mathf.Sin(cycle)+1.5f*kick);
                    Pose(s<0 ? MobJoint.PortFan : MobJoint.StarboardFan,hub,s*_spin);
                }
                break;
            case MobBody.Bloom or MobBody.Fungus:
                Pose(MobJoint.Crown,new(0,1),.1f*breathe+.16f*scan-.18f*hit+.12f*brace,
                    -brace+.66f*breathe,-2*charge+2.12f*_kick+.61f*breathe);
                break;
            default:
                for (int s=-1;s<=1;s+=2)
                {
                    var side = s<0 ? MobJoint.Left : MobJoint.Right;
                    switch (body)
                    {
                        case MobBody.Wing or MobBody.Moth or MobBody.Ray:
                            var (wingRate,arc) = body switch {
                                MobBody.Moth => (3.4f,.32f),
                                MobBody.Ray => (1.2f,.19f),
                                _ => (2f,.1f)
                            };
                            // A short downstroke followed by a longer glide.
                            float phase = cycle*wingRate;
                            float beat = arc*Mathf.Sin(phase-.31f*Mathf.Sin(phase))*(1-brace)
                                *(reduced ? 0 : 1+.48f*_climb-.64f*surge);
                            // Cup both membranes toward the same side on the
                            // downstroke. The rigid interceptor wings stay level.
                            float fold = reduced || body==MobBody.Wing ? 0 :
                                s*arc*(1-brace)*(1.14f*Mathf.Cos(phase)-.38f);
                            Pose(side,new(-2,s*3),s*(beat+.33f*brace-.24f*surge+.15f*kick)-bank*.56f,
                                -3*Mathf.Abs(beat)-2*surge,beat*2,fold);
                            break;
                        case MobBody.Crab or MobBody.Beast or MobBody.Beetle:
                            float step = s*Mathf.Sin(stride);
                            float strideArc = body switch { MobBody.Crab => .22f, MobBody.Beetle => .31f, _ => .46f };
                            float spread = s*(.18f*brace+.27f*land+.52f*tuck+.41f*Mathf.Abs(fall));
                            Pose(side,new(s*(body==MobBody.Crab ? 11 : 8),-4),
                                step*strideArc*motion+spread-.36f*rise-.37f*hit,
                                (body==MobBody.Crab ? step*2.2f*motion : 0)+s*land,
                                Mathf.Max(0,s*Mathf.Cos(stride))*2.7f*motion-walkBob/size+sink+tuck*(2+s*rise));
                            if (body==MobBody.Crab)
                            {
                                float open = (reduced ? 0 : .1f*Mathf.Sin(cycle+s))+.22f*scan+.18f*tuck-.24f*land;
                                Pose(s<0 ? MobJoint.LeftClaw : MobJoint.RightClaw,new(s*15,3),
                                    -s*(open+.35f*charge-.24f*_kick));
                            }
                            break;
                        case MobBody.Sentry:
                            Pose(side,new(0,s*8),s*(.06f*scan+.12f*kick),s*scan,
                                s*(charge*2+.55f*breathe-1.28f*kick));
                            break;
                        case MobBody.Crystal or MobBody.Mask or MobBody.Idol:
                            float fan = body switch { MobBody.Mask => .33f, MobBody.Idol => .19f, _ => .26f };
                            Pose(side,new(s*10,-2),-s*(.09f*Mathf.Sin(cycle)+fan*charge-.22f*kick+.16f*surge),
                                s*(charge+.47f*breathe),charge+s*.85f*scan+1.2f*kick);
                            break;
                    }
                }
                break;
        }
    }
}
