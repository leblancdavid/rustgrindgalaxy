using Godot;

// The area or mission owns the item. Only this collision-free model survives collection.
internal partial class PickupModel : Node3D
{
    internal Color Tint;
    internal bool Scrap;
    internal MeshInstance3D Glow;
    private bool _pulling;
    private Vector3 _offset;
    private float _age, _pullTime;
    private float _reveal;
    private bool _fitScan;
    private Vector2 _scanRange = new(-14,14);
    internal ModuleRarity Quality;
    private ShaderMaterial _transport;

    internal void Follow(Vector3 last, float time, float dt, bool steady, bool pulling, CombatFeedback feedback)
    {
        float phase = steady ? 0 : time*3 + Position.X*.018f;
        Position += Vector3.Up * (4 + 2*Mathf.Sin(phase));
        // Keep the bolt and star readable throughout the turn.
        float turn = Scrap ? .55f*Mathf.Sin(phase) : .56f*Mathf.Sin(phase*.74f);
        Rotation = steady ? Vector3.Zero : new(0,turn,.13f*Mathf.Sin(phase));
        if (pulling && !steady)
        {
            // A little trailing distance keeps the pull legible on fast passes.
            if (_pulling) Position += (last-Position).LimitLength(26)*Mathf.Exp(-19*dt);
            feedback.Tractor(Position,Tint);
        }
        _pulling = pulling && !steady;
    }

    internal void Capture(Vector3 pack)
    {
        _offset = Position - pack;
        _pullTime = Mathf.Clamp(_offset.Length() * .004f, .07f, .17f);
    }

    internal void Reveal(Vector3 origin, Vector3 pack)
    {
        _reveal = .85f;
        _fitScan = true;
        _offset = (origin-pack).LimitLength(130);
        Position = pack + _offset;
    }

    internal bool Absorb(Vector3 pack, float dt, Shader shader, CombatFeedback feedback, GameSettings settings)
    {
        // Hold the silhouette above the rider for a beat even on a fast pass.
        if (_reveal > 0)
        {
            _reveal -= dt;
            float t = settings.ReducedMotion ? 1 : 1 - Mathf.SmoothStep(.42f,.85f,_reveal);
            Position = pack + _offset.Lerp(new(0,54,10),t);
            float flourish = Quality>=ModuleRarity.Legendary ? Mathf.Tau*Mathf.SmoothStep(0,1,t) : 0;
            Rotation = new(0,settings.ReducedMotion ? 0 : .44f*Mathf.Sin(7*_reveal)+flourish,.12f);
            if (!settings.ReducedMotion)
                Scale = Vector3.One*(1+.055f*(int)Quality*Mathf.Sin(t*Mathf.Pi));
            if (_reveal > 0) return true;
            Capture(pack);
        }
        if (settings.ReducedMotion) return false;
        _age += dt;
        float scan = Mathf.Max(0, (_age-_pullTime)/.22f);
        if (scan >= 1 || Position.DistanceSquaredTo(pack) > 150*150) return false;

        // Follow the posed backpack through jumps, turns and flips.
        float pull = Mathf.SmoothStep(0,_pullTime+.085f,_age);
        var p = pack + _offset*(1-pull) + Vector3.Up*(8*Mathf.Sin(Mathf.Pi*pull));
        var camera = GetViewport().GetCamera3D();
        Position = p.Lerp(MissionView3D.AtDepth(camera,p,15),Mathf.SmoothStep(0,.08f,_age));
        Glow.Transparency = Mathf.SmoothStep(0,.55f,scan);
        if (scan > 0)
        {
            if (_transport == null)
            {
                _transport = new ShaderMaterial { Shader = shader };
                var rgb = Tint.SrgbToLinear();
                _transport.SetShaderParameter("tint",new Vector3(rgb.R,rgb.G,rgb.B));
                // Once a reward has finished turning, fit the sweep to its final
                // pose. The shader's default range covers ordinary ore and scrap.
                var view = _fitScan ? new Transform3D(camera.GlobalBasis.Transposed()*GlobalBasis,default) : default;
                var bounds = new Aabb();
                foreach (MeshInstance3D part in GetChildren())
                {
                    if (part == Glow) continue;
                    if (_fitScan) bounds = bounds.Merge(view*part.Transform*part.GetAabb());
                    part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    part.MaterialOverride = _transport;
                }
                // Leave room for the three pixels of noise at either edge.
                if (_fitScan) _scanRange = new(bounds.Position.Y-3,bounds.End.Y+3);
                _transport.SetShaderParameter("scan_range",_scanRange);
            }
            _transport.SetShaderParameter("dim",settings.ReducedFlash);
            _transport.SetShaderParameter("sweep",new Vector4(Position.X,Position.Y,Position.Z,scan));
        }
        feedback.Tractor(Position,Tint,scan,Mathf.Lerp(_scanRange.X,_scanRange.Y,scan));
        return true;
    }
}

