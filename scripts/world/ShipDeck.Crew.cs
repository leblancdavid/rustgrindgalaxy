using Godot;

public partial class ShipDeck
{
    private readonly Node3D[] _bots = new Node3D[2], _trophies = new Node3D[Campaign.Last+1];
    private readonly Node3D[] _crates = new Node3D[3], _coils = new Node3D[6];
    private readonly MinerModel[] _family = new MinerModel[3];
    private float _unloadedAt = -100;
    private string _radio = "";
    private (string Call, string Reply) _delivery;

    private void BuildServiceDeck()
    {
        for (int i=0;i<_bots.Length;i++)
        {
            var bot = _bots[i] = new Node3D { Name = $"Mechanic{i}" };
            _scene.AddChild(bot);
            var color = i==0 ? GameUi.Amber : GameUi.Cyan;
            _models.Cowl(bot,default,new(18,12,10),ArmorDetails.Carbon).PrintPanel(end:PanelPrint.Vent);
            _models.Cowl(bot,new(0,4,0),new(19,6,11),color,finish:FinishMap.Armor)
                .PrintPanel(PanelPrint.Shoulder,top:PanelPrint.Engine);
            using var fittings = new ArmorDetails(paired:true);
            fittings.Bar(ArmorDetails.Alloy,5.3f,new(-1,-.4f),new(7,-.4f),5.2f,3);
            fittings.Bar(ArmorDetails.Seal,5.6f,new(-1,-.4f),new(7,-.4f),4.3f,2);
            fittings.Strip(GameUi.Cyan,6,new(.2f,-.4f),new(2.6f,-.4f),1.5f);
            fittings.Disc(GameUi.Cyan,6,new(5,-.4f),1.85f,1,ArmorDetails.Mark.Lens);
            fittings.Grille(ArmorDetails.Iron,5.4f,2,new(-4.4f,-1),4.2f,3.2f);
            fittings.Bar(ArmorDetails.Iron,4,new(-6,4),new(-7,10),1.1f,3);
            fittings.Disc(ArmorDetails.Brass,4.4f,new(-7,10),1.5f,3);
            fittings.Bar(ArmorDetails.Alloy,5.18f,new(-3.5f,-4),new(4,-4),1.1f,3);
            for (int s=-1;s<=1;s+=2)
            {
                _models.Hull(bot,new(9*s,-3,0),new(4,7,6),ArmorDetails.Alloy,s*.31f);
                _models.Cowl(bot,new(10*s,-7,0),new(5,3,5),color,profile:PlaceholderModels.Vessel);
                fittings.Hinge(new(9*s,-3),3.7f,2.1f);
                fittings.Bar(ArmorDetails.Carbon,2.6f,new(8.4f*s,-8.52f),new(11.6f*s,-8.52f),1.1f,5.2f);
            }
            _models.Fit(bot,fittings.Bake());
            var torch = new Node3D { Name = "Tool", Position = new(0,-5,0) };
            bot.AddChild(torch);
            _models.Cowl(torch,new(0,-5,0),new(3,11,3),ArmorDetails.Iron,profile:PlaceholderModels.Vessel);
            _models.Cowl(torch,new(0,-11,0),new(5,4,5),GameUi.Amber,profile:PlaceholderModels.Bracer)
                .PrintPanel(PanelPrint.Vent);
            _models.Cowl(torch,new(0,-13.5f,0),new(2.4f,2,2.4f),GameUi.Cyan);
        }
        // Freight crosses the window in three trips. The strap, latch and
        // courier badge all travel with the case, using one shared mesh.
        using var crate = new ArmorDetails();
        crate.Solid(PlaceholderModels.Casting,default,new(24,20,18),new("f28b42"),new("a74f31"));
        for (int s=-1;s<=1;s+=2)
        {
            crate.Bar(ArmorDetails.Iron,9.6f,new(s*8.6f,-10),new(s*8.6f,10),3,19.2f);
            crate.Bar(ArmorDetails.Brass,10,new(s*8.6f,-3),new(s*8.6f,3),3.4f,1);
            crate.Disc(ArmorDetails.Alloy,10.2f,new(s*8.6f,0),1.3f,1,ArmorDetails.Mark.Bolt);
        }
        crate.Panel(ArmorDetails.Carbon,9.4f,2,ArmorDetails.Mark.Courier,default,new(6,3.6f),
            new(-6.5f,5),new(6.5f,5),new(6.5f,-5),new(-6.5f,-5));
        crate.Jewel(GameUi.Cyan,9.7f,new(0,-2.5f),new(0,2.5f),3.2f,1.2f);
        var freight = crate.Bake();
        for (int i=0;i<_crates.Length;i++)
        {
            var box = _crates[i] = _models.Fit(_scene,freight);
            box.Name = $"Freight{i}";
            box.Visible = false;
        }
    }

