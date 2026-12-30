using Godot;
using System;
using System.Linq;
using static EquipmentArt;
using static GameUi;

// Build the paused readout once. Ship stats come from the same configured rider as a mission.
public partial class CharacterSheet : Control
{
    private readonly Button[] _tabs = new Button[6];
    private readonly VBoxContainer[] _pages = new VBoxContainer[6];
    private readonly ScrollContainer _scroll = new() { Name = "StatScroll",
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private static string Bonus(float value, string unit = "%") => $"{Math.Abs(value) * 100:0.##}{unit}";

    public void Open(PlayerController live, PlayerLoadout loadout, GameData data, Action inventory, Action close)
    {
        Size = new(960,540);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        var title = Title(live == null ? "Rider stats" : "Rider stats   /   Paused",20);
        title.Position = new(20,12);
        AddChild(title);
        var power = Heading($"Power {Campaign.Rating(data,loadout)}    Base hull Lv {data.HullLevel}    Ollie Lv {data.OllieLevel}",14);
        power.Position = new(304,17);
        Prefix(power,"Power");
        AddChild(power);
        Button Add(string text, int x, int y, int width, Action action)
        {
            var b = new Button { Text = text, Position = new(x,y), Size = new(width,34) };
            AddChild(b);
            b.Pressed += action;
            return b;
        }
        var settings = GetNode<GameState>("/root/GameState").Settings;
        var items = Add("",612,10,166,inventory);
        var back = Add("",786,10,154,close);
        var keys = new Label[Keys.Length];
        string[] labels = ["Overview","Offense","Defense","Movement","Utility","Properties"];
        for (int i=0;i<labels.Length;i++)
        {
            int page = i;
            _tabs[i] = Add(labels[i],20+i*155,61,145,() => Choose(page));
            _tabs[i].ToggleMode = true;
            InspectorTab(_tabs[i]);
            _tabs[i].FocusEntered += () => Choose(page);
            _tabs[i].GuiInput += ScrollStats;
        }
        FocusLine(false,true,_tabs);
        FocusLine(false,true,items,back);
        void Frame(int x,int width)
        {
            var panel = new Panel { Position = new(x,104), Size = new(width,410) };
            GameUi.Frame(panel);
            AddChild(panel);
        }
        Frame(20,304);
        Frame(336,604);
        var left = new VBoxContainer { Position = new(35,117), Size = new(274,390) };
        left.AddThemeConstantOverride("separation",1);
        AddChild(left);
        _scroll.Position = new(351,118);
        _scroll.Size = new(574,388);
        AddChild(_scroll);
        for (int i=0;i<_pages.Length;i++)
        {
            var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false, Name = labels[i] };
            page.AddThemeConstantOverride("separation",3);
            _scroll.AddChild(page);
            _pages[i] = page;
        }
        var rider = live ?? PlayerController.Create();
        try
        {
            if (live == null) rider.ConfigureRider(loadout,data);
            Vitals(left,rider,live != null);
            Overview(rider.Loadout,rider.Stats,keys);
            foreach (var role in Enum.GetValues<SubmoduleRole>()) Passives(role,rider.Stats);
            Properties(rider,live != null);
        }
        finally { if (live == null) rider.Free(); }
        var scrollbar = _scroll.GetVScrollBar();
        StickScroll(scrollbar,settings);
        var bar = Shortcuts(this,settings,focus => [(settings.PageHint,"Tabs"),
            ("↑ ↓",scrollbar.Visible && _tabs.Contains(focus) ? "Scroll" : ""),(settings.BackHint,"Back")]);
        scrollbar.VisibilityChanged += bar.QueueRedraw;
        bar.Position = new(21,517);
        bar.Size = new(900,20);
        FollowInput(this,settings,() =>
        {
            items.Text = $"Inventory [{settings.InventoryHint}]";
            back.Text = $"Close [{settings.StatsHint}]";
            for (int i=0;i<keys.Length;i++) keys[i].Text = Keys[i];
        });
        Choose(0);
        _tabs[0].GrabFocus();
    }

