using Godot;

public sealed partial class PlaceholderModels
{
    private void BuildChannel(Node3D root, PassageTile tile, Scenery bank, Color rock)
    {
        // Keep the board lane at z=0 on the collision curve. Flare the far
        // bank away from the camera as the chute opens out into the basin.
        float start = tile.BigDrop ? tile.PoolX : 0;
        float end = tile.PoolEnd;
        float Basin(float x) => Mathf.SmoothStep(tile.PoolX-102,tile.PoolX+74,x);
        float Shore(float x)
        {
            float width = 62+84*Basin(x)+11*Mathf.Sin(.047f*x)+6*Mathf.Sin(.102f*x);
            return -Mathf.Lerp(22,width,Mathf.SmoothStep(0,67,Mathf.Min(x-start,end-x)));
        }
        float Height(float x) => tile.BigDrop ? tile.Basin.StartY : tile.GetGroundYAt(x);

        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Vertex(float x,float y,int row)
        {
            float shore = Shore(x);
            float z = row == 0 ? shore : 25;
            float depth = row == 2 ? 18+13*Basin(x)+4*Mathf.Sin(.23f*x)+3*Mathf.Cos(.071f*x) : 0;
            tool.SetUV(new(x,z+depth));
            tool.SetUV2(new(z-shore,depth));
            tool.AddVertex(new(x,-y-depth,z));
        }
        foreach (var s in tile.FloorSegments)
        {
            if (s.StartX < start || s.EndX > end) continue;
            int count = Mathf.CeilToInt((s.EndX-s.StartX)/DownhillRun.Step);
            for (int i=0;i<count;i++)
            {
                float a = Mathf.Lerp(s.StartX,s.EndX,(float)i/count);
                float b = Mathf.Lerp(s.StartX,s.EndX,(float)(i+1)/count);
                float y = Mathf.Lerp(s.StartY,s.EndY,(float)i/count);
                float next = Mathf.Lerp(s.StartY,s.EndY,(float)(i+1)/count);
                for (int row=0;row<2;row++)
                {
                    Vertex(a,y,row); Vertex(b,next,row); Vertex(a,y,row+1);
                    Vertex(a,y,row+1); Vertex(b,next,row); Vertex(b,next,row+1);
                }
            }
        }
        tool.Index();
        tool.GenerateNormals();
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Channel.gdshader") };
        material.SetShaderParameter("surface", (int)tile.Surface);
        material.SetShaderParameter("pool_x",tile.PoolX);
        material.SetShaderParameter("plunge",tile.BigDrop);
        root.AddChild(new MeshInstance3D { Name = "Channel", Mesh = tool.Commit(), MaterialOverride = material,
            Layers = 1 | TrackLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _passageMotion.Add(time => material.SetShaderParameter("clock",
            tile.Surface is FlowSurface.Ice or FlowSurface.Snow || _weather.SteadyLights ? 0 : time));

        var rng = new System.Random(TileSeed(tile)^0x6274);
        var pack = Packs[tile.Zone];
        var accent = tile.Surface switch
        {
            FlowSurface.Lava => new Color("ff671b"), FlowSurface.Ice => new Color("a0eaff"),
            FlowSurface.Snow => new Color("e6f6ff"), _ => new Color("45deda")
        };
        float nextOutcrop = tile.PoolX+86;
        for (float x=start+22;x<end-16;x+=rng.Next(21,39))
        {
            float angle = Mathf.Atan2(Height(x-8)-Height(x+8),16);
            var p = new Vector3(x,-Height(x),Shore(x));
            float height = rng.Next(14,38);
            bank.Rocks.Part(p+Vector3.Down*9,new(60,height+21,26),rock.Darkened(.23f),angle);
            bank.Rocks.Part(p+new Vector3(0,0,9),new(30,height*.6f,22),rock,angle);
            if (tile.Surface == FlowSurface.Snow)
                bank.Crowns.Part(p+new Vector3(0,height*.4f,3),new(55,22,40),accent,finish:FinishMap.Ice);
            if (rng.Next(3)==0)
                bank.Draw(pack.Edge,p+Vector3.Up*6,.33f,rock,accent,angle);
            if (x>nextOutcrop && x<end-45)
            {
                var form = tile.Surface switch
                {
                    FlowSurface.Lava => Form.Fumarole, FlowSurface.Ice => Form.Serac,
                    FlowSurface.Snow => rng.Next(3)==0 ? Form.Fir : Form.Snowbank, _ => pack.Near
                };
                bank.Draw(form,p,.68f+rng.NextSingle()*.48f,rock,accent);
                nextOutcrop = x+rng.Next(83,165);
            }
        }
        // Leave room in the fixture pool for the cascade and both docks.
        int lights = tile.BigDrop ? 1 : 4;
        for (int i=0;i<lights;i++)
        {
            float x = Mathf.Lerp(start,end,(i+.5f)/lights);
            _lighting.Register(root.Position+new Vector3(x,-Height(x)+12,16),accent,158,
                tile.Surface == FlowSurface.Lava ? 3.4f : 1.1f);
        }
    }
}
