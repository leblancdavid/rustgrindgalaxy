using Godot;
using static ArmorDetails;

public partial class ShipDeck
{
    private readonly Node3D[] _contents = new Node3D[3];
    private readonly Node3D _cargo = new() { Name = "ReturnedCargo" };
    private readonly Node3D _away = new() { Name = "InTransit" };
    private readonly Node3D _scanner = new() { Name = "Scanner" };
    private readonly Node3D[,] _meters = new Node3D[2,GameState.MaxLevel];
    private float _equipmentTime;

    private void BuildEquipment(Station station,int x,Color tint)
    {
        var bay = new Node3D { Name = Names[(int)station], Position = new(x,-236,-13) };
        _scene.AddChild(bay);
        var machine = _machines[(int)station] = new Node3D { Name = "Equipment" };
        bay.AddChild(machine);
        var glass = new StandardMaterial3D { AlbedoColor = tint, EmissionEnabled = true,
            Emission = tint, EmissionEnergyMultiplier = 1.35f, Roughness = .24f };
        void Lit(Node3D parent,Vector3 p,Vector3 size,float angle=0)
        {
            var lamp = _models.Hull(parent,p,size,tint,angle);
            lamp.MaterialOverride = glass;
            lamp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        using var frame = new ArmorDetails();
        using var parts = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            // The supply pipe behind each bay carries its station color at the couplings.
            frame.Bar(Carbon,-13,new(0,54),new(s*60,54),5,6);
            frame.Bar(Iron,-10,new(0,54),new(s*60,54),2.6f,4);
            for (int j=0;j<3;j++)
                frame.Bar(j==0 ? tint : Alloy,-9,new(s*(24+j*14),51),new(s*(24+j*14),57),2,3);
            frame.Bar(Iron,11,new(s*6,-28),new(s*46,-28),5,3);
            frame.Bar(Carbon,12,new(s*8,-28),new(s*43,-28),3,2);
            for (int j=0;j<5;j++)
                frame.Bar(Alloy,13,new(s*(10+j*4),-29),new(s*(12+j*4),-27),1.3f);
            frame.Bar(tint,13,new(s*33,-28),new(s*41,-28),1.3f);
            frame.Bar(Iron,1,new(s*36,-18),new(s*36,13),3,5);
            frame.Bar(Alloy,2,new(s*36,13),new(s*30,18),2);
            frame.Hinge(new(s*36,-14),2,2.3f);
            for (int i=0;i<3;i++) frame.Bar(Iron,2,new(s*36,4-i*4),new(s*31,4-i*4),1.5f);
        }
        frame.Bar(Carbon,1,new(-35,-18),new(35,-18),4,6);
        switch (station)
        {
            case Station.Mining:
                for (int i=0;i<3;i++)
                {
                    int a = (i-1)*20;
                    _models.Hull(machine,new(a,0,0),new(15,31,8),Carbon);
                    var liquid = _contents[i] = new Node3D { Name = $"Reservoir{i}", Position = new(a,-11,0) };
                    machine.AddChild(liquid);
                    Lit(liquid,new(0,11,5),new(10,22,2));
                    for (int s=-1;s<=1;s+=2)
                    {
                        frame.Bar(Iron,7,new(a-8,s*13),new(a+8,s*13),5,7);
                        frame.Bar(Alloy,7.5f,new(a-6,s*12),new(a+6,s*12),1);
                        frame.Bar(Brass,7,new(a+6*s,-11),new(a+6*s,11),1.5f,3);
                        frame.Bar(Carbon,7.4f,new(a-7,s*14),new(a+7,s*14),1.4f);
                        frame.Bar(Brass,8,new(a-5,s*14),new(a-1,s*14),1);
                        frame.Disc(Alloy,8,new(a+5,s*14),.8f);
                    }
                    frame.Bar(Brass,5,new(a,14),new(a,18),4,3);
                    frame.Bar(Iron,7,new(a-4,17),new(a+4,17),2);
                    for (int j=-2;j<=2;j++) frame.Bar(Carbon,7,new(a-5,j*4),new(a-2,j*4),1);
                    frame.Bar(Alloy,7,new(a+3,-9),new(a+3,8),.8f);
                }
                frame.Bar(Iron,0,new(-20,16),new(20,16),3,4);
                break;
            case Station.Workshop:
                for (int i=0;i<12;i++)
                {
                    var dir = Vector2.FromAngle(i*Mathf.Tau/12);
                    parts.Bar(Brass,4,dir*11,dir*17,5,7);
                    if (i%2==0) Lit(machine,new(dir.X*10,dir.Y*10,6),new(3,3,2));
                }
                parts.Disc(Iron,4.2f,default,13,7);
                parts.Disc(Carbon,4.6f,default,8,2);
                parts.Hinge(default,5,6);
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Iron,2,new(s*28,-16),new(s*25,6),6,6);
                    frame.Bar(Carbon,3,new(s*28,-14),new(s*26,5),3);
                    frame.Bar(Alloy,4,new(s*28,-13),new(s*26,3),1.4f);
                    frame.Bar(Brass,5,new(s*28,-12),new(s*27,-6),3,2);
                    frame.Hinge(new(s*28,-15),4,3.5f);
                    frame.Bar(Brass,3,new(s*25,6),new(s*18,11),5,4);
                    frame.Hinge(new(s*25,6),4,4);
                    Lit(bay,new(s*18,9,6),new(3,6,2),-s*.45f);
                }
                _models.Fit(machine,parts.Bake());
                break;
            case Station.Bridge:
                machine.Position = new(18,1,1);
                machine.AddChild(new MeshInstance3D { Name = "Chart",
                    Mesh = new SphereMesh { Radius = 12, Height = 24, RadialSegments = 32, Rings = 16 },
                    MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/StarChart.gdshader") },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                machine.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 16, OuterRadius = 16.7f,
                    Rings = 48, RingSegments = 6 }, MaterialOverride = glass,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                Lit(machine,new(16,0,0),new(3,3,3));
                frame.Bar(Iron,5,new(6,-15),new(30,-15),5,8);
                for (int j=0;j<4;j++)
                    frame.Bar(Iron,-1,new(-32,-4+j*5),new(-6,-4+j*5),.65f);
                frame.Bar(Carbon,1,new(-31,-14),new(-5,-14),5,7);
                for (int j=0;j<6;j++)
                    frame.Bar(j<2 ? Brass : Alloy,2,new(-30+j*4,-15),new(-29+j*4,-13),1.8f);
                frame.Bar(tint,6,new(11,-15),new(25,-15),1);
                Lit(bay,new(18,-12,4),new(15,1.5f,2));
                for (int i=0;i<5;i++)
                {
                    int h = 5+i*7%13;
                    Lit(bay,new(-30+5*i,-8+h*.5f,1),new(2,h,2));
                }
                frame.Bar(Alloy,1,new(-32,-10),new(-7,-10),2);
                break;
            case Station.Upgrades:
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Iron,2,new(s*24,-15),new(s*24,15),8,6);
                    for (int i=0;i<GameState.MaxLevel;i++)
                    {
                        var pos = new Vector3(s*24,i*5-11,3);
                        frame.Bar(Carbon,3,new(s*24-3,pos.Y),new(s*24+3,pos.Y),3);
                        var tick = new Node3D { Name = (s<0 ? "Hull" : "Ollie")+i, Position = pos };
                        bay.AddChild(tick);
                        _meters[s<0 ? 0 : 1,i] = tick;
                        Lit(tick,Vector3.Back,new(6,2,2));
                    }
                    Lit(bay,new(-24+s*1.5f,14,3),new(4,1.5f,1),s*.66f);
                    Lit(bay,new(24+s*1.5f,14,3),new(4,1.5f,1),-s*.66f);
                    parts.Bar(Alloy,5,new(s*14,-12),new(s*14,12),3,5);
                    parts.Hinge(new(s*14,10),6,3);
                    parts.Hinge(new(s*14,-10),6,3);
                }
                parts.Disc(Iron,5,default,15,8);
                parts.Disc(Carbon,6,default,12,3);
                for (int i=0;i<6;i++)
                {
                    float angle = i*Mathf.Tau/6;
                    var axis = Vector2.FromAngle(angle+.52f);
                    parts.Bar(Brass,6.5f,axis*11,axis*14,1.6f);
                    parts.Disc(Alloy,6.7f,axis*8,1);
                    Lit(machine,new(9*Mathf.Cos(angle),9*Mathf.Sin(angle),7),new(3,8,2),angle);
                }
                Lit(machine,new(0,0,7),new(7,7,3),.785f);
                _models.Fit(machine,parts.Bake());
                bay.AddChild(_scanner);
                Lit(_scanner,new(0,0,12),new(38,1,1));
                break;
            case Station.Hangar:
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Iron,0,new(s*31,15),new(s*7,15),3,4);
                    frame.Bar(Brass,1,new(s*31,13),new(s*7,13),1);
                    frame.Bar(Carbon,2,new(s*25,16),new(s*25,8),5,6);
                    frame.Bar(Alloy,3,new(s*25,13),new(s*25,9),2);
                    frame.Bar(Iron,1,new(s*22,-17),new(s*28,-9),4,4);
                    frame.Bar(Alloy,2,new(s*29,-9),new(s*21,-9),2,4);
                    frame.Hinge(new(s*22,-17),3,2.4f);
                }
                MiningShip(parts);
                Lit(machine,new(-20,0,1),new(2,8,9));
                Lit(machine,new(8,4,6),new(7,1.5f,1));
                _models.Fit(machine,parts.Bake());
                bay.AddChild(_cargo);
                bay.AddChild(_away);
                for (int i=-1;i<=1;i++)
                {
                    _models.Hull(_cargo,new(i*12,-12,5),new(11,9,8),Brass);
                    Lit(_cargo,new(i*12,-12,10),new(4,4,1),.785f);
                    for (int s=-1;s<=1;s+=2)
                        Lit(_away,new(i*14,s*3,3),new(10,2,2),-s*.7f);
                }
                break;
        }
        _models.Fit(bay,frame.Bake());
    }

    internal static void MiningShip(ArmorDetails parts)
    {
        parts.Plate(Alloy,4,8,new(-16,4),new(-6,8),new(9,8),new(19,1),new(14,-4),new(-16,-4));
        parts.Plate(Carbon,5,2,new(3,7),new(9,7),new(16,2),new(4,2));
        parts.Plate(Brass,6,3,new(-12,1),new(2,1),new(-4,-6),new(-16,-6));
        parts.Plate(Iron,1,4,new(-19,11),new(-15,11),new(-9,3),new(-16,2));
        parts.Bar(Carbon,6,new(-17,-5),new(-17,5),6,10);
        parts.Hinge(new(-6,-2),6,2.6f);
        parts.Plate(Brass,4,6,new(16,3),new(27,-1),new(16,-5));
        parts.Bar(Iron,5,new(16,-5),new(16,3),3,8);
        parts.Bar(Carbon,5,new(18,2),new(20,-3),1.5f);
        parts.Bar(Carbon,5,new(21,1),new(22,-2),1.2f);
        for (int i=0;i<3;i++) parts.Bar(Iron,5,new(5+i*3,-3),new(6+i*3,0),1.4f);
        // Courier markings, inspection hatch and a reinforced engine collar.
        for (int i=0;i<2;i++) parts.Bar(Brass,4.4f,new(-10+i*2,2),new(-8+i*2,6),1.1f);
        parts.Plate(Iron,4.5f,1,new(-5,5),new(1,5),new(1,2),new(-5,2));
        parts.Bar(Carbon,4.8f,new(-4,3.5f),new(0,3.5f),.8f);
        parts.Bar(Iron,6.4f,new(-16,-4),new(-16,4),1.1f);
        for (int i=-1;i<=1;i++) parts.Bar(Iron,6.4f,new(-19,i*3),new(-16,i*3),.64f);
        parts.Bar(Carbon,4.7f,new(-16,8),new(-12,5),1.1f);
        parts.Bar(Brass,4.8f,new(-16,10),new(-14,8.5f),1.3f);
        parts.Bar(Iron,5.4f,new(3,1.5f),new(14,1.5f),.72f);
        parts.Bar(Alloy,5.3f,new(4,6.5f),new(9,6.5f),.65f);
        parts.Bar(Brass,5.4f,new(3,-4),new(13,-4),.85f);
        parts.Bar(Iron,5.5f,new(-12,-5),new(-13,-7),1.6f);
        parts.Bar(Alloy,5.7f,new(-15,-7),new(-10,-7),.9f);
        parts.Disc(Alloy,6.3f,new(-12,-3.8f),.58f);
        parts.Disc(Alloy,6.3f,new(-2,-.5f),.58f);
    }

    private void AnimateEquipment(float delta)
    {
        if (!_state.Settings.ReducedMotion) _equipmentTime += delta;
        float t = _equipmentTime;
        for (int i=0;i<3;i++)
            _contents[i].Scale = new(1,.62f+.12f*i+.12f*Mathf.Sin(t*1.6f+i*2),1);
        _machines[1].Rotation = Vector3.Back*(t*.48f);
        _machines[2].Rotation = new(0,t*.55f,.34f);
        _scanner.Position = new(0,12*Mathf.Sin(t*1.4f),0);
        _machines[4].Rotation = new(0,.33f*Mathf.Sin(t),0);
        _machines[4].Position = new(-3,(_cargo.Visible ? 3 : 0)+1.2f*Mathf.Sin(t*1.8f),0);
    }
}