    public override void _Input(InputEvent input)
    {
        int step = GameSettings.PageStep(input);
        if (step == 0) return;
        GetViewport().SetInputAsHandled();
        int current = Array.FindIndex(_pages,page => page.Visible);
        _tabs[(current+step+_tabs.Length)%_tabs.Length].GrabFocus();
    }

    // Keep focus on the tabs so left/right still work after reading a long list.
    private void ScrollStats(InputEvent input)
    {
        if (!_scroll.GetVScrollBar().Visible) return;
        if (GameSettings.MenuPress(input,"ui_down")) _scroll.ScrollVertical += 84;
        else if (GameSettings.MenuPress(input,"ui_up") && _scroll.ScrollVertical > 0) _scroll.ScrollVertical -= 84;
        else return;
        AcceptEvent();
    }

    private void Choose(int page)
    {
        for (int i=0;i<_tabs.Length;i++)
            _pages[i].Visible = _tabs[i].ButtonPressed = i == page;
        _scroll.ScrollVertical = 0;
    }

    private static HBoxContainer Row(Container parent,int height = 23,bool header = false)
    {
        var row = new HBoxContainer { CustomMinimumSize = new(0,height) };
        var color = Band(parent.GetChildCount(),header);
        row.Draw += () => row.DrawRect(new Rect2(Vector2.Zero,row.Size),color);
        parent.AddChild(row);
        return row;
    }

    private static Label Cell(Container row,string text,Color color,int width = 0,bool strong = false)
    {
        var label = new Label { Text = text, CustomMinimumSize = new(width,0), VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill,
            HorizontalAlignment = width == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right };
        label.AddThemeColorOverride("font_color",color);
        if (strong)
        {
            label.AddThemeFontOverride("font",Display);
            label.AddThemeFontSizeOverride("font_size",14);
        }
        row.AddChild(label);
        return label;
    }

