using Godot;
using static ArmorDetails;

// +X points down the spindle. The Hangar and portraits share the two rigid
// assemblies. Only the live Hangar drives the cutter; the wreck has a bent shaft.
internal static class ShipModels
{
    private static ArrayMesh _miner, _derelict, _auger;

    internal static MeshInstance3D Mount(PlaceholderModels models, Node3D root, bool wreck = false)
    {
        var frame = wreck ? _derelict ??= MiningHull(true) : _miner ??= MiningHull(false);
        models.Fit(root,frame).Name = "Drillship";
        var tool = models.Fit(root,_auger ??= Cutter());
        tool.Name = "Auger";
        tool.Position = new(17,-.75f,0);
        if (wreck)
        {
            tool.RotationDegrees = new(0,7,-19);
            models.ApplyWear(root,.65f);
        }
        return tool;
    }

    internal static Node3D Miner(PlaceholderModels models, bool wreck = false)
    {
        var root = new Node3D { Position = new(-2.4f,-1,0),
            RotationDegrees = wreck ? new(13,-24,-6) : new(8,-12,2) };
        Mount(models,root,wreck);
        return root;
    }

    private static ArrayMesh Cutter()
    {
        using var p = new ArmorDetails();
        p.Turned(Iron,default,(0,0),(0,2.28f),(.84f,2.28f),(7.96f,.62f),(9.6f,0));
        p.Turned(Alloy,default,(0,2.3f),(.34f,2.7f),(.73f,2.7f),(.91f,2.26f));
        // Three turns of flighting. The carbide land and its bronze backing
        // follow the same helix, leaving steel visible between the turns.
        const float pitch = 2.48f, taper = .109f;
        var left = (.9f,3.58f);
        var right = (1.34f,3.58f);
        p.Turned(new("935127"),default,pitch,taper,(.58f,2.22f),left,right,(1.62f,1.85f));
        p.Turned(new("e7d4aa"),default,pitch,taper,left,(.99f,3.76f),(1.26f,3.76f),right);
        p.Turned(Alloy,default,(8.12f,.54f),(8.35f,.76f),(8.81f,.63f),(9.76f,0));
        return p.Bake();
    }

