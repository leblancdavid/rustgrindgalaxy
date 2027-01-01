using Godot;

public partial class ShipDeck
{
    private static readonly string[] Jobs = { "Craft chips & tools", "Tune tricks & chips", "Probes & missions",
        "Ship upgrades", "Mining ship & drills" };
    private const int MapStep = 170, MapLeft = (960-BayCount*MapStep)/2;
    private readonly Button[] _stops = new Button[BayCount], _consoles = new Button[BayCount];
    private Button _use, _inventory, _stats, _pause;
    private Station? _destination;
    private float _marker, _arrival;
    private bool _grounded;
    internal event System.Action<Station> StationRequested;
    internal event System.Action<bool> InventoryRequested;
    internal event System.Action PauseRequested;
    private bool OnDeck => _player.IsOnFloor() && !_player.IsRecovering && !_player.IsGrinding;
    private bool Preview(int i) => _state.Settings.Pad < 0 && !_stops[i].Disabled &&
        (_stops[i].IsHovered() || _destination == null && _consoles[i].IsHovered());

    private void BuildNavigation()
    {
        // Mouse targets have no keyboard focus: arrows and A still belong to the board.
        Button Target(string name,string label,System.Action pressed)
        {
            var button = new Button { Name = name, AccessibilityName = label, SelfModulate = Colors.Transparent,
                FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            button.Pressed += pressed;
            button.MouseEntered += QueueRedraw;
            button.MouseExited += QueueRedraw;
            AddChild(button);
            return button;
        }
        for (int i=0;i<Names.Length;i++)
        {
            var station = (Station)i;
            string label = $"{Names[i]}: {Jobs[i]}";
            void Select()
            {
                if (Nearby == station) StationRequested?.Invoke(station);
                else Travel(station);
            }
            _consoles[i] = Target(Names[i]+"Console",label,Select);
            var stop = _stops[i] = Target(Names[i]+"Stop",label,Select);
            stop.Disabled = true;
            stop.Position = new(MapLeft+MapStep*i,466);
            stop.Size = new(MapStep,68);
        }
        _use = Target("UseStation","Use station",() => { if (Nearby is { } s) StationRequested?.Invoke(s); });
        _use.Position = new(166,422);
        _use.Size = new(628,38);
        _inventory = Target("Bag","Inventory",() => InventoryRequested?.Invoke(false));
        _stats = Target("Stats","Stats",() => InventoryRequested?.Invoke(true));
        _pause = Target("Menu","Menu",() => PauseRequested?.Invoke());
    }

    internal bool TravelShortcut(InputEvent e)
    {
        int step = e switch
        {
            InputEventKey { Pressed:true, Echo:false, Keycode:Key.Tab } key => key.ShiftPressed ? -1 : 1,
            InputEventJoypadMotion when Input.IsActionJustPressedByEvent("menu_side",e) => -1,
            InputEventJoypadMotion when Input.IsActionJustPressedByEvent("menu_inspect",e) => 1,
            _ => 0
        };
        if (step == 0 || !OnDeck) return false;
        // Repeated taps advance from the chosen stop even before Ren gets there.
        float from = (_player.Position.X-X(0))/BayWidth;
        int next = (_destination ?? Nearby) is { } stop ? (int)stop+step :
            step > 0 ? Mathf.CeilToInt(from) : Mathf.FloorToInt(from);
        Travel((Station)Mathf.PosMod(next,Names.Length));
        return true;
    }

    private void Travel(Station station)
    {
        if (!OnDeck || _destination == station) return;
        _destination = station;
        Nearby = null;
        _state.Sounds.Play(GameAudio.Cue.Click,-3);
        QueueRedraw();
    }

    private void CancelTravel()
    {
        if (_destination == null) return;
        _destination = null;
        QueueRedraw();
    }

    // Called before the usual MoveAndSlide. Steering and charging a jump take over immediately.
    internal bool SteerToStation(ref float speed,float direction,float delta)
    {
        if (_destination is not { } station) return false;
        if (direction != 0 || Input.IsActionPressed("ride_jump"))
        {
            CancelTravel();
            return false;
        }
        float remaining = X((int)station)-_player.Position.X;
        if (Mathf.Abs(remaining)<.1f)
        {
            speed = 0;
            CancelTravel();
            return true;
        }
        const float brake = 1850;
        float target = Mathf.Min(375,Mathf.Sqrt(2*brake*Mathf.Abs(remaining)));
        speed = Mathf.MoveToward(speed,Mathf.Sign(remaining)*target,brake*delta);
        if (Mathf.Abs(speed*delta)>Mathf.Abs(remaining) && speed*remaining>0) speed = remaining/delta;
        return true;
    }

    private void UpdateNavigation(float dt)
    {
        bool grounded = OnDeck;
        if (_grounded != grounded)
        {
            _grounded = grounded;
            if (!_grounded) CancelTravel();
            foreach (var stop in _stops) stop.Disabled = !_grounded;
            QueueRedraw();
        }
        float marker = Mathf.Clamp((_player.Position.X-X(0))/BayWidth,0,Names.Length-1);
        int i = Mathf.RoundToInt(marker);
        // The two end bays stay in reach all the way to their outer wall.
        Station? near = _grounded && _destination == null && Mathf.Abs(marker-i)*BayWidth<=92 ? (Station)i : null;
        if (near != Nearby)
        {
            Nearby = near;
            _arrival = _time;
            if (near != null && _time > .35f)
                _state.Sounds.Play(GameAudio.Cue.Focus,2,.84f+.09f*i);
            QueueRedraw();
        }
        if (_marker != marker) { _marker = marker; QueueRedraw(); }
        _use.Visible = near != null;
        GuideLights();
        for (int n=0;n<Names.Length;n++)
        {
            var hit = _consoles[n];
            // Cover the overhead sign, both machines and the illuminated pad on the floor.
            var a = _camera.UnprojectPosition(new(X(n)-110,-184,-14));
            var b = _camera.UnprojectPosition(new(X(n)+110,-278,64));
            var bounds = new Rect2(a,b-a).Intersection(new(0,36,960,386));
            hit.Visible = _grounded && bounds.HasArea();
            if (hit.Visible) { hit.Position = bounds.Position; hit.Size = bounds.Size; }
            UpdateBay(n,dt);
        }
    }

    private string StationHint(Station s)
    {
        var d = _state.Data;
        var settings = _state.Settings;
        return s switch
        {
            Station.Mining when !d.WorkshopUnlocked => d.CompletedMissionCount == 0
                ? "Preview recipes   ·   Unlock at Augments after one clear" : "Unlock crafting for free at Augments",
            Station.Mining => "Craft chips, extractors, installers and tuners",
            Station.Workshop when !d.WorkshopUnlocked && d.CompletedMissionCount == 0 =>
                "Equip gear   ·   Extract once to unlock upgrades",
            Station.Workshop when !d.WorkshopUnlocked => settings.MenuKey(Key.F,JoyButton.X) is { Length:>0 } key
                ? $"Press [{key}] on a trick to unlock crafting and Rocket Kick" : "Select a trick and choose Unlock upgrades",
            Station.Workshop => "Equip gear, tune tricks and install chips",
            Station.Bridge when d.CampaignVersion > 0 && d.CompletedMissionCount == 0 =>
                d.Discoveries.Count == 0 ? "Trace the Iron Vow   ·   First probe free" : "Choose your first landing",
            Station.Bridge when d.CampaignVersion > 0 && d.CompletedMissionCount == 1 &&
                d.Inventory.Exists(g => g.Name == "Nose grab" && !d.TrickKeys.ContainsValue(g.Id)) =>
                $"Missions   ·   Equip Nose grab in Inventory [{settings.InventoryHint}]",
            Station.Bridge when d.CampaignVersion > 0 && !d.WorkshopUnlocked && d.CompletedMissionCount <= 3 =>
                "Missions   ·   Visit Augments for Rocket Kick",
            Station.Bridge => "Launch missions, send probes or play Arcade",
            Station.Upgrades => $"Permanent upgrades   ·   Hull {d.HullLevel}/{GameState.MaxLevel}   Ollie {d.OllieLevel}/{GameState.MaxLevel}",
            _ when _state.ExpeditionReady => $"Unload {d.ExpeditionYield} minerals from the mining ship",
            _ when _away.Visible => "Mining in progress   ·   Extract once to recall ship",
            _ when d.Discoveries.Count == 0 => "Discover a destination at the Bridge to send a ship",
            _ => "Dispatch a mining ship or deploy drills"
        };
    }

    private void DrawNavigation()
    {
        var settings = _state.Settings;
        var ink = GameUi.Ink;
        DrawRect(new(0,0,960,36),ink);
        GameUi.Wash(this,new(0,0,425,36),new("213854"),ink);
        GameUi.Stripes(this,new(14,24),3,GameUi.Cyan);
        DrawString(GameUi.Italic,new(47,24),"CREW DECK",fontSize:17,modulate:GameUi.Paper);
        float right = 951;
        void Shortcut(Button button,string key)
        {
            string action = button.AccessibilityName;
            float width = Mathf.Max(26,GameUi.Display.GetStringSize(key,fontSize:12).X+16)
                + GameUi.Body.GetStringSize(action,fontSize:14).X+17;
            right -= width;
            button.Position = new(right-4,0);
            button.Size = new(width,36);
            GameUi.Prompt(this,new(right,9),key,action,GameUi.Paper,button.IsHovered());
        }
        Shortcut(_pause,settings.PauseHint);
        Shortcut(_stats,settings.StatsHint);
        Shortcut(_inventory,settings.InventoryHint);
        // Reserve the actual keycap widths, including remapped keys and controller names.
        void Stock(string symbol,long count,Color color)
        {
            string text = count > 999999 ? count.ToString("0.##E+0") : count.ToString();
            if (right >= 545 && count < 10000) text += " "+symbol.ToLowerInvariant();
            right -= GameUi.Body.GetStringSize(text,fontSize:15).X+48;
            EquipmentArt.Symbol(this,symbol,new(right+11,18),22);
            DrawString(GameUi.Body,new(right+27,23),text,fontSize:15,modulate:color);
        }
        Stock("Minerals",_state.GetTotalRecoveredMinerals(),new("b6edff"));
        Stock("Scrap",_state.Data.Scrap,new("ffd28e"));
        int size = GameUi.Body.GetStringSize(_title,fontSize:16).X > right-168 ? 14 : 16;
        DrawString(GameUi.Body,new(160,23),_title,HorizontalAlignment.Left,right-168,size,GameUi.Amber);

        DrawRect(new(0,422,960,118),ink);
        GameUi.Wash(this,new(0,422,960,41),new("182c46"),ink,true);
        GameUi.Prompt(this,new(14,433),$"{settings.NameOf(0)} / {settings.NameOf(1)}","Ride",GameUi.Muted,false);
        if (_grounded)
        {
            var step = settings.Pad < 0 ? "Shift+Tab / Tab" : $"{settings.SideHint} / {settings.InspectHint}";
            GameUi.Prompt(this,new(settings.Pad < 0 ? 783 : 825,433),step,"Travel",GameUi.Muted,false);
        }
        else GameUi.Prompt(this,new(825,433),settings.NameOf(_showBalance ? 2 : 3),
            _showBalance ? "Jump" : "Grind",GameUi.Muted,false);
        if (Nearby is { } s)
        {
            string name = Names[(int)s].ToUpperInvariant();
            string hint = StationHint(s);
            float w = GameUi.Display.GetStringSize(name,fontSize:17).X;
            float key = Mathf.Max(30,GameUi.Display.GetStringSize(settings.InteractHint,fontSize:15).X+16);
            float x = Mathf.Round(480-(key+w+GameUi.Body.GetStringSize(hint,fontSize:16).X+34)*.5f);
            bool hover = _use.IsHovered() || Preview((int)s);
            GameUi.Slab(this,new(x,429,key,24),hover ? GameUi.Paper : GameUi.Amber,4);
            DrawString(GameUi.Display,new(x,447),settings.InteractHint,HorizontalAlignment.Center,key,15,ink);
            x += key+10;
            DrawString(GameUi.Italic,new(x,447),name,fontSize:17,modulate:GameUi.Amber);
            DrawLine(new(x+w+12,434),new(x+w+12,449),new("5f7c97"),2);
            DrawString(GameUi.Body,new(x+w+24,447),hint,fontSize:16,modulate:GameUi.Paper);
        }
        else
        {
            string text = _destination is { } d ? $"Riding to {Names[(int)d]}   ·   Steer to cancel" :
                _grounded ? "Select a station or ride to its lights" : "Land on the deck to use a station";
            DrawString(GameUi.Body,new(0,447),text,HorizontalAlignment.Center,960,17,GameUi.Cream);
        }
        DrawPlan();
    }

    private void DrawPlan()
    {
        Color steel = new("456284"), panel = new("182b46");
        // Leave the station buttons clear of the bridge and drive silhouettes.
        Color light = new("91b1ca"), dark = new("0b1629"), rust = new("dd7744");
        DrawColoredPolygon([new(38,479),new(68,467),new(895,467),new(923,476),new(941,495),
            new(956,501),new(952,514),new(914,526),new(891,532),new(62,532),new(38,522)],steel);
        DrawColoredPolygon([new(40,481),new(69,469),new(894,469),new(922,478),new(940,497),
            new(953,503),new(950,512),new(912,524),new(890,530),new(62,530),new(40,521)],panel);
        DrawColoredPolygon([new(906,477),new(921,481),new(937,497),new(906,492)],dark);
        DrawColoredPolygon([new(908,480),new(918,483),new(924,493),new(908,490)],GameUi.Cyan);
        DrawColoredPolygon([new(921,484),new(933,495),new(927,494)],light);
        DrawLine(new(906,495),new(951,503),light,2,true);
        DrawLine(new(906,499),new(936,504),rust,2,true);
        DrawLine(new(907,517),new(943,510),steel,3,true);
        for (int k=0;k<4;k++)
            DrawLine(new(910+k*5,505),new(907+k*5,512),dark,2,true);
        for (int i=0;i<2;i++)
        {
            int y = 478+26*i;
            GameUi.Wash(this,new(1,y+5,23,10),new Color(GameUi.Cyan,0),new Color(GameUi.Cyan,.55f));
            GameUi.Wash(this,new(7,y+8,17,4),new Color(GameUi.Cyan,0),GameUi.Cyan);
            DrawColoredPolygon([new(21,y+2),new(35,y+5),new(35,y+15),new(21,y+18)],steel);
            DrawRect(new(20,y+3,2,14),GameUi.Cyan);
            GameUi.Faceplate(this,new(31,y,24,20),4,light,steel);
            DrawRect(new(33,y+4,3,13),rust);
            for (int k=0;k<3;k++) DrawRect(new(39+k*4,y+5,2,11),dark);
        }
        float head = MapLeft+MapStep*(.5f+_marker);
        for (int i=0;i<Names.Length;i++)
        {
            int left = MapLeft+MapStep*i;
            bool here = Nearby == (Station)i, to = _destination == (Station)i;
            bool hover = Preview(i);
            var color = new Color(Lights[i]);
            var edge = here ? GameUi.Amber : to || hover ? color : steel;
            GameUi.Faceplate(this,new(left+1,470,MapStep-2,60),7,edge);
            GameUi.Faceplate(this,new(left+3,472,MapStep-6,56),6,
                panel.Lerp(color,here || to ? .23f : hover ? .16f : .01f));
            DrawTextureRect(EquipmentArt.StationIcon((Station)i),new(left+10,482,36,36),false);
            DrawString(GameUi.Italic,new(left+51,497),Names[i].ToUpperInvariant(),fontSize:16,
                modulate:here ? GameUi.Amber : hover || to ? color : GameUi.Paper);
            bool cargo = i==(int)Station.Hangar && _state.ExpeditionReady;
            string job = cargo ? "Unload cargo!" : Jobs[i];
            DrawString(GameUi.Body,new(left+51,516),job,fontSize:14,modulate:cargo ? GameUi.Amber : GameUi.Paper);
        }
        if (_destination is { } dest)
        {
            float end = MapLeft+MapStep*(.5f+(int)dest);
            DrawLine(new(head,466),new(end,466),new Color(Lights[(int)dest]),3);
            DrawCircle(new(end,466),4,GameUi.Paper);
        }
        DrawColoredPolygon([new(head-9,461),new(head+9,461),new(head,471)],GameUi.Amber);
    }
}
