using Godot;

public sealed partial class PlaceholderModels
{
    private void BuildCourseScenery(Node3D view,LevelTile tile)
    {
        int variant = tile.CourseVariant;
        if (variant<RailCourse.Helix) return;
        var fittings = new Scenery();
        if (variant==RailCourse.Helix)
        {
            // Two interwoven ribbons pass behind the bank. Openings remain
            // clear on the riding plane, including through the camera tilt.
            var bank = tile.CourseEntry.Landing;
            var start = MissionView3D.Point(bank.StartPoint,-108);
            var end = MissionView3D.Point(bank.NextRail.EndPoint,-108);
            foreach (int side in new[] {-1,1})
            {
                var ribbon = side<0 ? Cyan : new Color("649dff");
                Vector3 Coil(float u)
                {
                    float a = u*Mathf.Tau*2.5f;
                    return start.Lerp(end,u)+new Vector3(u*230-106,side*66*Mathf.Sin(a)-19,side*69*Mathf.Cos(a));
                }
                for (int i=0;i<88;i++)
                {
                    var a = Coil(i/88f);
                    var b = Coil((i+1)/88f);
                    fittings.Branch(a,b,7,Steel,FinishMap.Alloy);
                    fittings.Branch(a+Vector3.Back*4,b+Vector3.Back*4,2.7f,ribbon,FinishMap.Enamel);
                    if (i%4==0) fittings.Part(a,new(5,7,12),ribbon,i*.36f,lit:true);
                }
            }
        }
        if (variant==RailCourse.Split)
        {
            var high = tile.CourseEntry.HighLanding;
            var marker = MissionView3D.Point(high.StartPoint,-15);
            for (int i=0;i<3;i++)
            {
                var p = marker+new Vector3(17+23*i,-16,0);
                fittings.Shards.Part(p,new(11,20,9),Gold,lit:true);
                fittings.Part(p+Vector3.Down*9,new(15,3,11),Ink);
            }
        }
        for (var line=tile.CourseEntry;line.Landing!=null;line=line.Landing)
        {
            var lip = line;
            while (lip.NextRail!=null) lip = lip.NextRail;
            var start = MissionView3D.Point(lip.EndPoint);
            var end = MissionView3D.Point(line.Landing.StartPoint);
            if (variant==RailCourse.Vents)
                CourseGeyser(view,fittings,start.Lerp(end,.5f),tile.Zone==Biome.Caldera);
            if (variant==RailCourse.Cascade)
            {
                for (int j=0;j<3;j++)
                {
                    var p = end+new Vector3(12+17*j,-31,-13);
                    fittings.Part(p,new(12,4,8),GrindRail.StickyTint,.55f,lit:true);
                    fittings.Part(p+Vector3.Up*6,new(12,4,8),GrindRail.StickyTint,-.55f,lit:true);
                }
            }
        }
        fittings.Attach(view,Casting,"CourseDetails");
    }

    private void CourseGeyser(Node3D view,Scenery fittings,Vector3 gap,bool lava)
    {
        var basePoint = gap+new Vector3(0,-84,-22);
        var tint = lava ? new Color("ff6b1a") : Cyan;
        for (int j=0;j<15;j++)
        {
            float a = Mathf.Tau*j/15;
            var rim = basePoint+new Vector3(Mathf.Cos(a)*29,-3,Mathf.Sin(a)*18);
            fittings.Rocks.Part(rim,new(16,19,17),Steel,a);
            if (j%3==0) fittings.Shards.Part(rim+Vector3.Up*9,new(6,14,8),tint,a,lit:true);
        }
        fittings.Columns.Part(basePoint+Vector3.Down*180,new(60,360,49),Ink);
        var spray = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/BiomeField.gdshader") };
        spray.SetShaderParameter("molten",lava);
        spray.SetShaderParameter("phase",gap.X*.017f);
        var jet = new MeshInstance3D { Name = "TransferGeyser", Mesh = new QuadMesh { Size = Vector2.One },
            MaterialOverride = spray, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        view.AddChild(jet);
        _passageMotion.Add(time =>
        {
            float lift = _weather.ReducedMotion || _weather.SteadyLights ? .58f :
                1-Mathf.SmoothStep(19,163,Mathf.Abs(_fieldRider.X-gap.X));
            float h = 68+212*lift;
            jet.Position = basePoint+Vector3.Up*(h*.5f);
            jet.Scale = new(76+32*lift,h,1);
            spray.SetShaderParameter("clock",_weather.SteadyLights ? 0 : time);
            spray.SetShaderParameter("burst",lift*.5f);
        });
    }
}
