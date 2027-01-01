using Godot;
using System;

internal enum MobShape
{
    Block, Orb, Dome, Pod, Horn, Cylinder, Shard, Cowl, Muzzle, Helmet, Chest, Bracer, Shoulder, Lens, Crest,
    MothWing, RayFin, Petal, Bell, Cap, Stalk, Jacket
}
internal enum SensorHousing { Visor, Scanner, Rangefinder, Hunter, Flight, Relic, Organic }

// Part positions are in joint rest space with positive Y up. The hidden
// preview uses the envelopes; collision and hurt areas stay on BiomeMob.
internal static class MobShapes
{
    internal static Vector2 Axle(int index) => new(index*8-2,-7);
    internal static MobJoint Wheel(int index) =>
        index<0 ? MobJoint.RearWheel : index>0 ? MobJoint.FrontWheel : MobJoint.DriveWheel;

    // The optic and the moving plates around it must agree on the opening.
    internal static SensorHousing Housing(MobBody body) => body switch
    {
        MobBody.Sentry => SensorHousing.Scanner,
        MobBody.Cannon or MobBody.SiegeWalker or MobBody.Carrier => SensorHousing.Rangefinder,
        MobBody.Crab or MobBody.Beast or MobBody.Beetle => SensorHousing.Hunter,
        MobBody.Wing or MobBody.Moth or MobBody.Ray or MobBody.Rotor => SensorHousing.Flight,
        MobBody.Mask or MobBody.Crystal or MobBody.Idol => SensorHousing.Relic,
        MobBody.Bloom or MobBody.Fungus or MobBody.Bell or MobBody.Serpent => SensorHousing.Organic,
        _ => SensorHousing.Visor
    };

    internal static Vector2 SerpentSegment(int i) => new(8-i*7,Mathf.Sin(i*1.65f)*6);
    internal static MobJoint SerpentJoint(int i) => i>=3 ? MobJoint.TailTip : i==2 ? MobJoint.Tail : MobJoint.Frame;