    private static void Note(Container page,string text) =>
        Cell(page,text,Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;

    private static void Vitals(Container left,PlayerController p,bool live)
    {
        var s = p.Stats;
        void Stat(string name,string value,Color? color = null)
        {
            var row = Row(left,22);
            Cell(row,"  "+name,Muted);
            Cell(row,value+"  ",color ?? Paper,1,true);
        }
        left.AddChild(Heading("HULL & COMBAT",15));
        Stat("Hull",$"{p.Life:0.##} / {p.Capacity:0.##} HP",HullColor(p.Life/Mathf.Max(1,p.Capacity)));
        Stat("Shield",$"{p.Barrier:0.##} HP",Cyan);
        Stat("Critical hit",$"{s["critical_chance"]:0.#%}   ×{1.5f+s["critical_damage"]:0.##}");
        Stat("Dodge",$"{s["dodge"]:0.#%}");
        Stat("Hit immunity",$"{p.RecoveryProtection:0.##} s");
        Stat("Aim range",RideUnits.Distance(s.TargetRange));
        left.AddChild(Heading("BOARD & TIMING",15));
        Stat("Ground speed",RideUnits.Speed(p.GroundSpeed));
        Stat("Rail limit",RideUnits.Speed(p.RailSpeedLimit));
        Stat("Full jump",RideUnits.Speed(p.LaunchSpeed));
        Stat("Landing tolerance",$"±{p.LandingDegrees:0.#}°");
        Stat("Combo window",$"{s.ComboSeconds:0.##} s");
        Stat("Trick buffer",$"{s.BufferSeconds*1000:0} ms");
        if (!live) return;
        Stat("Speed now",RideUnits.Speed(p.Velocity.Length()),Cyan);
        Stat("Ultimate",p.Loadout.Ultimate == null ? "Offline" :
            p.OverclockActive ? $"{p.OverclockFraction:0%} remaining" : $"{p.UltimateCharge:0%} charged",Amber);
    }

    private void Overview(PlayerLoadout gear,RiderStats s,Label[] keys)
    {
        var page = _pages[0];
        page.AddThemeConstantOverride("separation",2);
        var top = Row(page,23,true);
        Cell(top,"Key",Muted,60);
        Cell(top,"   Equipped",Paper,0,true);
        Cell(top,"Level",Amber,60).HorizontalAlignment = HorizontalAlignment.Center;
        Cell(top,"Sockets",Muted,67).HorizontalAlignment = HorizontalAlignment.Center;
        Cell(top,"Output",Muted,67);
        Cell(top,"Duration   ",Muted,108);
        foreach (int i in RideOrder)
        {
            var m = Slot(gear,i);
            var trick = m?.Trick;
            var row = Row(page,24);
            keys[i] = Cell(row,"",Amber,60);
            var symbol = new Control { CustomMinimumSize = new(22,0) };
            row.AddChild(symbol);
            if (m != null) symbol.Draw += () => Glyph(symbol,symbol.Size/2,m,21);
            Cell(row,m == null ? (i == UltimateSlot ? "Ultimate offline" : "Empty") : EquipmentArt.Name(m),m == null ? Muted : Accent(m));
            if (m == null || m.IsPracticeSample)
                Cell(row,m == null ? "" : LevelLabel(m),Amber,60).HorizontalAlignment = HorizontalAlignment.Center;
            else
            {
                var grade = new Control { CustomMinimumSize = new(60,0) };
                row.AddChild(grade);
                grade.AccessibilityName = grade.TooltipText = LevelLabel(m);
                grade.Draw += () => new LevelBadge(m).Draw(grade,new(30,12));
            }
            var sockets = Cell(row,trick == null ? "—" : $"{trick.Slots.Count}/3",trick == null ? Muted : Paper,67);
            sockets.HorizontalAlignment = HorizontalAlignment.Center;
            sockets.MouseFilter = MouseFilterEnum.Stop;
            if (trick != null) sockets.TooltipText = SocketSummary(m);
            if (m?.Synergy != null)
            {
                if (trick == null) sockets.TooltipText = m.Synergy.Describe(null);
                sockets.Draw += () => SynergyMark(sockets,new(9,12));
            }
            Cell(row,trick == null ? "—" : $"{trick.Rating(m.ModuleType):0.#}",Paper,67,true);
            string duration = trick == null ? "—" : $"{trick.Duration(m.ModuleType,s.TrickSpeed(m.ModuleType)):0.00}s" +
                (m.ModuleType == ModuleType.Grab ? " min." : "");
            Cell(row,duration+"   ",Paper,108);
        }
        Note(page,"100 output = 1× strength before chip upgrades. Grind time is the minimum.");
        var worn = Row(page,43,true);
        foreach (var type in RiderGear.Slots)
        {
            var piece = gear.GetModule(type);
            var tile = new Control { CustomMinimumSize = new(36,0) };
            worn.AddChild(tile);
            tile.Draw += () => GearGlyph(tile,tile.Size/2,type,31,piece == null ? null : Accent(piece));
            var label = Cell(worn,piece == null ? $"{type}\nEmpty" : $"{EquipmentArt.Name(piece)}\n{piece.Rarity} · Lv {piece.Level}",
                piece == null ? Muted : Accent(piece));
            label.MouseFilter = MouseFilterEnum.Stop;
            if (piece != null) label.TooltipText = GearItem.Describe(piece);
        }
        page.AddChild(Heading("DAMAGE BONUS   /   ALL DAMAGE + MINERAL",15));
        var grid = new GridContainer { Columns = 3 };
        page.AddChild(grid);
        foreach (var mineral in MineralWheel.Order)
        {
            var tile = Row(grid,43);
            tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var name = Cell(tile,$"{mineral}\n{SubmoduleCatalog.Element(mineral)}",Mineral(mineral));
            Prefix(name,mineral.ToString(),30);
            float amount = s.DamageBonus(mineral);
            Cell(tile,Bonus(amount)+"  ",amount == 0 ? Muted : Mint,1,true);
        }
    }

    private void Passives(SubmoduleRole role,RiderStats s)
    {
        var page = _pages[(int)role+1];
        if (role == SubmoduleRole.Defense)
        {
            page.AddChild(Heading("DAMAGE REDUCTION   /   50–79% HP · BASE SPEED",15));
            foreach (string mode in new[] { "Ground", "Air", "Rail" })
            {
                var line = Row(page);
                Cell(line,"  "+mode,Paper);
                Cell(line,$"Contact  {s.Reduction(mode=="Rail",mode=="Air",false,true,false):0.#%}",Cyan,168);
                Cell(line,$"Projectile  {s.Reduction(mode=="Rail",mode=="Air",true,false,false):0.#%}   ",Cyan,180);
            }
        }
        var stats = PassiveCatalog.All.Where(a => a.Role == role).OrderByDescending(a => Math.Abs(s[a.Id])).ToArray();
        var top = Row(page,25,true);
        Cell(top,$"  {role.ToString().ToUpperInvariant()}   /   {stats.Count(a => s[a.Id] != 0)} equipped",Amber,0,true);
        Cell(top,"Total",Paper,80);
        Cell(top,"Limit   ",Muted,84);
        if (stats.Any(a => a.Unit == BonusUnit.PercentagePoints))
            Note(page,"pp = percentage points. A +3 pp bonus takes a 10% chance to 13%.");
        bool remaining = false;
        foreach (var stat in stats)
        {
            float total = s[stat.Id], cap = RiderStats.Limit(stat.Id);
            string unit = Unit(stat);
            if (total == 0 && !remaining)
            {
                remaining = true;
                page.AddChild(Heading("NOT EQUIPPED",14));
            }
            var row = Row(page,25);
            int sign = stat.BonusSign;
            var name = Cell(row,"  "+stat.BonusName(),total == 0 ? Muted : Paper);
            if (total != 0 && cap > 0)
                name.Draw += () =>
                {
                    if (name.Size.X < name.GetMinimumSize().X+104) return;
                    float fraction = Math.Abs(total)/cap;
                    Meter(name,new(name.Size.X-98,10,96,6),10,10*fraction,fraction >= 1 ? Amber : Mint);
                };
            Cell(row,Bonus(total,unit),ChangeColor(total*sign),80,true);
            Cell(row,$"{cap*100:0}{unit}   ",Muted,84);
            foreach (var source in s.Sources(stat.Id))
            {
                var detail = Row(page,22);
                var mineral = source.Mineral;
                var text = EquipmentArt.Name(source.Host) + (source.Host.OllieBonus != null ? "   /   Jump" :
                    source.Item == null ? $"   /   Lv {source.Host.Level}" :
                    $"   /   {Trigger(source.Slot.Value)}   ·   {source.Item.Active.Name}");
                Prefix(Cell(detail,text,Mineral(mineral)),mineral.ToString(),19);
                new RollBadge(source.Roll).Attach(Cell(detail,$"{source.Percent*sign:0.##}{unit}",ChangeColor((float)source.Percent*sign),80));
                Cell(detail,"",Muted,84);
            }
            if (total != 0 && stat.Id == "ultimate_trick_speed" && !s.TimedUltimate)
                Cell(page,"   Inactive · needs a timed During attack on the Ultimate",Amber);
            if (Math.Abs(s.Raw(stat.Id)) > cap)
                Cell(page,$"   Capped from {Bonus(s.Raw(stat.Id),unit)}",Amber);
        }
    }

    private void Properties(PlayerController p,bool live)
    {
        var page = _pages[5];
        if (live)
        {
            page.AddChild(Heading("ACTIVE EFFECTS   /   PAUSED"));
            foreach (var effect in p.CurrentEffects().DefaultIfEmpty("No active submodule effects"))
                Cell(page,effect,Cyan);
        }
        page.AddChild(Heading("INTRINSIC PROPERTIES"));
        var items = p.Loadout.GetAllModules().Where(m => m.Properties.Count > 0).ToArray();
        if (items.Length == 0) Note(page,"No equipped modules have intrinsic properties.");
        foreach (var m in items)
        {
            Cell(Row(page,25,true),"  "+m.DisplayName,Accent(m),0,true);
            foreach (var roll in m.Properties)
            {
                var def = ModulePropertyCatalog.GetDefinition(roll.PropertyId);
                var row = Row(page);
                Prefix(Cell(row,def.DisplayName,Mineral(def.Mineral)),def.Mineral.ToString());
                Cell(row,$"×{roll.BaseRollValue + .05f * roll.RefinementLevel:0.##}   ",Mint,80,true);
                Note(page,def.Description);
            }
        }
    }
}