    private Node3D Trophy(int sector)
    {
        // Keep the silhouettes separate against the planet. Reuse the stamp
        // from the armor above each miniature, with the shelf in the same draw.
        using var stand = new ArmorDetails();
        var brass = ArmorDetails.Brass;
        var iron = ArmorDetails.Iron;
        var dark = ArmorDetails.Carbon;
        var accent = PlaceholderModels.TrophyLight(sector);
        stand.Bar(iron,-4,new(0,-31),new(0,-10),4,4);
        stand.Bar(dark,-3.6f,new(0,-31),new(0,-11),2.25f);
        stand.Bar(brass,-3.4f,new(-3,-28),new(3,-28),1.1f,5);
        stand.TrimmedPlate(iron,brass,-5,3,new(-11,-11),new(-11,10),new(-6,15),
            new(6,15),new(11,10),new(11,-11));
        stand.Plate(dark,-4.65f,1,new(-10.3f,-11),new(-10.3f,9.65f),new(-6,14),
            new(6,14),new(10.3f,9.65f),new(10.3f,-11));
        var medal = new Vector2(0,19);
        stand.Disc(brass,-3,medal,8.45f,3);
        stand.Disc(iron,-2.5f,medal,7.64f,1,(ArmorDetails.Mark)SurfaceMaps.GuardianSeal(sector));
        stand.TrimmedPlate(iron,brass,7,14,new(-11,-10),new(11,-10),new(11,-12),
            new(8,-15),new(-8,-15),new(-11,-12));
        stand.Bar(dark,7.24f,new(-7,-12.4f),new(7,-12.4f),2.8f);
        stand.Strip(accent,7.5f,new(-4,-12.4f),new(4,-12.4f),1.15f);
        foreach (int s in new[]{-1,1})
        {
            stand.Bar(brass,-4.3f,new(s*10.3f,9.5f),new(s*6,13.8f),.96f);
            stand.Disc(ArmorDetails.Alloy,7.4f,new(s*8.28f,-12.05f),.97f,1,ArmorDetails.Mark.Bolt);
        }
        var display = _models.Fit(_scene,stand.Bake(),castShadow:false);
        display.Name = $"Trophy{sector}";
        int x = sector<3 ? -92+sector*24 : 44+(sector-3)*24;
        display.Position = new(X((int)Station.Bridge)+x,-128,-21);
        var drone = new CombatDroneEnemy();
        drone.ConfigureBoss(true,1,sector);
        var miniature = (WardenRig)_models.For(drone);
        drone.Free();
        miniature.Scale = Vector3.One*.244f;
        foreach (var lens in miniature.Lenses) lens.Hide();
        // At this size the moving shadow map obscures the fine inlays.
        foreach (var part in miniature.FindChildren("*","GeometryInstance3D",true,false))
            ((GeometryInstance3D)part).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        display.AddChild(miniature);
        return display;
    }

    private void DisplayTrophies(GameData d)
    {
        int cleared = GuardiansCleared(d);
        if (cleared>=3) CrewStation(MinerModel.Crew.Iva,Station.Bridge);
        if (cleared>=4) CrewStation(MinerModel.Crew.Pa,Station.Mining);
        if (cleared>=6) CrewStation(MinerModel.Crew.Ma,Station.Hangar);
        for (int i=0;i<_trophies.Length;i++)
        {
            bool earned = d.Medals.Contains(Campaign.Guardians[i]);
            if (_trophies[i]!=null) _trophies[i].Visible = earned;
            else if (earned) _trophies[i] = Trophy(i);
        }
        for (int i=0;i<_coils.Length;i++)
            _coils[i].Visible = (i%2==0 ? d.Armor : d.Reactor)>i/2;
    }

    private static int GuardiansCleared(GameData d) => d.Sector+(d.Objective==Campaign.Objectives ? 1 : 0);

