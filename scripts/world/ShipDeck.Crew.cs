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
            _models.Cowl(bot,default,new(18,12,10),ArmorDetails.Carbon);
            _models.Cowl(bot,new(0,4,0),new(19,6,11),color);
            _models.Hull(bot,new(2,0,6),new(8,2,2),GameUi.Cyan);
            for (int s=-1;s<=1;s+=2)
            {
                _models.Hull(bot,new(9*s,-3,0),new(4,7,6),ArmorDetails.Alloy,s*.31f);
                _models.Cowl(bot,new(10*s,-7,0),new(5,3,5),color);
            }
            var torch = new Node3D { Name = "Tool", Position = new(0,-5,0) };
            bot.AddChild(torch);
            _models.Hull(torch,new(0,-5,0),new(3,11,3),ArmorDetails.Iron);
            _models.Hull(torch,new(0,-11,0),new(5,3,4),GameUi.Amber);
        }
        for (int i=0;i<_crates.Length;i++)
        {
            var box = _crates[i] = new Node3D { Name = $"Freight{i}", Visible = false };
            _scene.AddChild(box);
            _models.Cowl(box,default,new(24,20,18),new Color("cd6b33"),profile:PlaceholderModels.Casting);
            for (int s=-1;s<=1;s+=2)
                _models.Box(box,new(s*7,0,0),new(3,21,19),ArmorDetails.Iron);
            _models.Box(box,new(0,0,9),new(6,6,2),GameUi.Cyan,.785f);
        }
        for (int i=0;i<_coils.Length;i++)
        {
            int s = i%2==0 ? -1 : 1;
            _coils[i] = _models.Hull(_machines[3],new(s*25,8-i/2*8,4),new(8,5,12),
                s<0 ? GameUi.Amber : GameUi.Cyan,s*.15f);
        }
    }

    private void DisplayTrophies(GameData d)
    {
        int cleared = GuardiansCleared(d);
        if (cleared>=3) CrewStation(MinerModel.Crew.Iva,Station.Bridge);
        if (cleared>=4) CrewStation(MinerModel.Crew.Pa,Station.Mining);
        if (cleared>=6) CrewStation(MinerModel.Crew.Ma,Station.Hangar);
        for (int i=0;i<_badges.Length;i++)
        {
            bool earned = d.Medals.Contains(Campaign.Guardians[i]);
            _badges[i].Visible = earned;
            if (!earned || _trophies[i]!=null) continue;
            var drone = new CombatDroneEnemy();
            drone.ConfigureBoss(true,1,i);
            var trophy = _trophies[i] = _models.For(drone);
            drone.Free();
            trophy.Name = $"Trophy{i}";
            trophy.Position = new(260+24*i,-77,-21);
            trophy.Scale = Vector3.One*.30f;
            _scene.AddChild(trophy);
            _models.Cowl(_scene,new(260+i*24,-89,-21),new(22,4,17),ArmorDetails.Alloy);
        }
        for (int i=0;i<_coils.Length;i++)
            _coils[i].Visible = (i%2==0 ? d.Armor : d.Reactor)>i/2;
    }

    private static int GuardiansCleared(GameData d) => d.Sector+(d.Objective==Campaign.Objectives ? 1 : 0);

    private void CrewStation(MinerModel.Crew who,Station station)
    {
        if (_family[(int)who]!=null) return;
        int x = X((int)station)-15;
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
            float x = 72+124*(4-Mathf.Abs(4-stop));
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
            float x = still ? 521+i*28 : Mathf.Lerp(657,472,Mathf.SmoothStep(0,2.6f,t));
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