    internal static void Build(MobSpecies species, Action<Vector3, Vector3, MobCoat, float, MobShape> emit,
        Action<MobJoint> joint = null)
    {
        const MobCoat shell = MobCoat.Primary, inset = MobCoat.Secondary, tip = MobCoat.Trim,
            dark = MobCoat.Seal, accent = MobCoat.Accent;
        void Part(float x, float y, float z, float w, float h, float d, MobCoat coat, float angle = 0,
            MobShape shape = MobShape.Block) => emit(new(x,y,z), new(w,h,d), coat, angle, shape);
        void Muzzle(float x,float y,float z,float diameter,float tilt,MobCoat color)
        {
            Part(x,y,z,diameter,6,diameter,color,tilt,MobShape.Muzzle);
            // Dark bore inside the rolled mouth of the barrel.
            Part(x-Mathf.Sin(tilt),y+Mathf.Cos(tilt),z,diameter*.66f,.8f,diameter*.66f,dark,tilt,MobShape.Cylinder);
        }

        switch (species.Body)
        {
            case MobBody.SiegeWalker:
                Part(0,2,0,26,12,17,shell,shape:MobShape.Cowl);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*10,-5,0,6,12,14,dark,s*.4f);
                    Part(s*12,-10,0,10,4,16,tip,shape:MobShape.Cowl);
                    joint?.Invoke(MobJoint.Barrel);
                    Part(5,15,s*5,8,24,8,shell,-.72f,MobShape.Jacket);
                    Muzzle(12,23,s*5,10,-.72f,inset);
                }
                break;
            case MobBody.Carrier:
                Part(0,0,0,34,16,17,shell,0,MobShape.Chest);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*15,4,0,14,13,19,inset,0,MobShape.Orb);
                    Part(s*16,9,0,18,4,20,tip,s*.12f,MobShape.Cowl);
                    Part(s*15,-2,0,9,3,10,MobCoat.Thruster,0,MobShape.Cylinder);
                }
                joint?.Invoke(MobJoint.Frame);
                for (int i = -1; i <= 1; i++) Part(i*6,-8,0,5.7f,12,10,accent,Mathf.Pi,MobShape.Jacket);
                break;
            case MobBody.Cannon:
                Part(0,-8,0,28,7,16,dark,shape:MobShape.Cowl);
                Part(-3,0,0,22,18,16,shell,0,MobShape.Orb);
                joint?.Invoke(MobJoint.Barrel);
                Part(5,9,0,11,21,11,inset,-.67f,MobShape.Jacket);
                Muzzle(11,17,0,14,-.67f,shell);
                break;
            case MobBody.Rotor:
                Part(0,0,0,18,18,15,inset,0,MobShape.Orb);
                joint?.Invoke(MobJoint.Rotor);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.Tau / 3;
                    Part(12*Mathf.Sin(a),12*Mathf.Cos(a),0,10,22,7,shell,.42f-a,MobShape.Horn);
                    Part(17*Mathf.Sin(a),17*Mathf.Cos(a),0,6,6,9,tip,.42f-a,MobShape.Orb);
                }
                break;
            case MobBody.Fungus:
                Part(0,-4,0,15,16,14,tip,0,MobShape.Stalk);
                joint?.Invoke(MobJoint.Crown);
                Part(0,5,0,33,7,19,inset,0,MobShape.Dome);
                Part(0,11,0,37,16,23,shell,0,MobShape.Cap);
                break;
            case MobBody.Crab:
                Part(0,0,0,25,15,15,shell,0,MobShape.Orb);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    for (int z=-1;z<=1;z+=2) Part(s*11,-6,z*4.5f,5,13,6,dark,s*.65f);
                    joint?.Invoke(MobJoint.Frame);
                    Part(s*16,3,0,14,12,11,shell,s*.45f,MobShape.Orb);
                    joint?.Invoke(s<0 ? MobJoint.LeftClaw : MobJoint.RightClaw);
                    Part(s*19,9,0,7,13,8,shell,s*.13f,MobShape.Bracer);
                    joint?.Invoke(MobJoint.Frame);
                    Part(s*12,8,0,5,10,6,tip,s*.26f,MobShape.Crest);
                }
                break;
            case MobBody.Serpent:
                for (int i = 4; i >= 0; i--)
                {
                    joint?.Invoke(SerpentJoint(i));
                    var p = SerpentSegment(i);
                    Part(p.X,p.Y,0,17-i,16-i*2,15-i,i%2 == 0 ? shell : inset,.4f,
                        i==0 ? MobShape.Helmet : MobShape.Orb);
                }
                Part(11,9,0,7,13,7,tip,.42f,MobShape.Horn);
                Part(13,-6,0,4,10,6,tip,2.87f,MobShape.Horn);
                break;
            case MobBody.Beetle:
                Part(0,-4,0,25,11,16,inset,0,MobShape.Orb);
                Part(-3,5,0,29,19,20,shell,.11f,MobShape.Dome);
                Part(-5,12.1f,0,17,6.6f,10,inset,.16f,MobShape.Shoulder);
                Part(13,6,0,7,20,8,tip,-.47f,MobShape.Horn);
                for (int i = -1; i <= 1; i++)
                {
                    joint?.Invoke(i==0 ? MobJoint.Frame : i<0 ? MobJoint.Left : MobJoint.Right);
                    for (int z=-1;z<=1;z+=2) Part(i*9,-8,z*5,4,9,6,shell,.35f,MobShape.Cowl);
                }
                break;
            case MobBody.Crystal:
                for (int s = -1; s <= 1; s++)
                {
                    joint?.Invoke(s==0 ? MobJoint.Frame : s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*10,3,0,s==0 ? 14 : 10,33-Mathf.Abs(s)*8,11,s == 0 ? tip : shell,-s*.44f,MobShape.Shard);
                    Part(s*10,-2,0,7,6,11,dark,-s*.44f);
                }
                break;
            case MobBody.Mask:
                Part(0,2,0,22,23,15,shell,Mathf.Pi,MobShape.Shard);
                Part(0,-8,0,11,7,10,dark);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*11,9,0,7,23,9,tip,-s*.35f,MobShape.Shard);
                    joint?.Invoke(MobJoint.Frame);
                    Part(s*5,-8,0,5,12,10,inset,Mathf.Pi,MobShape.Shard);
                }
                break;
            case MobBody.Bloom:
                Part(0,-4,0,9,16,11,dark,0,MobShape.Cylinder);
                joint?.Invoke(MobJoint.Crown);
                for (int i = -2; i <= 2; i++)
                {
                    float angle = i * .71f;
                    Part(Mathf.Sin(angle)*10, Mathf.Cos(angle)*10+2,0,12,22,9,shell,-angle,MobShape.Petal);
                    Part(Mathf.Sin(angle)*19, Mathf.Cos(angle)*19+2,0,3.8f,5,4,tip,-angle,MobShape.Petal);
                }
                joint?.Invoke(MobJoint.Frame);
                for (int s = -1; s <= 1; s += 2)
                    Part(s*8,-7,0,9,20,8,inset,-s*1.07f,MobShape.Petal);
                break;
            case MobBody.Beast:
                Part(-4,1,0,24,14,15,shell,0,MobShape.Orb);
                Part(8,3,0,13,14,17,shell,.14f,MobShape.Helmet);
                Part(14,1,0,6,6,10,inset,shape:MobShape.Pod);
                Part(16,2,0,4,3,7,dark,shape:MobShape.Orb);
                Part(-17,5,0,7,17,7,tip,1.04f,MobShape.Horn);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    for (int z=-1;z<=1;z+=2)
                    {
                        Part(s*8,-7,z*4.6f,7,9,6,dark,s*.24f,MobShape.Cowl);
                        Part(s*8+2,-10,z*4.6f,9,3,7,tip,shape:MobShape.Cowl);
                    }
                }
                joint?.Invoke(MobJoint.Frame);
                if (species.Attack == MobAttack.Pounce)
                    Part(4,14,0,8,18,3.8f,tip,.5f,MobShape.Crest);
                else Part(15,2,0,6,15,6,tip,-.5f,MobShape.Shard);
                break;
            case MobBody.Ray:
                Part(-13,0,0,29,4,5,inset,3.22f,MobShape.Pod);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-6,s*10,0,26,21,8,shell,s>0 ? .38f : Mathf.Pi-.38f,MobShape.RayFin);
                    Part(-15,s*11,0,19,5,5,tip,s*2.63f,MobShape.Pod);
                }
                joint?.Invoke(MobJoint.Frame);
                Part(3,0,0,25,12,14,shell,0,MobShape.Pod);
                break;
            case MobBody.Moth:
                Part(0,0,0,25,11,11,shell,0,MobShape.Orb);
                Part(-12,0,0,8,7,8,inset,0,MobShape.Orb);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-12,s*7.7f,0,9,20,4.7f,tip,s>0 ? 1.22f : Mathf.Pi-1.22f,MobShape.Petal);
                    Part(-5.5f,s*12,0,18,24,7,shell,s>0 ? .5f : Mathf.Pi-.5f,MobShape.MothWing);
                    joint?.Invoke(MobJoint.Frame);
                    Part(10,s*7,0,9,2,2,dark,s*.7f);
                }
                break;
            case MobBody.Bell:
                joint?.Invoke(MobJoint.Tail);
                for (int i = -2; i <= 2; i++)
                    Part(i*5,-4,0,3,10,3,tip,i*.08f,MobShape.Cylinder);
                joint?.Invoke(MobJoint.Frame);
                Part(0,7,0,33,18,22,shell,0,MobShape.Bell);
                Part(0,0,0,32,5,21,inset,0,MobShape.Orb);
                break;
            case MobBody.Idol:
                Part(0,1,0,18,18,13,shell,.785f);
                Part(0,1,0,13,13,17,dark,.785f);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*16,1,0,6,17,7,tip,-s*.23f,MobShape.Shard);
                }
                break;
            case MobBody.Tread:
                Part(-2,-7,0,26,9,15,dark);
                Part(0,3,0,23,13,17,shell,shape:MobShape.Cowl);
                joint?.Invoke(MobJoint.Shield);
                Part(13,-1,0,5,19,17,tip,.25f);
                break;
            case MobBody.Sentry:
                // The spindle stays inside the middle drum, even at the back seam.
                Part(0,0,0,18,20,14,inset,0,MobShape.Bracer);
                for (int i = -1; i <= 1; i++)
                {
                    joint?.Invoke(i==0 ? MobJoint.Frame : i<0 ? MobJoint.Left : MobJoint.Right);
                    Part(0,i*8,0,i==0 ? 20 : 28,6,17,shell,0,MobShape.Cylinder);
                }
                break;
            case MobBody.Wing:
                Part(0,0,0,32,12,15,shell,0,MobShape.Pod);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-8,s*7,0,25,9,10,inset,-s*.52f,MobShape.Pod);
                    Part(-17,s*12,0,5,5,9,MobCoat.Thruster,0,MobShape.Orb);
                }
                break;
        }
        joint?.Invoke(MobJoint.Frame);
        if (species.Role == MobRole.Heavy)
        {
            // Curved scutes on beasts, skirt armor on the tracked machines.
            bool curved = species.Body is MobBody.Crab or MobBody.Beast or MobBody.Beetle;
            if (species.Body == MobBody.Carrier)
            {
                Part(0,9.2f,0,18,7,16,shell,shape:MobShape.Cowl);
                Part(0,8,0,22,4,19,dark,shape:MobShape.Cowl);
            }
            else
                for (int i = 0; i < 3; i++)
                    Part(-11+i*7,9,0,curved ? 9 : 7,9,20,i == 1 ? tip : shell,.24f,curved ? MobShape.Orb : MobShape.Bracer);
            Part(13,-4,0,6,10,19,dark,.18f,MobShape.Cowl);
            Part(16,-4,0,3.7f,8,20,tip,.18f,MobShape.Bracer);
        }
        joint?.Invoke(MobJoint.Sensor);
        // One pivoting bridge through the chassis carries both optical housings.
        var housing = Housing(species.Body);
        bool round = housing is SensorHousing.Relic or SensorHousing.Organic;
        Part(2,1.5f,0,round ? 17 : 20,round ? 9.5f : 7.6f,19.5f,dark,0,round ? MobShape.Orb : MobShape.Cowl);
        if (round)
            Part(6,2,11.6f,6,6,2.5f,MobCoat.Optic,0,MobShape.Orb);
        else if (housing == SensorHousing.Rangefinder)
            Part(7,2,11.7f,5.7f,5.7f,2.6f,MobCoat.Optic,0,MobShape.Orb);
        else if (housing == SensorHousing.Scanner)
            Part(5,1,11.7f,4.4f,7,2,MobCoat.Optic,shape:MobShape.Lens);
        else Part(7,2,11.6f,6.6f,3.8f,2,MobCoat.Optic,shape:MobShape.Lens);
        if (species.Attack == MobAttack.Snipe)
        {
            Part(14,1,0,5.6f,16,8,inset,-Mathf.Pi/2,MobShape.Jacket);
            Muzzle(21,1,0,6.6f,-Mathf.Pi/2,tip);
        }
        if (species.Attack == MobAttack.Dive) Part(15,0,0,12,6,6,tip,0,MobShape.Pod);
    }
}