public sealed partial class PlaceholderModels
{
    private static ArrayMesh _moduleRails, _chipRails;

    private static ArrayMesh CarrierRails(bool chip)
    {
        using var rails = new ArmorDetails(paired:true);
        if (chip)
        {
            rails.Disc(ArmorDetails.Seal,7.96f,default,8.04f,2);
            rails.Disc(ArmorDetails.Brass,8.16f,default,7.65f,.65f,ArmorDetails.Mark.Bezel);
            rails.Disc(ArmorDetails.Carbon,8.38f,default,6.94f,.76f);
        }
        for (int s=-1;s<=1;s+=2)
        {
            rails.Grille(ArmorDetails.Iron,6.32f,1.6f,new(s*15.16f,0),3.56f,6.78f);
            for (int t=-1;t<=1;t+=2)
            {
                var pin = new Vector2(s*14.9f,t*6.27f);
                rails.Disc(ArmorDetails.Seal,6.18f,pin,1.59f,2);
                rails.Disc(ArmorDetails.Alloy,6.41f,pin,1.19f,.64f,ArmorDetails.Mark.Bolt);
                rails.Bar(ArmorDetails.Brass,6.57f,new(s*12.8f,t*8.6f),new(s*10.04f,t*10.87f),.92f,3.2f);
            }
        }
        return rails.Bake();
    }

    // A portable socket carrier. The three inlays use the actual trigger
    // order; even empty practice copies have an identifiable module shape.
    internal PickupModel ModuleCase(ModuleInstance module,SubmoduleItem loose)
    {
        var color = loose!=null ? EquipmentArt.Mineral(loose.Mineral) : EquipmentArt.Accent(module);
        var root = new PickupModel { Name = "ModuleCase", Tint = color, Quality = loose?.Quality ?? module.Rarity };
        root.Glow = SalvageGlow(root,color,52,44);
        Cowl(root,default,new(30,25,9),ArmorDetails.Carbon,profile:Casting)
            .PrintPanel(top:PanelPrint.Engine);
        var rails = loose==null ? _moduleRails ??= CarrierRails(false) : _chipRails ??= CarrierRails(true);
        Fit(root,rails).Name = "Rails";
        for (int side=-1;side<=1;side+=2)
        {
            Cowl(root,new(0,0,side*4.4f),new(26,21,4),ArmorDetails.Alloy,profile:Casting);
            Cowl(root,new(0,0,side*6),new(24.6f,19,3),new("293747"),profile:LensShell)
                .PrintPanel(PanelPrint.Circuit);
            void Inset(MineralType mineral,float x,float depth,Vector3 scale)
            {
                var stone = MineralInset(root,mineral);
                stone.Position = new(x*side,0,side*depth);
                stone.Scale = scale;
                if (side<0) stone.RotateY(Mathf.Pi);
            }
            if (loose!=null)
                Inset(loose.Mineral,0,8.55f,new(.9f,.9f,.53f));
            else
            {
                foreach (var trigger in System.Enum.GetValues<TrickTrigger>())
                {
                    SubmoduleItem socket = null;
                    module.Trick?.Slots.TryGetValue(trigger,out socket);
                    float x = ((int)trigger-1)*7.2f;
                    Cowl(root,new(x*side,0,side*7.5f),new(6.54f,12.04f,2),ArmorDetails.Carbon,profile:Casting)
                        .PrintPanel(PanelPrint.Socket);
                    if (socket!=null) Inset(socket.Mineral,x,8.6f,new(.4f,.53f,.39f));
                }
            }
            Cowl(root,new(side*15,0,0),new(5,19,12),color,profile:Casting).PrintPanel(end:PanelPrint.Vent);
            for (int n=0;n<=(int)root.Quality;n++)
                Hull(root,new((n-(int)root.Quality*.5f)*3.5f,side*12.5f,0),new(2.4f,2.7f,8),color);
        }
        return root;
    }

