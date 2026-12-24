using Godot;
using System;

// One silhouette for the mission meshes and the 2D collision preview. Positive Y is up.
public static class MobShapes
{
    public static void Build(MobSpecies species, Action<Vector3, Vector3, Color, float> box,
        Action<MobJoint> joint = null)
    {
        Color shell = new(species.Shell), dark = new("182034"), glow = new("ff4356");
        Color tip = shell.Lerp(Colors.White, .58f);
        void Part(float x, float y, float z, float w, float h, float d, Color c, float angle = 0)
            => box(new(x,y,z), new(w,h,d), c, angle);

        switch (species.Body)
        {
            case MobBody.SiegeWalker:
                Part(0,2,0,26,12,16,shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*10,-5,0,6,12,14,dark,s*.4f);
                    Part(s*12,-10,0,10,4,16,tip);
                    joint?.Invoke(MobJoint.Barrel);
                    Part(5,15,s*5,22,7,7,shell,.85f);
                    Part(12,23,s*5,5,9,9,dark,.85f);
                }
                break;
            case MobBody.Carrier:
                Part(0,0,0,32,13,16,shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*15,4,0,12,9,18,dark);
                    Part(s*15,9,0,18,3,20,tip);
                    Part(s*15,-2,0,8,3,10,glow);
                }
                joint?.Invoke(MobJoint.Frame);
                for (int i = -1; i <= 1; i++) Part(i*6,-8,0,4,9,8,tip);
                break;
            case MobBody.Cannon:
                Part(0,-8,0,28,7,16,dark);
                Part(-3,0,0,18,14,14,shell);
                joint?.Invoke(MobJoint.Barrel);
                Part(5,9,0,21,10,10,shell,.9f);
                Part(11,17,0,5,13,13,tip,.9f);
                Part(13,20,0,3,8,9,dark,.9f);
                break;
            case MobBody.Rotor:
                Part(0,0,0,14,14,14,dark,.78f);
                joint?.Invoke(MobJoint.Rotor);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.Tau / 3;
                    Part(12*Mathf.Sin(a),12*Mathf.Cos(a),0,7,15,7,shell,.42f-a);
                    Part(17*Mathf.Sin(a),17*Mathf.Cos(a),4,5,5,3,tip,.42f-a);
                }
                break;
            case MobBody.Fungus:
                Part(0,-4,0,11,15,10,tip);
                joint?.Invoke(MobJoint.Crown);
                Part(0,5,0,32,6,18,dark);
                Part(0,10,0,27,7,17,shell);
                Part(-1,15,0,16,5,13,shell);
                for (int i = -1; i <= 1; i++)
                    Part(i*9,11-Mathf.Abs(i)*2,9,4,4,2,tip,.75f);
                break;
            case MobBody.Crab:
                Part(0,0,0,22,12,13,shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*11,-6,0,5,13,8,dark,s*.65f);
                    joint?.Invoke(MobJoint.Frame);
                    Part(s*15,3,0,10,10,10,shell,s*.45f);
                    Part(s*18,9,0,5,8,7,tip,-s*.35f);
                    Part(s*12,8,0,4,6,6,tip,s*.4f);
                }
                break;
            case MobBody.Serpent:
                for (int i = 4; i >= 0; i--)
                {
                    joint?.Invoke(i>=2 ? MobJoint.Tail : MobJoint.Frame);
                    Part(8-i*7,Mathf.Sin(i*1.65f)*6,0,12-i,14-i*2,12-i,i%2 == 0 ? shell : tip,.4f);
                }
                Part(11,9,0,6,10,7,tip,.6f);
                Part(13,-6,2,3,8,4,tip,-.3f);
                break;
            case MobBody.Beetle:
                Part(0,-4,0,24,11,15,dark);
                Part(-3,4,0,23,14,17,shell);
                Part(-5,12,0,13,4,11,tip);
                Part(12,4,0,5,17,7,tip,-.55f);
                for (int i = -1; i <= 1; i++)
                {
                    joint?.Invoke(i==0 ? MobJoint.Frame : i<0 ? MobJoint.Left : MobJoint.Right);
                    Part(i*9,-8,5,4,9,6,shell,.35f);
                }
                break;
            case MobBody.Crystal:
                for (int s = -1; s <= 1; s++)
                {
                    joint?.Invoke(s==0 ? MobJoint.Frame : s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*10,1,0,7,28-Mathf.Abs(s)*10,8,s == 0 ? tip : shell,-s*.44f);
                    Part(s*10,-2,4,7,6,3,dark,-s*.44f);
                }
                break;
            case MobBody.Mask:
                Part(0,2,0,19,18,14,shell);
                Part(0,-8,0,11,7,10,dark);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*11,8,0,5,18,9,tip,-s*.35f);
                    joint?.Invoke(MobJoint.Frame);
                    Part(s*5,-8,5,4,10,4,tip);
                }
                break;
            case MobBody.Bloom:
                Part(0,-4,0,7,16,7,new("276053"));
                joint?.Invoke(MobJoint.Crown);
                for (int i = -2; i <= 2; i++)
                {
                    float angle = i * .71f;
                    Part(Mathf.Sin(angle)*10, Mathf.Cos(angle)*10+2,0,6,12,8,shell,-angle);
                    Part(Mathf.Sin(angle)*16, Mathf.Cos(angle)*16+2,0,4,4,5,tip,-angle);
                }
                joint?.Invoke(MobJoint.Frame);
                for (int s = -1; s <= 1; s += 2)
                    Part(s*8,-7,0,16,5,9,new("52bd75"),s*.45f);
                break;
            case MobBody.Beast:
                Part(-4,1,0,22,13,14,shell);
                Part(8,3,1,12,14,15,shell,.14f);
                Part(-15,4,0,11,5,6,tip,-.55f);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*8,-7,1,7,9,12,dark,s*.24f);
                    Part(s*8+2,-10,2,9,3,13,tip);
                }
                joint?.Invoke(MobJoint.Frame);
                if (species.Attack == MobAttack.Pounce)
                    Part(4,14,0,5,17,7,tip,.5f);
                else Part(15,2,0,5,13,6,tip,-.5f);
                break;
            case MobBody.Ray:
                Part(-11,0,0,21,4,5,tip,.19f);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-4,s*7,0,22,7,9,shell,s*.33f);
                    Part(-14,s*12,0,13,4,6,tip,-s*.6f);
                }
                joint?.Invoke(MobJoint.Frame);
                Part(3,0,0,21,10,13,shell);
                break;
            case MobBody.Moth:
                Part(0,0,0,23,10,10,shell);
                Part(-12,0,0,5,7,8,dark);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-5,s*9,-2,19,8,5,tip,-s*.7f);
                    Part(-12,s*14,-1,7,6,6,shell,-s*.7f);
                    joint?.Invoke(MobJoint.Frame);
                    Part(10,s*7,0,9,2,2,dark,s*.7f);
                }
                break;
            case MobBody.Bell:
                joint?.Invoke(MobJoint.Tail);
                for (int i = -2; i <= 2; i++)
                    Part(i*5,-8,0,2,17-Mathf.Abs(i)*3,3,tip,i*.13f);
                joint?.Invoke(MobJoint.Frame);
                Part(0,4,0,27,11,16,shell);
                Part(0,11,0,17,5,12,tip);
                break;
            case MobBody.Idol:
                Part(0,1,0,18,18,13,shell,.785f);
                Part(0,1,2,13,13,13,dark,.785f);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(s*15,1,0,5,13,7,tip,s*.23f);
                }
                break;
            case MobBody.Tread:
                Part(-2,-7,0,26,9,15,dark);
                for (int i = -1; i <= 1; i++) Part(i*8-2,-7,8,5,5,2,tip,.78f);
                Part(0,3,0,23,13,15,shell);
                joint?.Invoke(MobJoint.Shield);
                Part(13,-1,0,5,19,17,tip,.25f);
                break;
            case MobBody.Sentry:
                Part(0,0,0,14,22,13,dark);
                for (int i = -1; i <= 1; i++)
                {
                    joint?.Invoke(i==0 ? MobJoint.Frame : i<0 ? MobJoint.Left : MobJoint.Right);
                    Part(0,i*8,0,24,5,15,shell);
                }
                break;
            case MobBody.Wing:
                Part(0,0,0,26,10,14,shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    joint?.Invoke(s<0 ? MobJoint.Left : MobJoint.Right);
                    Part(-7,s*7,0,19,5,10,tip,-s*.52f);
                    Part(-16,s*11,0,5,5,8,glow);
                }
                break;
        }
        joint?.Invoke(MobJoint.Frame);
        if (species.Role == MobRole.Heavy)
        {
            // Segmented back plates and a reinforced front bumper.
            for (int i = 0; i < 3; i++)
                Part(-11+i*7,9,3,6,9,16, i == 1 ? tip : shell,.24f);
            Part(13,-4,4,6,10,15,dark,.18f);
            Part(16,-4,5,3,8,16,tip,.18f);
        }
        if (species.Role == MobRole.Runner)
            for (int i = 0; i < 2; i++) Part(-11,5+i*5,8,16,3,4,tip,-.35f);
        joint?.Invoke(MobJoint.Sensor);
        Part(4,2,8,13,8,4,dark);
        Part(7,2,11,6,4,2,glow);
        if (species.Attack == MobAttack.Snipe) Part(14,1,4,17,4,5,tip);
        if (species.Attack == MobAttack.Dive) Part(15,0,0,10,5,6,tip);
    }
}