    private void CrewStation(MinerModel.Crew who,Station station)
    {
        if (_family[(int)who]!=null) return;
        int x = X((int)station);
        var miner = _family[(int)who] = new MinerModel(_scene,_models,who);
        miner.Frame.Position = new(x,-128,-45);
        miner.Frame.Scale *= .86f;
        _scene.AddChild(new OmniLight3D { Position = new(x-14,-108,-19), LightColor = new("ffdbb5"),
            OmniRange = 62, LightEnergy = 1.45f, LightSpecular = .28f });
        _models.Cowl(_scene,new(x,-151,-40),new(74,7,32),ArmorDetails.Iron,profile:PlaceholderModels.Casting);
        _models.Cowl(_scene,new(x,-141,-33),new(54,14,9),GameUi.Ink,profile:PlaceholderModels.Casting)
            .PrintPanel(PanelPrint.Vent);
        for (int side=-1;side<=1;side+=2)
            _models.Box(_scene,new(x+side*18,-140,-28),new(8,2,2),miner.Paint);
        _scene.AddChild(new Label3D { Text = who.ToString().ToUpperInvariant(), Font = GameUi.Italic,
            PixelSize = .18f, FontSize = 42, Position = new(x,-141,-27), Modulate = GameUi.Cream });
    }

    internal void Unload()
    {
        _unloadedAt = _time;
        var d = _state.Data;
        bool even = d.CompletedMissionCount%2 == 0;
        // The crew can change before the next sector opens. Start speaking
        // on the ride home from the guardian that freed each miner.
        int cleared = GuardiansCleared(d);
        _delivery = cleared switch
        {
            6 when d.Prestige == 0 || even => ("Ma / You left the porch light on, Ren.",
                "Ren / I wanted you to see the house from orbit."),
            >=4 when d.Sector == 3 || d.CompletedMissionCount%3 == 0 => ("Pa / That left coil pulls a little. Want me to straighten it?",
                "Ren / Leave it. That’s how I turn."),
            >=3 when even => ("Iva / Your coil’s still hot. Did you race the shuttle?", "Ren / Beat it by half a board."),
            >=3 => ("Ren / That little mechanic keeps stealing my bolts.", "Iva / Check your board. It fixed the clamp."),
            _ when d.CompletedMissionCount > 1 => (even ? "Dock crew / Cargo on the belt. Mind the forks." :
                "Ren / Leave the blue crate by my bunk.", ""),
            _ => ("","")
        };
    }

    private void ServiceDeck()
    {
        bool still = _state.Settings.ReducedMotion;
        for (int i=0;i<_bots.Length;i++)
        {
            var bot = _bots[i];
            float t = _equipmentTime*.34f+i*2;
            float trip = Mathf.PosMod(t,8);
            float stop = Mathf.Floor(trip)+Mathf.SmoothStep(.27f,.97f,trip%1);
            // Move the service stops beside occupied consoles. The mechanics
            // pass behind the crew and nameplates on the way to the next bay.
            float x = X(0)+BayWidth*(4-Mathf.Abs(4-stop));
            foreach (var miner in _family)
                if (miner!=null) x += 14*(1-Mathf.SmoothStep(16,72,Mathf.Abs(x-miner.Frame.Position.X)));
            bot.Position = new(x,-112-19*i+3*Mathf.Sin(8*t),_family[0]==null ? -24+i*14 : -68-i*14);
            bot.Rotation = new(0,trip>=4 ? Mathf.Pi : 0,.08f*Mathf.Sin(t*9));
            bot.GetNode<Node3D>("Tool").Rotation = Vector3.Back*(.45f*Mathf.Sin(t*16));
        }
        float elapsed = _time-_unloadedAt;
        for (int i=0;i<_family.Length;i++)
        {
            if (_family[i] is not { } miner) continue;
            float look = Mathf.Clamp((_player.Position.X-miner.Frame.Position.X)/180,-.55f,.55f);
            float wave = still ? 0 : Mathf.SmoothStep(0,.55f,elapsed-i*.25f)*(1-Mathf.SmoothStep(2,3,elapsed));
            miner.Pose(_equipmentTime+i,look,wave);
        }
        for (int i=0;i<_crates.Length;i++)
        {
            var box = _crates[i];
            float t = elapsed-i*.75f;
            box.Visible = elapsed<5 && (still || t is >=0 and <3.2f);
            if (!box.Visible) continue;
            // Freight crosses the viewing window on the way from the Hangar to the Bridge lift.
            float lift = X((int)Station.Bridge)+118;
            float x = still ? lift+i*28 : Mathf.Lerp(X((int)Station.Hangar)+88,lift,Mathf.SmoothStep(0,2.6f,t));
            box.Position = new(x,still ? -267 : -267-47*Mathf.SmoothStep(2.6f,3.2f,t),14);
        }
        var d = _state.Data;
        string line = elapsed switch
        {
            >=.8f and <3.8f => _delivery.Call,
            >=4 and <7 => _delivery.Reply,
            _ => ""
        };
        if (_radio==line) return;
        _radio = line;
        if (line.Length>0) _state.Sounds.Transmission(this,line,d.Sector,d.Objective);
        QueueRedraw();
    }
}