    private static ArrayMesh MiningHull(bool wreck)
    {
        using var p = new ArmorDetails(paired:true,paint:FinishMap.Cladding);
        Color bone = new("d6cbb3"), orange = new("cc5822"), slate = new("303d4d");
        Color glass = wreck ? new("512f24") : new("245575");
        Color light = wreck ? new("ed642b") : new("8deaff");

        // Armored pressure vessel. Narrow the shoulder and keel independently
        // so there is a ledge under the bridge and room for the feed rails.
        p.Plate(Carbon,3.67f,5,new(-16,2),new(-8,3.68f),new(9,3.68f),new(15,1),
            new(15,-3),new(8,-4.24f),new(-13,-4.24f));
        p.Plate(Iron,2.8f,4,new(-16,3.1f),new(-8,4.9f),new(5,4.9f),new(14,1),new(-13,1));
        p.Bar(Iron,3.3f,new(-11,-4.2f),new(9,-4.2f),1,7);
        p.Bar(Alloy,3.62f,new(-10,-4.7f),new(6,-4.7f),.39f,1.4f);
        for (int i=0;i<4;i++)
        {
            float x = -5+i*3.1f;
            p.Bar(i%2==0 ? Iron : Alloy,4,new(x,-4.37f),new(x+1,-2.24f),.58f,1.2f);
            p.Bar(Seal,3.88f,new(x+.9f,-3.8f),new(x+2.78f,-3.8f),.64f);
        }
        // Twin recessed engine bells, heat shields and stepped pump housings.
        foreach (float z in new[] { -4.8f, 4.8f })
        {
            var shaft = new Vector3(0,-.34f,z);
            p.Turned(Carbon,shaft,(-19,0),(-19,1.6f),(-21.7f,2.35f),(-21.7f,2.68f),
                (-18.6f,2.1f),(-17,2.33f),(-9,2.33f),(-7,0));
            p.Turned(Iron,shaft,(-21.74f,2.34f),(-21.74f,2.71f),(-21.29f,2.8f),(-18.4f,2.14f));
            p.Turned(Alloy,shaft,(-21.75f,2.66f),(-21.7f,2.81f),(-21.34f,2.81f),(-21.26f,2.7f));
            for (int i=0;i<4;i++)
            {
                float x = -19.55f+i*.73f;
                p.Turned(i==2 ? Brass : Iron,shaft,(x,2.17f),(x+.1f,2.57f),(x+.4f,2.57f),(x+.46f,2.2f));
            }
            p.Turned(slate,shaft,(-16.92f,2.2f),(-16.1f,3.08f),(-10.5f,3.08f),(-6.71f,2.4f),(-4,1.13f),(-4,0));
            p.Turned(orange,shaft,(-16.1f,3.09f),(-15.2f,3.15f),(-15,3.05f));
            p.Turned(Alloy,shaft,(-7,2.42f),(-6.8f,2.54f),(-6.1f,2.21f),(-6,2));
            if (!wreck)
            {
                p.SetSurfaceData(new(0,1));
                p.Turned(light,shaft,(-20.43f,0),(-20.43f,2.04f),(-20.2f,2));
                p.Turned(new("46a6d1"),shaft,(-20.93f,2.64f),(-20.55f,2.58f));
                p.SetSurfaceData(default);
                p.Turned(Iron,shaft,(-21.21f,0),(-20.76f,.87f),(-20.36f,1.05f));
                p.Turned(slate,shaft,(-20.76f,1.46f),(-20.76f,1.74f),(-20.4f,1.74f));
            }
        }
        p.Plate(slate,5.6f,4,new(-15,1.4f),new(-11,4.51f),new(-6.4f,4.58f),new(-5.4f,2.1f),new(-7,-1));
        p.Plate(orange,5.85f,3,new(-15,2),new(-12,4.56f),new(-8.7f,4.56f),new(-10,1.8f));
        p.Bar(bone,6,new(-13,2),new(-10.6f,4.63f),.51f);
        p.Plate(Seal,7.91f,1.5f,new(-15.55f,1.23f),new(-8.5f,1.23f),new(-6.21f,-.4f),
            new(-8.54f,-1.97f),new(-15.55f,-1.97f));
        for (int j=0;j<7;j++)
        {
            float x = -15.13f+j*.79f;
            p.Bar(j==0 ? Alloy : Iron,8.11f,new(x,-1.63f),new(x+.62f,.91f),.38f,.58f);
        }
        p.Bar(bone,7.68f,new(-14.77f,1.52f),new(-9.71f,1.52f),.49f,1.9f);
        p.Bar(Iron,7.65f,new(-14.77f,-2.3f),new(-9.71f,-2.3f),.56f,1.84f);
        p.Bar(Brass,6.13f,new(-8,-2.32f),new(2,-2.32f),.45f,2.6f);
        p.Bar(Iron,5.76f,new(-7,-3.14f),new(3,-3.14f),.61f,2.4f);
        // The wreck lost its port and starboard service covers. Leave the
        // pressure lines and sheared braces exposed behind the torn edges.
        for (int j=0;j<4;j++)
        {
            float x = -5+j*1.47f;
            p.Bar(j==2 ? Brass : Iron,4.22f,new(x,-2.6f),new(x-.7f,3.1f),.66f,1);
        }
        if (!wreck)
        {
            p.Panel(bone,5.12f,2.6f,Mark.Unit,new(-2.2f,2.28f),new(3.89f,3.8f),
                new(-8,2.62f),new(-6,4.64f),new(-.7f,4.64f),new(1.77f,1.95f),new(.04f,-1.55f),new(-5,-1.55f));
            p.Bar(orange,5.29f,new(-5,-1),new(.17f,-1),.71f,.39f);
        }
        else
        {
            p.Plate(bone,5.46f,2,new(-7,2),new(-6,4.6f),new(-.7f,4.6f),new(-3.1f,3.1f));
            p.Bar(orange,5.15f,new(-4.7f,-1),new(-.6f,-2.38f),.89f,1.5f);
            p.Strip(light,4.56f,new(-4,-.28f),new(-2.15f,.42f),.36f);
        }
        // Sloped navigation deck with a recessed band of three raked panes.
        p.Plate(slate,3,4,new(-3,3),new(1.6f,6.67f),new(7.4f,6.67f),new(13.5f,2.13f),new(-2,1));
        p.Plate(Seal,3.25f,1,new(.1f,5.85f),new(8.49f,5.85f),new(12.35f,2.97f),new(2,2.97f));
        for (int j=0;j<3;j++)
        {
            float x = .87f+j*2.61f, end = j==2 ? 10.77f : x+3.66f;
            p.Panel(glass,3.38f,.37f,Mark.Glass,new(5.53f,4.53f),new(5.3f,1.15f),
                new(x,5.55f),new(x+2.14f,5.55f),new(end,3.4f),new(x+1.56f,3.4f));
            if (!wreck || j==0) p.Strip(light,3.45f,new(x+.34f,5.26f),new(x+2.2f,5.26f),.42f);
        }
        p.Bar(bone,3.54f,new(.32f,6.39f),new(8.49f,6.39f),.88f,4);
        p.Bar(Seal,2.9f,new(8.33f,6.46f),new(13.8f,2.14f),.69f,3.2f);
        p.Windscreen(glass,new(8.81f,6.58f),new(12.65f,3.55f),2.87f);
        foreach (float z in new[] { .18f, 3.27f })
            p.Bar(Alloy,z,new(8.33f,6.46f),new(13.8f,2.14f),.92f,.42f);
        p.Bar(Seal,3.18f,new(12.25f,3.56f),new(13.8f,2.14f),.92f,4);
        p.Bar(Iron,2.56f,new(1.63f,6.93f),new(6.68f,6.93f),.34f,5.2f);
        for (int i=0;i<5;i++)
            p.Bar(slate,2.32f,new(2.22f+i*.83f,7.1f),new(2.55f+i*.83f,7.1f),.38f,2.1f);
        p.Plate(bone,4.37f,2,new(-.13f,2.95f),new(12.1f,2.95f),new(14.9f,1.44f),
            new(11.4f,.45f),new(2.13f,.45f));
        p.Bar(orange,4.54f,new(1,2.28f),new(12.7f,2.28f),.62f,.68f);
        p.Panel(slate,4.8f,1.8f,Mark.Courier,new(4.69f,-.63f),new(1.86f,.93f),
            new(2,.76f),new(9.49f,.76f),new(7.71f,-2.52f),new(.65f,-2.52f));
        for (int j=0;j<2;j++)
        {
            p.Disc(Alloy,4.95f,new(2.27f+5.19f*j,-1.87f),.28f,.36f,Mark.Bolt);
            if (!wreck) p.Disc(Iron,5.23f,new(-4.91f+4.23f*j,3.96f),.27f,.38f,Mark.Bolt);
        }
        p.Plate(orange,4.68f,2,new(9.86f,.36f),new(14.8f,1.53f),new(14.6f,-3.22f),new(8,-3.75f));
        for (int i=0;i<3;i++)
            p.Bar(Carbon,4.82f,new(10+i*1.41f,-3),new(11+i*1.41f,-.64f),.71f,.56f);
        p.Strip(light,4.97f,new(11.7f,.39f),new(14.46f,.96f),.39f);

        // Rangefinder and a short whip ahead of the radiator on the spine.
        p.Bar(Carbon,1.96f,new(-8,4.9f),new(-2.3f,4.9f),1.4f,4);
        p.Bar(Alloy,2.1f,new(-7.3f,5.64f),new(-3.7f,5.64f),.57f,4);
        p.Bar(Iron,1.15f,new(-5,5.6f),new(-6.5f,8.33f),.53f,1.5f);
        p.Bar(Alloy,1.27f,new(-7.7f,8.32f),new(-5.2f,8.32f),.42f,1.5f);
        if (!wreck)
        {
            p.Bar(Iron,.5f,new(-3.1f,5),new(-3.1f,9.16f),.27f,1);
            p.Strip(new("fa4824"),.62f,new(-3.42f,9.11f),new(-2.75f,9.11f),.52f);
        }
        p.Plate(slate,2.49f,3,new(-15.8f,3.1f),new(-14.72f,5.65f),new(-9.2f,5.65f),new(-7.46f,4),new(-9,2));
        p.Bar(Alloy,2.73f,new(-14.77f,5.59f),new(-9.26f,5.59f),.44f,3);
        for (int j=0;j<6;j++)
        {
            float x = -14.36f+j*.85f;
            p.Bar(j==0 ? orange : Iron,2.31f,new(x,5.59f),new(x+.34f,6.29f),.44f,3);
        }
        // Thrust bearing and quick-release bands surround the rotating chuck.
        var joint = new Vector3(0,-.75f,0);
        p.Turned(Carbon,joint,(13.9f,0),(13.9f,3.79f),(16.53f,3.79f),(17.45f,2.9f),(17.45f,0));
        p.Turned(Alloy,joint,(14.51f,3.62f),(14.78f,4.04f),(15.67f,4.04f),(15.8f,3.78f));
        p.Turned(Brass,joint,(16,3.78f),(16.37f,3.94f),(16.84f,3.74f),(16.94f,3.26f));
        for (int i=-1;i<=1;i++)
            p.Bar(Iron,4.03f,new(14.46f,i*1.78f-.75f),new(16.64f,i*1.78f-.75f),.62f,1.45f);
        return p.Bake();
    }
}
