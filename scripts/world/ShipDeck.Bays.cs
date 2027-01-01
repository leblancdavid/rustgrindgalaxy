using Godot;
using static ArmorDetails;

public partial class ShipDeck
{
    private const int Plinth = -61;
    private readonly Node3D[] _mechanisms = new Node3D[BayCount];
    private readonly Label3D[] _signs = new Label3D[BayCount];
    private readonly ShaderMaterial[] _signals = new ShaderMaterial[BayCount];
    private readonly StandardMaterial3D[] _strips = new StandardMaterial3D[BayCount];
    private readonly Shader _signal = GD.Load<Shader>("res://scripts/world/StationSignal.gdshader");
    private MeshInstance3D _tap;
    private MeshInstance3D _guide;

    private void Bulkhead(ArmorDetails frame,int x)
    {
        // Pressure ribs divide the windows, but leave both riding lines clear.
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float u,float v) => new(x+s*u,-v);
            frame.Plate(Carbon,-19,42,P(0,63),P(12,85),P(12,136),P(44,161),P(37,175),P(0,174));
            frame.Bar(Iron,-18,P(8,86),P(8,139),7,8);
            frame.Bar(Iron,-18,P(7,137),P(38,162),8,8);
            frame.Bar(Brass,-17,P(10,137),P(36,158),1.6f);
            frame.Hinge(P(8,136),-16,4);
            frame.Bar(Carbon,-16,P(8,72),P(38,92),8,9);
            frame.Bar(Iron,-15,P(10,72),P(37,89),4,6);
            frame.Bar(Brass,-14,P(12,72),P(35,87),1.3f);
            frame.Hinge(P(8,72),-13,4);
            frame.Grille(Iron,-13,5,P(8,100),10,21);
            frame.Bar(Alloy,-13,P(29,158),P(68,158),2,6);
            frame.Bar(Brass,-13,P(72,158),P(83,158),2,6);
            frame.Plate(Carbon,-11,43,P(0,173),P(22,173),P(22,201),P(14,218),P(14,277),P(0,277));
            frame.Bar(Iron,-10,P(9,217),P(9,269),6,6);
            frame.Bar(Brass,-9,P(9,222),P(9,249),2);
            frame.Grille(Iron,-9,5,P(10,191),16,24);
            for (int j=0;j<3;j++)
                frame.Bar(Brass,-8,P(5,252+j*6),P(13,256+j*6),3);
            frame.Grille(Carbon,48,8,P(10,294),19,20);
        }
        _models.Cowl(_scene,new(x,-74,-32),new(29,11,38),Iron,finish:FinishMap.Panel);
        _models.Cowl(_scene,new(x,-116,-17),new(12,24,8),Carbon,profile:PlaceholderModels.Casting);
        Box(x,-116,-12,2,15,2,"ffb43c");
        _models.Cowl(_scene,new(x,-173,-16),new(45,14,18),Iron,finish:FinishMap.Bulkhead);
        _models.Cowl(_scene,new(x,-269,-18),new(36,18,18),Iron,finish:FinishMap.Panel);
        if (x!=0 && x!=Width) return;

        // Outboard of the stops, the floor terminates against a sealed fan housing.
        int side = x==0 ? -1 : 1;
        int hub = x+side*80;
        _models.Box(_scene,new(x+side*133,-156,-60),new(266,340,46),new("273951"),finish:FinishMap.Bulkhead);
        Box(x+side*132,-301,-8,264,46,104,"1d2a40");
        for (int j=0;j<2;j++)
        {
            Vector2 p = new(hub,-128-j*99);
            frame.Disc(Iron,-31,p,47,16,Mark.Bezel);
            frame.Disc(Seal,-30,p,40,6);
            for (int n=0;n<14;n++)
            {
                float a = n*Mathf.Tau/14;
                frame.Bar(Iron,-27,p+Vector2.FromAngle(a)*11,p+Vector2.FromAngle(a+.29f)*37,7,4);
            }
            frame.Hinge(p,-24,14,9);
            for (int n=-3;n<=3;n++)
                frame.Bar(Carbon,-20,p+new Vector2(n*10,-30),p+new Vector2(n*10,30),2,3);
        }
    }

    private void BuildBay(Station station,int x,Color tint)
    {
        int i = (int)station;
        var room = new Node3D { Name = Names[i]+"Bay", Position = new(x,-236,-31) };
        _scene.AddChild(room);
        var tool = _mechanisms[i] = new Node3D { Name = "Mechanism", Position = new(Plinth,0,0) };
        room.AddChild(tool);
        var lit = _strips[i] = new StandardMaterial3D { AlbedoColor = tint.Darkened(.38f), Roughness = .3f,
            EmissionEnabled = true, Emission = tint };
        void Strip(Node3D parent,Vector3 p,Vector3 size,float angle=0)
        {
            var strip = _models.Cowl(parent,p,size,tint,angle,profile:PlaceholderModels.Casting);
            strip.MaterialOverride = lit;
            strip.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        var lettering = _signs[i] = new Label3D { Text = Names[i].ToUpperInvariant(), Font = GameUi.Display,
            PixelSize = .20f, FontSize = 80, Position = new(0,40,11), OutlineSize = 12 };
        room.AddChild(lettering);
        room.AddChild(new Label3D { Text = $"0{i+1}", Font = GameUi.Italic, PixelSize = .19f,
            FontSize = 62, Position = new(86,40,11), Modulate = tint });
        room.AddChild(new Sprite3D { Texture = EquipmentArt.StationIcon(station),
            PixelSize = .134f, Position = new(-86,40,11) });
        using var trim = new ArmorDetails();
        using var moving = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            Strip(room,new(s*65,40,11),new(16,1.6f,2));
            Strip(room,new(s*106,-4,18),new(2,48,4));
            Strip(room,new(s*68,-43,75),new(70,2,4));
            trim.Bar(Iron,10,new(s*105,30),new(s*105,50),5,8);
            trim.Hinge(new(s*105,40),12,4);
            trim.Bar(Carbon,5,new(s*20,-31),new(s*20,16),4,6);
            for (int j=0;j<3;j++)
                trim.Bar(tint,8,new(s*20,-14+j*5),new(s*20,-11+j*5),2,4);
        }
        _models.Cowl(room,new(0,1,-27),new(40,54,12),Carbon,finish:FinishMap.Radiator);
        _models.Cowl(room,new(Plinth,-32,0),new(87,15,40),Iron,finish:FinishMap.Armor);
        trim.Grille(Iron,21,6,new(Plinth,-32),29,8);
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float y) => new(Plinth+s*x,y);
            trim.TrimmedPlate(Carbon,Alloy,21,6,P(14,-28),P(33,-28),P(37,-32),P(33,-36),P(14,-36));
            trim.Bar(tint,21.4f,P(17,-32),P(28,-32),1.6f);
            trim.Disc(Alloy,21.5f,P(32,-32),1.75f,1,Mark.Bolt);
            Strip(room,new(Plinth+s*17,-25,16),new(29,1.4f,3));
        }
        var mount = new Node3D { Name = "Stand", Position = new(Plinth,0,0) };
        room.AddChild(mount);
        using var stand = new ArmorDetails();
        var paint = tint.Darkened(.35f);
        switch (station)
        {
            case Station.Mining:
                // A suspended tap feeds the copper crucible.
                _models.Cowl(mount,new(0,-17,0),new(49,17,28),Brass,finish:FinishMap.Copper,
                    profile:PlaceholderModels.Vessel);
                _models.Cowl(mount,new(0,-10,0),new(56,6,32),Carbon,profile:PlaceholderModels.Casting);
                _models.Cowl(mount,new(0,-7,0),new(49,3,27),Seal,profile:PlaceholderModels.Vessel);
                Strip(mount,new(0,-5.7f,0),new(40,1.2f,15));
                stand.TrimmedPlate(Carbon,Alloy,15,6,new(-18,-13),new(18,-13),new(14,-24),new(-14,-24));
                stand.Grille(Brass,15.4f,2,new(0,-18),16,8);
                for (int s=-1;s<=1;s+=2)
                {
                    stand.Bar(Iron,2,new(s*31,-24),new(s*31,17),7,8);
                    stand.Bar(Seal,2.5f,new(s*31,-10),new(s*31,14),4);
                    stand.Bar(Alloy,3,new(s*31,-10),new(s*31,14),1.75f);
                    stand.Bar(Brass,3.4f,new(s*31,4),new(s*31,12),3.5f);
                    stand.Bar(Brass,3,new(s*31,17),new(s*14,25),6,6);
                    stand.Hinge(new(s*31,17),5,5);
                    stand.Hinge(new(s*25,-16),16,6);
                    stand.Bar(Brass,15.5f,new(s*13,-14),new(s*11,-22),2,3);
                    stand.Bar(Alloy,16.3f,new(s*15,-9),new(s*6,-9),1.3f,2);
                    moving.Bar(Brass,2,new(s*10,13),new(s*10,30),6,6);
                    moving.Bar(Carbon,9.5f,new(s*17,21),new(s*12,16),3);
                    moving.Bar(tint,10,new(s*16,21),new(s*12,17),1);
                }
                moving.TrimmedPlate(Iron,Brass,9,18,new(-19,25),new(19,25),new(19,19),new(9,10),new(-9,10),new(-19,19));
                moving.Disc(Brass,10,new(0,19),7.3f,3);
                moving.Disc(Alloy,10.5f,new(0,19),6.65f,1,Mark.Dial);
                moving.Bar(Carbon,7,new(-6,9),new(6,9),4,14);
                moving.Bar(Brass,7.4f,new(-6,9),new(6,9),1.25f);
                Strip(tool,new(0,7,0),new(7,1.5f,11));
                break;
            case Station.Workshop:
                // Opposed heads weld the contact pads of the chip in the vise.
                stand.Bar(Carbon,-7,new(0,-24),new(0,-5),14,8);
                stand.Bar(Iron,-6,new(-9,-20),new(9,-20),6,9);
                stand.Bar(Brass,-5.4f,new(-6,-20),new(6,-20),1.5f);
                for (int s=-1;s<=1;s+=2)
                {
                    stand.Bar(Alloy,-5,new(s*6,-19),new(s*6,-9),2,5);
                    stand.Bar(Carbon,-3,new(s*28,-24),new(s*33,10),12,13);
                    stand.Bar(paint,3,new(s*28,-24),new(s*33,10),7,9);
                    stand.Bar(Seal,4,new(s*29,-18),new(s*32,6),4,3);
                    stand.Bar(Alloy,4.3f,new(s*29,-18),new(s*32,6),1.5f);
                    stand.Bar(Brass,4.6f,new(s*29,-17),new(s*30,-8),4.5f,3);
                    stand.Hinge(new(s*28,-21),5,5);
                    stand.Bar(Iron,1,new(s*33,10),new(s*21,20),8,8);
                    stand.Bar(Alloy,1.4f,new(s*33,10),new(s*21,20),2);
                    stand.Bar(Brass,4,new(s*21,20),new(s*13,9),5,7);
                    stand.Bar(Carbon,5,new(s*18,16),new(s*14,10),6,6);
                    stand.Hinge(new(s*33,10),6,6);
                    stand.Hinge(new(s*21,20),6,5);
                    Strip(mount,new(s*13,9,8),new(3,4,3),s*-.65f);
                    for (int k=-1;k<=1;k++)
                    {
                        moving.Bar(Brass,3,new(s*9,k*6),new(s*15,k*6),2.4f,5);
                        moving.Bar(Brass,3,new(k*6,s*9),new(k*6,s*15),2.4f,5);
                    }
                }
                moving.TrimmedPlate(Brass,Alloy,4,9,new(-9,12),new(9,12),new(12,9),new(12,-9),
                    new(9,-12),new(-9,-12),new(-12,-9),new(-12,9));
                moving.Panel(Carbon,4.5f,2,(Mark)PanelPrint.Circuit,default,new(11,11),
                    new(-11,11),new(11,11),new(11,-11),new(-11,-11));
                moving.Plate(Seal,5,2,new(-8,0),new(0,8),new(8,0),new(0,-8));
                Strip(tool,new(0,0,5.4f),new(8,8,2),Mathf.Pi/4);
                moving.Jewel(new("eb6c25"),6.6f,new(0,-3.8f),new(0,3.8f),7.6f,1.6f);
                break;
            case Station.Bridge:
                // A solid navigation pointer turns over the projected star chart.
                _models.Cowl(mount,new(0,-21,0),new(52,8,34),Iron,profile:PlaceholderModels.Vessel);
                _models.Cowl(mount,new(0,-17,0),new(41,3,28),Carbon,profile:PlaceholderModels.Vessel);
                Strip(mount,new(0,-15.6f,0),new(24,1,14));
                stand.Grille(Brass,17.2f,4,new(0,-21),16,5);
                stand.Disc(Iron,-13,default,25.6f,5);
                stand.Disc(Seal,-12.7f,default,23,2);
                moving.TrimmedPlate(Alloy,Brass,5,9,new(-14,-2),new(14,15),new(-.5f,-1));
                moving.TrimmedPlate(paint,Brass,5,9,new(.5f,-1),new(14,15),new(5,-14));
                moving.Bar(Carbon,5.35f,new(.1f,-.6f),new(13.5f,14.5f),1.8f);
                moving.Strip(tint,5.7f,new(1,0),new(11,12),1);
                moving.Bar(new("fff0c5"),5.36f,new(-8,-.5f),new(3,7),1.25f);
                for (int s=-1;s<=1;s+=2)
                {
                    stand.Bar(Iron,-9,new(s*34,-24),new(s*29,1),8,7);
                    stand.Bar(Carbon,-8,new(s*33,-21),new(s*29,1),5,3);
                    stand.Bar(Brass,-7.7f,new(s*33,-21),new(s*29,1),1.6f);
                    stand.Hinge(new(s*29,1),-3,5.5f,8);
                    Strip(mount,new(s*29,1,-2),new(3,3,2));
                    stand.Bar(tint,16,new(s*10,-20),new(s*16,-20),1.6f,5);
                    for (int j=-1;j<=3;j++)
                    {
                        var axis = Vector2.FromAngle(j*Mathf.Pi/8)*new Vector2(s,1);
                        stand.Bar(j==0 ? Brass : Alloy,-12,axis*23,axis*25.5f,1.5f,3);
                    }
                }
                break;
            case Station.Upgrades:
                // Two field coils hold the suspended reactor crystal.
                for (int s=-1;s<=1;s+=2)
                {
                    stand.Bar(Carbon,3,new(s*25,-19),new(s*25,19),12,15);
                    for (int k=-2;k<=2;k++)
                    {
                        stand.Bar(Iron,7,new(s*17,k*7),new(s*33,k*7),5.6f,14);
                        stand.Bar(Brass,7.4f,new(s*30,k*7),new(s*34,k*7),4.4f,14);
                        Strip(mount,new(s*23,k*7,7),new(11,1.8f,3));
                    }
                    for (int k=-1;k<=1;k+=2) stand.Hinge(new(s*25,k*21),8,6);
                    stand.Bar(Iron,1,new(-22,s*22),new(22,s*22),3,7);
                    stand.Bar(Brass,5,new(-7,s*22),new(7,s*22),4,10);
                    stand.Strip(tint,5.4f,new(-4,s*22),new(4,s*22),1);
                }
                var core = _models.MineralInset(tool,MineralType.Umbra);
                core.Name = "ReactorCrystal";
                core.Scale = new(1.9f,2.6f,2.1f);
                core.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                break;
            case Station.Hangar:
                // The cable runs behind the fixed winch as the sling takes the load.
                stand.Grille(Iron,12,15,new(0,23),72,9);
                for (int s=-1;s<=1;s+=2)
                {
                    stand.Bar(Carbon,2,new(s*30,-24),new(s*30,20),9,10);
                    stand.Bar(Alloy,3,new(s*35,-24),new(s*35,18),1.5f,7);
                    stand.Bar(Brass,12.4f,new(s*23,23),new(s*33,23),1.6f);
                    stand.Hinge(new(s*15,23),13,6);
                    moving.Bar(Carbon,3,new(s*15,8),new(s*15,29),4,5);
                    moving.Bar(Brass,3.5f,new(s*15,8),new(s*15,29),1.8f,2);
                    moving.Bar(Carbon,8,new(s*19,-7),new(s*19,10),5,8);
                    moving.Hinge(new(s*17,10),12,4,6);
                    moving.Bar(Carbon,12,new(s*14,-14),new(s*14,9),5,8);
                    Strip(tool,new(s*14,-2,12),new(1.7f,15,2));
                    moving.Bar(Alloy,13,new(s*10,-12),new(s*17,-12),3,6);
                    moving.Bar(Iron,13.18f,new(s*10,-11.88f),new(s*17,-11.88f),1.2f,1);
                    moving.Bar(Alloy,12.58f,new(s*10,7),new(s*16,7),1.6f,1);
                    moving.Disc(Carbon,12.77f,new(s*12,7),.76f,.44f,Mark.Bolt);
                    for (int j=0;j<3;j++)
                        stand.Bar(Iron,2.68f,new(s*28,-12+j*5),new(s*32,-10+j*5),1.61f,1);
                }
                _models.Cowl(tool,new(0,-2,0),new(38,26,22),new("b85b32"),finish:FinishMap.Cladding,
                    profile:PlaceholderModels.Casting).PrintPanel(end:PanelPrint.Vent,top:PanelPrint.Pack);
                moving.TrimmedPlate(Iron,Brass,12,5,new(-10,6),new(10,6),new(10,-10),new(-10,-10));
                moving.Panel(Carbon,12.4f,1,Mark.Courier,new(0,-2),new(9,5),
                    new(-9,5),new(9,5),new(9,-9),new(-9,-9));
                moving.Jewel(tint,12.7f,new(0,-5),new(0,1),4,1.4f);
                break;
        }
        _models.Fit(room,trim.Bake());
        _models.Fit(mount,stand.Bake());
        if (station!=Station.Upgrades)
        {
            var assembly = _models.Fit(tool,moving.Bake());
            assembly.Name = "Hardware";
            if (station==Station.Mining) _tap = assembly;
        }
        var fx = _signals[i] = new ShaderMaterial { Shader = _signal };
        fx.SetShaderParameter("bay",i);
        fx.SetShaderParameter("tint",tint);
        fx.SetShaderParameter("plinth",(float)Plinth);
        room.AddChild(new MeshInstance3D { Name = "Signal", Position = new(0,-5,24),
            Mesh = new QuadMesh { Size = new(212,84) }, MaterialOverride = fx,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        room.AddChild(new MeshInstance3D { Name = "DockingPad", Position = new(0,-41.5f,31),
            Mesh = new PlaneMesh { Size = new(194,78) }, MaterialOverride = fx,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private void BuildGuideLights()
    {
        var path = new ShaderMaterial { Shader = _signal };
        path.SetShaderParameter("bay",-1);
        _guide = new MeshInstance3D { Name = "GuideLights", Position = new(Width/2,-277.3f,18),
            Mesh = new PlaneMesh { Size = new(Width,29) }, MaterialOverride = path, Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _scene.AddChild(_guide);
    }

    private void GuideLights()
    {
        _guide.Visible = _destination != null;
        if (_destination is not { } station) return;
        var path = (ShaderMaterial)_guide.MaterialOverride;
        path.SetShaderParameter("course",new Vector2(_player.Position.X-Width/2,X((int)station)-Width/2));
        path.SetShaderParameter("tint",new Color(Lights[(int)station]));
        path.SetShaderParameter("clock",_state.Settings.ReducedFlash ? 0f : _equipmentTime);
        path.SetShaderParameter("power",_state.Settings.ReducedFlash ? .5f : 1f);
    }

    private void UpdateBay(int n,float dt)
    {
        var settings = _state.Settings;
        bool here = Nearby == (Station)n;
        bool preview = _destination == (Station)n || Preview(n);
        float distance = Mathf.Abs(_player.Position.X-X(n));
        float approach = (1-Mathf.SmoothStep(60,175,distance))*Mathf.SmoothStep(175,260,_player.Position.Y);
        float goal = here ? 1 : Mathf.Max(preview ? .55f : 0,approach*.42f);
        float glow = settings.ReducedFlash ? .52f : 1;
        const float spotlight = 3;
        float strength = Mathf.Lerp((_bayLights[n].LightEnergy-2)/spotlight,goal*glow,1-Mathf.Exp(-10*dt));
        _bayLights[n].LightEnergy = 2+strength*spotlight;
        _shafts[n].SetShaderParameter("intensity",.14f+.66f*strength);
        _strips[n].EmissionEnergyMultiplier = .12f+1.5f*strength;
        _signs[n].Modulate = new Color(Lights[n]).Lerp(GameUi.Paper,here ? .36f : 0).Darkened(here || preview ? 0 : .3f);
        float t = _equipmentTime;
        float pulse = settings.ReducedMotion || settings.ReducedFlash ? 1 : Mathf.Min(1,(_time-_arrival)/.78f);
        var fx = _signals[n];
        fx.SetShaderParameter("power",strength);
        fx.SetShaderParameter("arrival",here ? pulse : 1f);
        fx.SetShaderParameter("clock",settings.ReducedFlash ? 0f : t);
        var tool = _mechanisms[n];
        float lift = 0;
        switch ((Station)n)
        {
            case Station.Mining:
                lift = -2*strength;
                _tap.SetInstanceShaderParameter("dial_axis",Vector2.FromAngle(1.5f+.54f*Mathf.Sin(t*1.6f)));
                break;
            case Station.Workshop: tool.Rotation = new(0,.42f*Mathf.Sin(t*2),0); break;
            case Station.Bridge:
                tool.Rotation = new(0,.49f*Mathf.Sin(t),.24f*Mathf.Cos(t*1.6f));
                lift = 3*strength+1.6f*Mathf.Sin(t*2);
                break;
            case Station.Upgrades: tool.Rotation = new(0,t*1.6f,0); break;
            case Station.Hangar: lift = -8+11*strength+1.5f*Mathf.Sin(t*2); break;
        }
        if (!settings.ReducedMotion) tool.Position = new(Plinth,lift,0);
    }
}

public sealed partial class PlaceholderModels
{
    // All bays use the same pitch. Keep the contact decal on the grates
    // alone and draw the repeating floor in four batches.
    internal void DeckFloor(Node3D scene,int width)
    {
        const int pitch = 32;
        MultiMeshInstance3D Row(string name,Mesh mesh,int y,int z,Vector3 size,Color color,FinishMap finish)
        {
            var row = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh, InstanceCount = width/pitch };
            for (int i=0;i<width/pitch;i++)
                row.SetInstanceTransform(i,new Transform3D(Basis.FromScale(size),new(pitch*i+pitch/2,y,z)));
            var part = new MultiMeshInstance3D { Name = name, Multimesh = row, MaterialOverride = Paint(color,true,finish) };
            scene.AddChild(part);
            return part;
        }
        Row("DeckGrates",_box,-280,0,new(30,4,86),new("44586f"),FinishMap.DeckPlate).Layers |= TrackLayer;
        Row("Sills",_box,-279,40,new(26,3,5),new("18263c"),FinishMap.Enamel);
        Row("EdgeLamps",_box,-278,42,new(15,2,3),new("64ccd7"),FinishMap.Enamel);
        Row("Fans",Casting,-293,45,new(25,8,4),new("384e68"),FinishMap.Radiator);
    }
}