    internal PickupModel GearDrop(GearItem item)
    {
        var tint = EquipmentArt.Mineral(item.Gear.Mineral);
        var root = new PickupModel { Name = item.Type+"Drop", Tint = tint, Quality = item.Rarity };
        root.Glow = SalvageGlow(root,tint,65,55);
        var trim = ArmorDetails.Alloy;
        var dark = ArmorDetails.Carbon;
        switch (item.Type)
        {
            case ModuleType.Visor:
                Cowl(root,new(0,-.53f,0),new(35,13.85f,13),dark,profile:LensShell).PrintPanel(end:PanelPrint.Vent);
                var crown = Cowl(root,new(0,6.42f,0),new(31,4.25f,14.5f),tint,0,FinishMap.Armor,Helmet);
                crown.PrintPanel(top:PanelPrint.Crown);
                crown.SetInstanceShaderParameter("courier_bands",new Vector2(-.15f,.126f));
                Cowl(root,new(0,-6.3f,0),new(29,3.13f,12),ArmorDetails.Iron,profile:Breastplate);
                var lens = Cowl(root,default,RiderModel.DropLens(item.Gear.Mineral),tint,profile:LensShell);
                lens.Name = "Glass";
                var glass = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Visor.gdshader") };
                glass.SetShaderParameter("mineral",tint);
                lens.MaterialOverride = glass;
                Fit(root,RiderModel.DropFrame(item)).Name = "Brow";
                break;
            case ModuleType.Hull:
                Cowl(root,new(0,-2,0),new(19,22.64f,13.5f),dark,finish:FinishMap.Canvas);
                Cowl(root,new(0,11.61f,0),new(15,2.53f,12),ArmorDetails.Iron,profile:Collar);
                Cowl(root,new(0,12.84f,0),new(12.75f,1.21f,10),dark,profile:Collar).PrintPanel(top:PanelPrint.Bezel);
                Cowl(root,new(0,3.8f,0),new(24,16,17),tint,0,FinishMap.Armor,Breastplate)
                    .PrintPanel(PanelPrint.Parcel,PanelPrint.Vent).Name = "Breastplate";
                foreach (int side in new[] { -1,1 })
                {
                    Cowl(root,new(13.54f*side,8,0),new(10.8f,10,13),trim,-side*.4f,profile:ShoulderCap)
                        .PrintPanel(PanelPrint.Shoulder,PanelPrint.Unit);
                    var cuff = Cowl(root,new(7.56f*side,-6.6f,0),new(7.61f,13.6f,15),tint,-side*.32f,
                        FinishMap.Armor,Bracer);
                    cuff.PrintPanel(PanelPrint.Vent,PanelPrint.Shoulder);
                    cuff.SetInstanceShaderParameter("courier_bands",new Vector2(.22f*side,.2f));
                }
                Fit(root,RiderModel.DropFrame(item)).Name = "Shoulders";
                break;
            case ModuleType.Board:
                var field = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/EnergyBoard.gdshader") };
                field.SetShaderParameter("mineral",tint);
                field.SetShaderParameter("opacity",1f);
                field.SetShaderParameter("power",.55f);
                root.AddChild(new MeshInstance3D { Mesh = RiderModel.DropBoard(item,field), MaterialOverride = field,
                    Rotation = new(.45f,0,.27f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                break;
        }
        return root;
    }

    internal readonly Shader Transport = GD.Load<Shader>("res://scripts/world/Transport.gdshader");
    private readonly ShaderMaterial _salvageGlow = new() {
        Shader = GD.Load<Shader>("res://scripts/world/SalvageGlow.gdshader")
    };

    internal void SetSalvageLight(float time, GameSettings settings)
    {
        _salvageGlow.SetShaderParameter("clock",settings.ReducedMotion || settings.ReducedFlash ? 0 : time);
        _salvageGlow.SetShaderParameter("dim",settings.ReducedFlash);
        _gem.SetShaderParameter("dim",settings.ReducedFlash);
    }

    private MeshInstance3D SalvageGlow(Node3D parent, Color tint, float width, float height, float y = 0)
    {
        var glow = new MeshInstance3D {
            Name = "Halo", Mesh = _halo, MaterialOverride = _salvageGlow,
            Scale = new(width,height,1), Position = Vector3.Up*y,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(glow);
        var rgb = tint.SrgbToLinear();
        glow.SetInstanceShaderParameter("tint",new Vector3(rgb.R,rgb.G,rgb.B));
        return glow;
    }
}
