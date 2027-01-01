using Godot;
using static ArmorDetails;

public partial class ShipDeck
{
    private readonly Node3D[] _contents = new Node3D[3];
    private readonly ShaderMaterial _fluid = new() { Shader = GD.Load<Shader>("res://scripts/world/FoundryGlass.gdshader") };
    private readonly Node3D _cargo = new() { Name = "ReturnedCargo" };
    private readonly Node3D _away = new() { Name = "InTransit" };
    private readonly Node3D _scanner = new() { Name = "Scanner" };
    private readonly Node3D[,] _meters = new Node3D[2,GameState.MaxLevel];
    private MeshInstance3D _auger;
    private float _equipmentTime;

    private void BuildEquipment(Station station,int x,Color tint)
    {
        var bay = new Node3D { Name = Names[(int)station], Position = new(x,-236,-13) };
        _scene.AddChild(bay);
        var machine = _machines[(int)station] = new Node3D { Name = "Equipment" };
        bay.AddChild(machine);
        var glass = new StandardMaterial3D { AlbedoColor = tint.Darkened(.38f), EmissionEnabled = true,
            Emission = tint, EmissionEnergyMultiplier = 1.32f, Roughness = .24f };
        void Lit(Node3D parent,Vector3 p,Vector3 size,float angle=0)
        {
            var lamp = _models.Cowl(parent,p,size,tint,angle,profile:PlaceholderModels.Casting);
            lamp.MaterialOverride = glass;
            lamp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        using var frame = new ArmorDetails();
        using var parts = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            // The supply pipe behind each bay carries its station color at the couplings.
            float joint = s*BayWidth/2-ConsoleOffset;
            frame.Bar(Carbon,-13,new(0,54),new(joint,54),5,6);
            frame.Bar(Iron,-10,new(0,54),new(joint,54),2.6f,4);
            for (int j=0;j<3;j++)
                frame.Bar(j==0 ? tint : Alloy,-9,new(s*(24+j*14),51),new(s*(24+j*14),57),2,3);
            frame.Bar(Iron,11,new(s*6,-28),new(s*46,-28),5,3);
            frame.Bar(Carbon,12,new(s*8,-28),new(s*43,-28),3,2);
            frame.Grille(Iron,12.4f,1,new(s*19,-28),17,3.2f);
            frame.Bar(tint,13,new(s*33,-28),new(s*41,-28),1.3f);
            frame.Bar(Iron,1,new(s*36,-18),new(s*36,13),3,5);
            frame.Bar(Alloy,2,new(s*36,13),new(s*30,18),2);
            frame.Hinge(new(s*36,-14),2,2.3f);
            frame.Strip(tint,1,new(s*27,17),new(s*39,17),1);
            frame.Bar(tint,6,new(s*30,-22),new(s*43,-22),1.8f,5);
            frame.Disc(Alloy,7,new(s*45,-22),1.36f,3,Mark.Bolt);
            // The station color continues from the supply pipe around
            // both ends of the upright, clear of the four indicator lamps.
            foreach (int y in new[]{-17,15})
            {
                frame.Bar(Carbon,3,new(s*42,y),new(s*52,y),4,6);
                frame.Bar(tint,3.4f,new(s*42,y),new(s*52,y),1.7f,4);
                frame.Hinge(new(s*47,y),4,2.8f,3);
            }
            for (int i=0;i<4;i++)
            {
                var p = new Vector2(s*47,6-5*i);
                var half = new Vector2(1.8f,0);
                if (i<=(int)station) frame.Strip(tint.Darkened(.17f),6,p-half,p+half,1.9f);
                else frame.Bar(Iron,6,p-half,p+half,1.9f);
            }
            if (station!=Station.Hangar)
                for (int i=0;i<3;i++) frame.Bar(Iron,2,new(s*36,4-i*4),new(s*31,4-i*4),1.5f);
        }
        frame.Bar(Carbon,1,new(-35,-18),new(35,-18),4,6);
        if (station!=Station.Hangar) frame.Bar(Iron,-4,new(-30,15),new(30,15),1.4f,4);
        switch (station)
        {
            case Station.Mining:
                for (int i=0;i<3;i++)
                {
                    int a = (i-1)*20;
                    _models.Cowl(machine,new(a,0,0),new(16,31,9),Seal,finish:FinishMap.Carbon,
                        profile:PlaceholderModels.Vessel);
                    var liquid = _contents[i] = new Node3D { Name = $"Reservoir{i}", Position = new(a,-11,0) };
                    machine.AddChild(liquid);
                    var window = _models.Cowl(liquid,new(0,11,5),new(10,22,2),tint,profile:PlaceholderModels.LensShell);
                    window.Name = "SightGlass";
                    window.MaterialOverride = _fluid;
                    window.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    window.SetInstanceShaderParameter("tank",(float)i);
                    for (int s=-1;s<=1;s+=2)
                    {
                        _models.Cowl(machine,new(a,s*13,0),new(18,6,14),Iron,finish:FinishMap.Alloy,
                            profile:PlaceholderModels.Vessel);
                        frame.Bar(Brass,6,new(a+6*s,-11),new(a+6*s,11),1.5f,4);
                        frame.Bar(Brass,7.2f,new(a-6,s*13),new(a+6,s*13),1.2f,4);
                        frame.Hinge(new(a,s*13),7.5f,2.5f);
                    }
                    frame.Bar(Brass,5,new(a,14),new(a,18),4,3);
                    frame.Bar(Iron,7,new(a-4,17),new(a+4,17),2);
                    for (int j=-2;j<=2;j++)
                        frame.Bar(Alloy,6.4f,new(a-6,j*4),new(a-(j%2==0 ? 2.5f : 4),j*4),.85f,2);
                }
                frame.Bar(Iron,0,new(-20,16),new(20,16),3,4);
                break;
            case Station.Workshop:
                for (int i=0;i<12;i++)
                {
                    var dir = Vector2.FromAngle(i*Mathf.Tau/12);
                    parts.Bar(Brass,4,dir*11,dir*17,5,7);
                    parts.Bar(Alloy,4.2f,dir*13,dir*16,1.6f);
                    if (i%2==0) parts.Strip(tint,5,dir*9,dir*12,2.6f);
                    else parts.Disc(Brass,5,dir*10.5f,1.3f,1,Mark.Bolt);
                }
                parts.Disc(Iron,4.2f,default,13,7,Mark.Bezel);
                parts.Disc(Carbon,4.6f,default,8.4f,2);
                parts.Hinge(default,5,6);
                parts.Disc(tint,5.6f,default,2,1,Mark.Lens);
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Iron,2,new(s*28,-16),new(s*25,6),6,6);
                    frame.Bar(Carbon,3,new(s*28,-14),new(s*26,5),3);
                    frame.Bar(Alloy,4,new(s*28,-13),new(s*26,3),1.4f);
                    frame.Bar(Brass,5,new(s*28,-12),new(s*27,-6),3,2);
                    frame.Hinge(new(s*28,-15),4,3.5f);
                    frame.Bar(Brass,3,new(s*25,6),new(s*18,11),5,4);
                    frame.Hinge(new(s*25,6),4,4);
                    frame.Bar(Carbon,5,new(s*20,13),new(s*17,7),5,7);
                    Lit(bay,new(s*18,9,6),new(3,6,2),-s*.45f);
                }
                _models.Fit(machine,parts.Bake());
                break;
            case Station.Bridge:
                // Keep the orbit clear of the rear panel, including the
                // satellite on the far side of the globe.
                machine.Position = new(18,3.2f,12);
                machine.AddChild(new MeshInstance3D { Name = "Chart",
                    Mesh = new SphereMesh { Radius = 12, Height = 24, RadialSegments = 32, Rings = 16 },
                    MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/StarChart.gdshader") },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                machine.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 16, OuterRadius = 16.7f,
                    Rings = 48, RingSegments = 6 }, MaterialOverride = glass,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                parts.Solid(PlaceholderModels.Casting,new(16,0,0),new(4,3,3),Alloy,Brass);
                for (int s=-1;s<=1;s+=2)
                {
                    parts.Bar(Iron,1,new(16,s),new(16,s*5),2.5f,2);
                    parts.Strip(Brass,1.4f,new(16,s*2),new(16,s*4.5f),1.4f);
                }
                _models.Fit(machine,parts.Bake(),castShadow:false).Name = "Satellite";
                frame.Bar(Iron,5,new(6,-15),new(30,-15),5,8);
                frame.Bar(Brass,5.4f,new(10,-14),new(26,-14),1.4f,2);
                for (int s=-1;s<=1;s+=2) frame.Hinge(new(18+s*10,-15),5.6f,2);
                frame.TrimmedPlate(Iron,Brass,-2,5,new(-33,-11),new(-33,11),new(-30,14),
                    new(-7,14),new(-5,12),new(-5,-11));
                frame.Bar(Seal,-1.7f,new(-32,-.2f),new(-6,-.2f),20);
                for (int j=0;j<4;j++) frame.Bar(Iron,-1,new(-32,-5+j*4),new(-6,-5+j*4),.48f);
                frame.Bar(Carbon,1,new(-31,-14),new(-5,-14),5,7);
                frame.Grille(Iron,1.5f,2,new(-18,-14),20,4);
                Lit(bay,new(18,-12,4),new(15,1.5f,2));
                for (int i=0;i<5;i++)
                {
                    int h = 5+i*7%13;
                    int u = -29+5*i;
                    frame.Strip(tint,1,new(u,-8),new(u,h-8),2.5f);
                    frame.Bar(Alloy,1,new(u-1.4f,h-6.5f),new(u+1.4f,h-6.5f),.9f);
                }
                frame.Bar(Alloy,1,new(-32,-10),new(-7,-10),2);
                break;
            case Station.Upgrades:
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Brass,2,new(s*24,-16),new(s*24,16),9,6);
                    frame.Bar(Iron,2.4f,new(s*24,-15),new(s*24,16),8,4);
                    // Keep the three power fittings outside the five-step
                    // meters, independent of the size of the rotating assembly.
                    for (int i=0;i<3;i++)
                    {
                        var coil = _models.Cowl(bay,new(s*33,8-i*8,4),new(6,5,7),
                            s<0 ? GameUi.Amber : GameUi.Cyan,profile:PlaceholderModels.Casting);
                        coil.Name = (s<0 ? "Armor" : "Reactor")+i;
                        _coils[2*i+(s<0 ? 0 : 1)] = coil;
                    }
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
                parts.Disc(Iron,5,default,15,8,Mark.Bezel);
                parts.Disc(Carbon,6,default,12,3);
                for (int i=0;i<6;i++)
                {
                    float angle = i*Mathf.Tau/6;
                    var axis = Vector2.FromAngle(angle+.52f);
                    parts.Bar(Brass,6.5f,axis*11,axis*14,1.6f);
                    parts.Disc(Alloy,6.7f,axis*8,1);
                    var spoke = Vector2.FromAngle(angle)*9;
                    var offset = spoke.Orthogonal()*.41f;
                    parts.Strip(tint,7.4f,spoke-offset,spoke+offset,2.5f);
                }
                parts.Disc(Brass,7,default,5.8f,2,Mark.Bezel);
                parts.Disc(Seal,7.5f,default,4.8f);
                parts.Jewel(tint,7.7f,new(0,-4.6f),new(0,4.6f),8.4f,2.5f);
                _models.Fit(machine,parts.Bake());
                bay.AddChild(_scanner);
                Lit(_scanner,new(0,0,13),new(38,.65f,1));
                break;
            case Station.Hangar:
                for (int s=-1;s<=1;s+=2)
                {
                    frame.Bar(Iron,0,new(s*31,17),new(s*7,17),2,4);
                    frame.Bar(Brass,1,new(s*31,15.5f),new(s*7,15.5f),1);
                    frame.Bar(Carbon,2,new(s*30,17),new(s*30,10),5,6);
                    frame.Bar(Alloy,3,new(s*30,15),new(s*30,11),2);
                    frame.Bar(Iron,1,new(s*22,-17),new(s*28,-12),4,4);
                    frame.Bar(Alloy,2,new(s*29,-12),new(s*21,-12),2,4);
                    frame.Hinge(new(s*22,-17),3,2.4f);
                }
                _auger = ShipModels.Mount(_models,machine);
                bay.AddChild(_cargo);
                bay.AddChild(_away);
                // Seat the cargo at the front lip. From the tilted camera
                // the nearest corner of the engine passes over the left case.
                _cargo.Position = new(0,-3.5f,9);
                for (int i=-1;i<=1;i++)
                {
                    int u = i*12;
                    parts.Solid(PlaceholderModels.Casting,new(u,-12,5),new(11,8,7),new("d8682a"),Iron);
                    parts.Bar(Carbon,9.1f,new(u-3,-12),new(u+3,-12),6);
                    parts.Grille(Iron,9.43f,.66f,new(u,-12.65f),5.57f,3.45f);
                    parts.Strip(tint,9.57f,new(u-2,-10),new(u+2,-10),.85f);
                    for (int s=-1;s<=1;s+=2)
                    {
                        parts.Bar(Iron,9.5f,new(u+s*3.6f,-15.6f),new(u+s*3.6f,-8.4f),1.4f,8);
                        parts.Bar(Alloy,9.8f,new(u+s*2.6f,-9),new(u+s*4.66f,-9),1,1.6f);
                        parts.Bar(Carbon,9.8f,new(u+s*2.6f,-15),new(u+s*4.66f,-15),1.28f,1.6f);
                        Lit(_away,new(i*14,s*3,3),new(10,2,2),-s*.7f);
                    }
                }
                _models.Fit(_cargo,parts.Bake()).Name = "Canisters";
                break;
        }
        _models.Fit(bay,frame.Bake());
    }

    private void AnimateEquipment(float delta)
    {
        if (!_state.Settings.ReducedMotion) _equipmentTime += delta;
        float t = _equipmentTime;
        bool dim = _state.Settings.ReducedFlash;
        _fluid.SetShaderParameter("clock",dim ? 0f : t);
        _fluid.SetShaderParameter("dim",dim);
        _models.SetSalvageLight(t,_state.Settings);
        for (int i=0;i<3;i++)
            _contents[i].Scale = new(1,.62f+.12f*i+.12f*Mathf.Sin(t*1.6f+i*2),1);
        _machines[1].Rotation = Vector3.Back*(t*.48f);
        _machines[2].Rotation = new(0,t*.55f,.34f);
        _scanner.Position = new(0,12*Mathf.Sin(t*1.4f),0);
        _auger.Rotation = Vector3.Right*(t*1.36f);
        // Give the upgraded tail and drill room to turn above the cargo.
        float refit = (float)_state.Data.MiningShipLevel/GameState.MaxLevel;
        float lift = _cargo.Visible ? 3-.85f*refit : 0;
        _machines[4].Rotation = new(0,.33f*Mathf.Sin(t),0);
        _machines[4].Position = new(-3-refit,lift+(1.2f-.74f*refit)*Mathf.Sin(t*1.8f),3+7*refit);
    }
}
