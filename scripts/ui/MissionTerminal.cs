using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class MissionTerminal : Control
{
    private const string ContentRoot = "Panel/Margin/Scroll/VBox";

    private GameState _gameState = null!;
    private ShipDeck _deck = null!;
    private Control _panel = null!;
    private Button _miningShip = null!;
    private Button _travel = null!;
    private GridContainer _systems = null!;
    private OptionButton _sector = null!;
    private Button _track = null!;
    private Label _rating = null!, _objective = null!, _location = null!, _patrol = null!, _conditions = null!;
    private RichTextLabel _survey = null!;
    private ItemList _catalogList = null!;
    private RichTextLabel _summaryLabel = null!;
    private Label _detailLabel = null!;
    private Label _statusLabel = null!;
    private Button _launchButton = null!;
    private Button _hull = null!;
    private Button _ollie = null!;
    private Button _scan = null!;
    private OrbitPreview _map = null!;
    private OrbitPreview _preview = null!;
    private bool _scanning;
    private readonly List<string> _discoveryIds = new();
    internal bool OpenInventoryOnArrival { get; set; }
    internal string? CompareOnArrival { get; set; }
    internal bool UnloadCargo { get; set; }

    public override void _Ready()
    {
        Theme = GameUi.Create();
        _gameState = GetNode<GameState>("/root/GameState");
        _deck = GetNode<ShipDeck>("Deck");
        _deck.StationRequested += Interact;
        _deck.InventoryRequested += OpenGear;
        _deck.PauseRequested += () => GameMenu.Pause(this);
        var backdrop = GetNode<ColorRect>("Backdrop");
        backdrop.Color = new Color(GameUi.Ink,.59f);
        _deck.VisibilityChanged += () => backdrop.Visible = !_deck.Visible;
        _panel = GetNode<Control>("Panel");
        GameUi.Frame(_panel);
        var title = GetNode<Label>($"{ContentRoot}/Header/TitleLabel");
        GameUi.Title(title,25,() => EquipmentArt.StationIcon(_systems.Visible
            ? ShipDeck.Station.Upgrades : ShipDeck.Station.Bridge));
        _catalogList = GetNode<ItemList>($"{ContentRoot}/Browse/Sites/CatalogList");
        _catalogList.ItemActivated += _ => FocusArea();
        // The Bridge selects saved work while its list is still hidden. Recheck
        // after the first layout and whenever a longer briefing changes its height.
        _catalogList.Resized += _catalogList.EnsureCurrentIsVisible;
        _sector = GetNode<OptionButton>($"{ContentRoot}/Browse/Sites/Sector");
        GameUi.InlineChoice(_sector,() => _catalogList.GrabFocus());
        _sector.ItemSelected += _ => RefreshCatalog();
        _catalogList.GuiInput += input =>
        {
            if (!GameSettings.MenuPress(input,"ui_up") || _catalogList.GetSelectedItems() is not [0]) return;
            _catalogList.AcceptEvent();
            _sector.GrabFocus();
        };
        _track = GetNode<Button>($"{ContentRoot}/Actions/Track");
        _track.Pressed += TrackCampaign;
        _summaryLabel = GetNode<RichTextLabel>($"{ContentRoot}/Header/SummaryLabel");
        var brief = GetNode<Control>($"{ContentRoot}/Browse/Brief");
        _survey = GetNode<RichTextLabel>($"{ContentRoot}/Browse/Sites/Survey");
        _survey.AddThemeStyleboxOverride("normal",new StyleBoxFlat {
            BgColor = GameUi.Band(0), ContentMarginLeft = 10, ContentMarginTop = 6, ContentMarginBottom = 6 });
        _location = brief.GetNode<Label>("Location");
        _location.AddThemeFontOverride("font",GameUi.Italic);
        _location.AddThemeFontSizeOverride("font_size",18);
        _patrol = brief.GetNode<Label>("Patrol");
        _patrol.Draw += DrawPatrol;
        _conditions = brief.GetNode<Label>("Conditions");
        _detailLabel = brief.GetNode<Label>("DetailLabel");
        _rating = brief.GetNode<Label>("Rating");
        _objective = brief.GetNode<Label>("Objective");
        _statusLabel = GetNode<Label>($"{ContentRoot}/StatusLabel");
        _launchButton = GetNode<Button>($"{ContentRoot}/Actions/LaunchButton");
        GameUi.Primary(_launchButton);
        _rating.AddThemeFontOverride("font",GameUi.Italic);
        _rating.AddThemeColorOverride("font_color",GameUi.Cyan);
        _rating.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _objective.AddThemeFontSizeOverride("font_size",16);
        _objective.AddThemeColorOverride("font_color",GameUi.Cream);
        _preview = OrbitPreview.Create(Colors.White,230);
        _preview.Name = "Areas";
        _preview.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SetupAreas();
        var browse = brief.GetParent();
        browse.AddChild(_preview);
        browse.MoveChild(_preview,1);

        AddProbe(ProbeTier.Basic,"Basic probe");
        AddProbe(ProbeTier.Survey,"Survey probe");
        AddProbe(ProbeTier.DeepScan,"Deep probe");
        _catalogList.ItemSelected += OnCatalogItemSelected;
        _launchButton.Pressed += OnLaunchPressed;
        _systems = GetNode<GridContainer>($"{ContentRoot}/Systems");
        foreach (string heading in new[] { "System and level", "Next upgrade", "Cost" })
        {
            var label = GameUi.Heading(heading.ToUpperInvariant(),14);
            label.HorizontalAlignment = heading == "Cost" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            _systems.AddChild(label);
        }
        GameUi.StripeRows(_systems);
        _hull = UpgradeRow("Upgrade", _gameState.Data.CampaignVersion > 0 ? "+10 maximum HP" : "+1 maximum HP",
            "Spend scrap first, then one mineral per missing scrap from the largest stockpile.");
        _ollie = UpgradeRow("Ollie", "+16 jump speed", "Increases takeoff speed on the ground and on rails. Uses scrap, then minerals.");
        _hull.Pressed += () => Purchase(GameState.Upgrade.Hull);
        _ollie.Pressed += () => Purchase(GameState.Upgrade.Ollie);

        var nav = GetNode<Control>($"{ContentRoot}/Navigation");
        _scan = new Button { Text = "Discovery", Name = "Discovery", ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        nav.AddChild(_scan);
        nav.MoveChild(_scan,1);
        _scan.Pressed += OpenScanner;
        var content = GetNode<Control>(ContentRoot);
        _map = OrbitPreview.Create(new("54d8fc"),190);
        content.AddChild(_map);
        content.MoveChild(_map,content.GetNode("ProbeButtons").GetIndex());
        GameUi.FollowInput(this,_gameState.Settings,RefreshHints);
        foreach (var button in nav.GetChildren().OfType<Button>())
        {
            GameUi.Tab(button);
            button.CustomMinimumSize = new(0,35);
        }
        nav.GetNode<Button>("Missions").Pressed += OpenMissions;
        nav.GetNode<Button>("Upgrades").Pressed += OpenSystems;
        nav.GetNode<Button>("Gear").Pressed += () => OpenGear(false);
        nav.GetNode<Button>("Stats").Pressed += () => OpenGear(true);
        var arcade = nav.GetNode<Button>("Arcade");
        arcade.Pressed += () =>
        {
            _panel.Hide();
            var screen = new ArcadeScreen { Name = "ArcadePage" };
            AddChild(screen);
            screen.Open(_gameState,() =>
            {
                _panel.Show();
                arcade.GrabFocus();
            });
        };
        nav.GetNode<Button>("Return").Pressed += ReturnToDeck;
        nav.GetNode<Button>("Log").Pressed += () => OpenLog();
        _travel = GetNode<Button>($"{ContentRoot}/Travel");
        GameUi.Primary(_travel);
        _travel.Pressed += () =>
        {
            int previous = _gameState.Data.Sector;
            var message = _gameState.Travel();
            _scanning = previous != _gameState.Data.Sector && !HasLocalSite;
            PopulateSectors();
            RefreshCatalog();
            ShowPage(false);
            _statusLabel.Text = message;
            if (_gameState.Data.Sector != previous) OpenLog(arrival:true);
        };
        _miningShip = UpgradeRow("MiningShip", "+1 mineral per expedition", "Only scrap can pay for this upgrade. Applies to the next dispatch.");
        foreach (var (system,effect,tip) in new[]
        {
            ("Reactor","+8% base attack damage","Increases attack damage. Raise the core to increase the level cap."),
            ("Armor","+15 maximum HP","Increases hull capacity. Raise the core to increase the level cap."),
            ("Core","+3 levels to both caps","Raises reactor and armor limits. Reach another sector or prestige rank to unlock more core levels.")
        })
        {
            if (_gameState.Data.CampaignVersion == 0) break;
            var button = UpgradeRow(system,effect,tip);
            button.Pressed += () =>
            {
                _statusLabel.Text = _gameState.ImproveSystem(system);
                RefreshStorage();
            };
        }
        _miningShip.Pressed += () =>
        {
            _statusLabel.Text = _gameState.UpgradeMiningShip();
            RefreshStorage();
        };
        GameUi.Shortcuts(content,_gameState.Settings,BridgeShortcuts);
        PopulateSectors();
        RefreshCatalog();
        ShowPage(false);
        if (UnloadCargo) _deck.Unload();
        if (OpenInventoryOnArrival) OpenGear(false);
    }

    private void AddProbe(ProbeTier type,string name)
    {
        var button = GetNode<Button>($"{ContentRoot}/ProbeButtons/{type}Button");
        button.Pressed += () =>
        {
            if (type==ProbeTier.Basic || _gameState.FullKit || _gameState.Data.CompletedMissionCount==0) LaunchProbe(type);
            else ChooseProbe(type);
        };
        if (_gameState.Data.CampaignVersion == 0) return;

        // Keep native button input; never reveal the landing assignments from orbit.
        button.CustomMinimumSize = new(0,92);
        button.Text = name;
        button.SelfModulate = Colors.Transparent;
        var face = new Control { MouseFilter = MouseFilterEnum.Ignore };
        button.AddChild(face);
        face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Draw += face.QueueRedraw;
        face.Draw += () =>
        {
            int tier = Campaign.SurveyTier(_gameState.Data,type);
            int price = Campaign.ProbeCost(_gameState.Data,type);
            bool selected = button.HasFocus();
            float w = face.Size.X;
            var paint = selected ? GameUi.Ink : button.Disabled ? GameUi.Muted : GameUi.Cream;
            var accent = selected ? GameUi.Rust : button.Disabled ? new Color("647fa4") : GameUi.Cyan;
            var fill = selected ? GameUi.Amber : button.Disabled ? new Color("162037") :
                button.IsHovered() ? new Color("284e69") : new Color("23334f");
            GameUi.Faceplate(face,new(0,3,w,86),9,fill,accent);
            face.DrawString(GameUi.Italic,new(23,33),name.ToUpperInvariant(),fontSize:18,modulate:paint);
            GameUi.Meter(face,new(w-86,23,68,8),5,tier,accent);
            face.DrawString(GameUi.Body,new(23,65),$"Tier {tier}   /   {Campaign.AreasPerSite} areas",fontSize:16,modulate:paint);
            EquipmentArt.Symbol(face,"Scrap",new(w-107,59),21);
            face.DrawString(GameUi.Italic,new(w-93,65),price == 0 ? "FREE" : $"{price} scrap",fontSize:15,
                modulate:button.Disabled ? GameUi.Warning : selected ? paint : GameUi.Amber);
        };
    }

    private Button UpgradeRow(string name, string effect, string tip)
    {
        var level = GameUi.Heading("",15);
        level.Name = name+"Level";
        level.CustomMinimumSize = new(210,0);
        level.TooltipText = tip;
        level.MouseFilter = MouseFilterEnum.Stop;
        level.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = 9 });
        level.AddThemeColorOverride("font_color",GameUi.Paper);
        _systems.AddChild(level);
        _systems.AddChild(new Label { Text = effect, SizeFlagsHorizontal = SizeFlags.ExpandFill, Modulate = new("bdd0e4"),
            TooltipText = tip, MouseFilter = MouseFilterEnum.Stop });
        var button = new Button { Name = name, CustomMinimumSize = new(300,36), TooltipText = tip };
        _systems.AddChild(button);
        return button;
    }

    private string FlightHint
    {
        get
        {
            var kit = _gameState.Loadout();
            var flip = EquipmentArt.KickflipKey(kit);
            if (flip == "") return _gameState.Settings.EquipKickflipHint;
            string grind = kit.Grind?.InstanceId == "starter-Grind" ? "shield on grind" : "grind";
            return $"{EquipmentArt.Keys[0]}: jump    {flip} in air: Ice Lance    {EquipmentArt.Keys[1]}: {grind}    Extract to keep loot.";
        }
    }

    private void RefreshHints()
    {
        var nav = GetNode<Control>($"{ContentRoot}/Navigation");
        nav.GetNode<Button>("Gear").Text = $"Inventory [{_gameState.Settings.InventoryHint}]";
        nav.GetNode<Button>("Stats").Text = $"Stats [{_gameState.Settings.StatsHint}]";
        nav.GetNode<Button>("Return").Text = $"Deck [{_gameState.Settings.BackHint}]";
        if (_catalogList.IsVisibleInTree() && _gameState.Data is { CompletedMissionCount: 0, CampaignVersion: > 0 }
            && _gameState.SaveError.Length == 0) _statusLabel.Text = FlightHint;
    }

    private void PopulateSectors()
    {
        _sector.Clear();
        _sector.AddItem("All destinations", 0);
        foreach (int index in _gameState.Data.Discoveries.Select(site => site.Sector).Distinct().OrderByDescending(s => s))
            _sector.AddItem($"{Campaign.Sectors[index]}{(index == _gameState.Data.Sector ? "  (current)" : "")}",index+1);
        if (HasLocalSite) _sector.Select(_sector.GetItemIndex(_gameState.Data.Sector+1));
    }

    private void TrackCampaign()
    {
        if (_fundingLanding is { } landing)
        {
            _scanning = false;
            _sector.Select(_sector.GetItemIndex(landing.Site.Sector+1));
            RefreshCatalog(landing.Site.Id);
            _areaIndex = landing.Index;
            ShowPage(false);
            FocusArea();
            return;
        }
        var data = _gameState.Data;
        if (!data.Discoveries.Any(site => _gameState.NextArea(site) >= 0)) { OpenScanner(); return; }
        _sector.Select(_sector.GetItemIndex(data.Sector+1));
        // Use the same in-progress landing as the Bridge after a reload.
        RefreshCatalog();
        FocusArea();
    }

    private void ReturnToDeck()
    {
        _panel.Hide();
        _deck.Resume();
    }

    private void OpenLog(bool arrival = false)
    {
        var d = _gameState.Data;
        var dialog = new AcceptDialog { Title = "Campaign log", OkButtonText = "Back", DialogAutowrap = true };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        dialog.AddChild(scroll);
        GameUi.StickScroll(scroll.GetVScrollBar(),_gameState.Settings);
        dialog.WindowInput += input =>
        {
            if (GameSettings.MenuPress(input,"ui_up")) scroll.ScrollVertical -= 80;
            else if (GameSettings.MenuPress(input,"ui_down")) scroll.ScrollVertical += 80;
            else return;
            dialog.SetInputAsHandled();
        };
        var rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(rows);
        void Line(string text, string color) => rows.AddChild(new Label {
            Text = text, Modulate = new Color(color), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        if (arrival)
        {
            var orbit = OrbitPreview.Create(new(Campaign.OrbitColors[d.Sector]),128);
            orbit.Name = "SectorArrival";
            rows.AddChild(orbit);
            orbit.Arrive(d,_gameState.Settings);
        }
        else
        {
            rows.AddChild(GameUi.Title(Campaign.Title(d),19));
            Line(Campaign.Conditions[d.Sector],"79e4f8");
        }
        var archive = CampaignStory.Archive(d).ToArray();
        Line(archive[0].Text,"c0cfdf");
        var sectors = new GridContainer { Columns = 4 };
        sectors.AddThemeConstantOverride("v_separation",7);
        GameUi.StripeRows(sectors);
        rows.AddChild(sectors);
        void Cell(string value, string color) => sectors.AddChild(new Label {
            Text = value, Modulate = new Color(color), SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (var heading in new[] { "Sector", "Guardian", "Power", "Progress" }) Cell(heading,"ffd493");
        for (int i=0;i<Campaign.Sectors.Length;i++)
        {
            bool clear = i < d.Sector || i == d.Sector && d.Objective == Campaign.Objectives;
            string color = clear ? "80e6bc" : i == d.Sector ? "ffffff" : "94a6bd";
            Cell(Campaign.Sectors[i],color);
            Cell(Campaign.Guardians[i],color);
            Cell(Campaign.BossPower[i].ToString(),color);
            Cell(clear ? "Clear" : i == d.Sector ? Campaign.Progress(d) : "Locked",color);
        }
        Line($"Best power   {d.BestPowerCleared}      Extractions   {d.CompletedMissionCount}      Lost   {d.FailedMissionCount}      Prestige   {d.Prestige}","ffd493");
        Line($"Active riding   /   {(int)(d.RideSeconds/3600)}h {(int)(d.RideSeconds/60)%60:00}m {(int)d.RideSeconds%60:00}s   ·   Completed and failed rides","94a6bd");
        Line($"Medals   /   {string.Join(", ", d.Medals.DefaultIfEmpty("None"))}","c0cfdf");
        Line("Ride medals   /   Extract with three perfect landings, a three-trick combo or a guardian kill without hull damage.","94a6bd");
        Line("Iva’s signals   /   Answer the rings on clears 7 and 14. Revisit those areas to earn missed medals.","94a6bd");
        Line("Prestige medals   /   1, 10 or 25 wins, no hull damage or under 80% Power.","94a6bd");
        rows.AddChild(GameUi.Heading("TRANSMISSIONS   /   NEWEST FIRST"));
        foreach (var entry in archive)
        {
            Line(entry.Title,"ffd493");
            Line(entry.Text,"c0cfdf");
        }
        var restart = dialog.AddButton("New campaign",true,"restart");
        GameUi.Danger(restart);
        dialog.CustomAction += _ =>
        {
            dialog.Hide();
            GameUi.Confirm(this,"Start over?",
                "Replace current progress with a new campaign?\nA backup will be saved in the Godot user folder.\nRestoring that backup requires a manual file copy.",
                "Start new campaign",() =>
            {
                if (_gameState.StartNewCampaign()) OpeningSequence.Play(this);
                else _statusLabel.Text = "Could not back up or save. Current campaign kept.";
            });
        };
        dialog.PopupCentered(new Vector2I(800,432));
        GameUi.FocusLine(false,true,restart,dialog.GetOkButton());
        dialog.GetOkButton().GrabFocus();
        if (arrival) _gameState.Sounds.Transmission(dialog, archive[0].Text, d.Sector, 0);
        dialog.VisibilityChanged += () =>
        {
            if (!dialog.Visible && arrival && _scanning && _panel.Visible)
                Callable.From(FocusScanner).CallDeferred();
        };
    }

    private void Interact(ShipDeck.Station station)
    {
        _deck.Suspend(station:true);
        _gameState.Sounds.Play(station is ShipDeck.Station.Mining or ShipDeck.Station.Hangar
            ? GameAudio.Cue.Vent : GameAudio.Cue.Click);
        if (station == ShipDeck.Station.Workshop)
        {
            var screen = new InventoryScreen { Name = "Augments" };
            AddChild(screen);
            screen.Open(_gameState,null,ReturnToDeck,augments:true);
            return;
        }
        if (station is ShipDeck.Station.Mining or ShipDeck.Station.Hangar)
        {
            var console = new IndustryPanel { Name = "Industry" };
            AddChild(console);
            console.Open(_gameState, station, ReturnToDeck);
            return;
        }
        _panel.Show();
        RefreshStorage();
        if (station == ShipDeck.Station.Upgrades) OpenSystems();
        else if (HasLocalSite) OpenMissions();
        else OpenScanner();
    }

    private void OpenMissions()
    {
        if (_discoveryIds.Count == 0) { OpenScanner(); return; }
        _scanning = false;
        ShowPage(false);
        if (_travel.Visible && !_travel.Disabled) _travel.GrabFocus();
        else FocusArea();
    }

    private void OpenSystems()
    {
        ShowPage(true);
        var first = _systems.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled);
        (first ?? GetNode<Button>($"{ContentRoot}/Navigation/Upgrades")).GrabFocus();
    }

    private void SwitchPage(int step)
    {
        int page = _systems.Visible ? 2 : _scan.ButtonPressed ? 1 : 0;
        int next = (page+step+3)%3;
        if (next == 0 && _discoveryIds.Count == 0) next = step > 0 ? 1 : 2;
        if (next == 0) OpenMissions();
        else if (next == 1) OpenScanner();
        else OpenSystems();
    }

    private (string,string)[] BridgeShortcuts(Control focus)
    {
        var settings = _gameState.Settings;
        bool marker = focus != null && _areas.Contains(focus);
        if (focus == _sector)
            return [(settings.PageHint,"Tabs"),("← →","Sector"),(settings.AcceptHint,"Destinations"),(settings.BackHint,"Deck")];
        string action = marker || focus == _launchButton ? "Launch" : focus == _catalogList ? "Choose area" :
            focus?.GetParent()?.Name == "ProbeButtons" ? "Send probe" : "Select";
        bool choices = marker && _areas.Count(b => b.Visible && !b.Disabled) > 1;
        return [(settings.PageHint,"Tabs"),("← →",choices ? "Area" : ""),
            (settings.SideHint,marker ? "Destinations" : focus == _catalogList && !_gameState.FullKit ? "Areas" : ""),
            (settings.AcceptHint,action),(settings.BackHint,"Deck")];
    }

    private void ShowPage(bool upgrades)
    {
        var root = GetNode<Control>(ContentRoot);
        bool discovery = !upgrades && (_scanning || _discoveryIds.Count == 0);
        _scan.ButtonPressed = discovery;
        _map.Visible = discovery;
        var missions = root.GetNode<Button>("Navigation/Missions");
        GameUi.SetEnabled(missions,_discoveryIds.Count > 0);
        missions.ButtonPressed = !upgrades && !discovery;
        root.GetNode<Button>("Navigation/Upgrades").ButtonPressed = upgrades;
        root.GetNode<Control>("ProbeButtons").Visible = discovery;
        root.GetNode<Label>("Header/TitleLabel").Text = upgrades ? "Systems" : discovery ? "Discovery" : "Missions";
        var intro = root.GetNode<Label>("IntroLabel");
        intro.Visible = !upgrades;
        intro.Text = upgrades ? "Permanent upgrades" : "Launch a probe to discover a destination.";
        var d = _gameState.Data;
        if (discovery)
        {
            _map.CustomMinimumSize = new(0,ProbeShortfall > 0 ? 170 : 190);
            _map.ShowSector(d);
            if (ProbeShortfall > 0) OfferFreeLanding();
            root.GetNode<Label>("Empty").Text = ProbeShortfall > 0
                ? $"Need {ProbeShortfall} more scrap for a Basic probe. All landings are free. Extract to bank the reward."
                : !_gameState.FullKit && Campaign.ExtraSurvey(d)
                    ? $"Exploration bonus   /   Clear one area here for +{Campaign.ExplorationMinerals} main minerals, an extractor and an installer."
                : d.CompletedMissionCount>0 && !_gameState.FullKit
                    ? "Survey: choose a destination. Deep: also choose its main mineral. Missions appear on landing."
                    : "Each probe locates a planet, ship or station. Land in different areas to discover their missions.";
        }
        _travel.Visible = !upgrades && !discovery && Campaign.Gate(d);
        // Leave room for travel or a free landing without scrolling the heading off screen.
        root.AddThemeConstantOverride("separation",_travel.Visible || discovery && ProbeShortfall > 0 ? 4 : 7);
        _systems.Visible = upgrades;
        if (d.CampaignVersion > 0)
        {
            intro.Text = Campaign.Title(d) + (HasLocalSite || ProbeShortfall > 0 ? "" : "    /    Launch a probe");
            if (d.CompletedMissionCount == 0)
                intro.Text = discovery ? (d.Discoveries.Count == 0 ? "Trace the Iron Vow ship   /   First probe free. Basic is easiest."
                    : "First flight   /   Open Missions to land at your discovery.")
                    : d.Discoveries.Any(site => site.TimesVisited > 0)
                        ? "First flight   /   Retry your landing for free. Extract to unlock the other areas."
                        : "First flight   /   Choose a landing area. Your mission will appear on arrival.";
            if (!upgrades && !discovery && Campaign.Gate(d))
            {
                int left = d.Scrap - Campaign.EngineCost(d);
                int probe = Campaign.ProbeCost(d,ProbeTier.Basic);
                intro.Text = left < 0 ? $"Sector cleared. Need {-left} more scrap for travel. Revisit an area for free." :
                    left < probe ? $"Travel leaves {left} scrap. Your next Basic probe costs {probe}. You can still revisit for free." :
                    $"Sector cleared. Travel to {Campaign.Sectors[d.Sector+1]} or run side missions for scrap.";
            }
        }
        var help = root.GetNode<Label>("Help");
        help.Visible = upgrades;
        help.Text = "Hull & ollie use scrap first.   /   System upgrades spend minerals from your largest stacks first.";
        bool ready = !upgrades && !discovery;
        root.GetNode<Control>("Browse").Visible = _launchButton.Visible = ready;
        root.GetNode<Control>("Actions").Visible = ready || discovery && ProbeShortfall > 0 && _track.Visible;
        _track.SizeFlagsHorizontal = discovery ? SizeFlags.ExpandFill : SizeFlags.Fill;
        root.GetNode<Control>("Empty").Visible = discovery;
        _statusLabel.Text = _gameState.SaveError;
        if (ready) ShowDiscoveryDetails(_catalogList.GetSelectedItems().FirstOrDefault(),true);
        GameUi.FocusLine(false,true,root.GetNode("Navigation").GetChildren().OfType<Button>().ToArray());
        if (discovery) GameUi.FocusLine(false,true,root.GetNode("ProbeButtons").GetChildren().OfType<Button>().ToArray());
        LinkSystems();
        root.GetNode<Control>("Shortcuts").QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (_deck.Visible && _deck.TravelShortcut(e))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_panel.Visible && !_gameState.FullKit && _catalogList.IsVisibleInTree() && GameSettings.SwitchSide(e))
        {
            if (_catalogList.HasFocus()) FocusArea();
            else _catalogList.GrabFocus();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is not (InputEventKey { Pressed: true, Echo: false } or InputEventJoypadButton { Pressed: true })) return;
        if (!_panel.Visible && !_deck.Visible) return;
        int step = GameSettings.PageStep(e);
        if (e.IsActionPressed("inventory") || e.IsActionPressed("stats"))
        {
            GetViewport().SetInputAsHandled();
            OpenGear(e.IsActionPressed("stats"));
        }
        else if (_panel.Visible && e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ReturnToDeck();
        }
        else if (_panel.Visible && step != 0)
        {
            GetViewport().SetInputAsHandled();
            SwitchPage(step);
        }
        else if (_deck.Visible && e.IsActionPressed("ride_pause"))
        {
            GetViewport().SetInputAsHandled();
            GameMenu.Pause(this);
        }
        else if (_deck.Visible && e.IsActionPressed("interact") && _deck.Nearby is { } station)
        {
            GetViewport().SetInputAsHandled();
            Interact(station);
        }
    }

    private void OpenGear(bool stats)
    {
        bool fromDeck = _deck.Visible;
        var origin = GetViewport().GuiGetFocusOwner();
        _deck.Suspend();
        _panel.Hide();
        var screen = new InventoryScreen { Name = "Loadout" };
        AddChild(screen);
        screen.Open(_gameState, null, () =>
        {
            if (!fromDeck) _panel.Show();
            RefreshStorage();
            ShowPage(_systems.Visible);
            if (fromDeck) { ReturnToDeck(); return; }
            if (origin != null && origin.IsVisibleInTree() && origin is not BaseButton { Disabled:true }) origin.GrabFocus();
            else GetNode<Button>($"{ContentRoot}/Navigation/{(stats ? "Stats" : "Gear")}").GrabFocus();
        }, stats,compareReward:CompareOnArrival);
        CompareOnArrival = null;
    }

    private void LaunchProbe(ProbeTier probeTier,DestinationType? alternate = null,MineralType? target = null)
    {
        var discovery = _gameState.Probe(probeTier,alternate,target);
        if (discovery == null)
        {
            _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError :
                $"Requires {Campaign.ProbeCost(_gameState.Data,probeTier)} scrap.";
            return;
        }
        _scanning = false;
        PopulateSectors();
        _sector.Select(_sector.GetItemIndex(discovery.Sector+1));
        RefreshCatalog(discovery.Id);
        ShowPage(false);
        _preview.Survey(_gameState.Settings);
        FocusArea();
    }

    private void RefreshCatalog(string? selectedDiscoveryId = null)
    {
        _catalogList.Clear();
        _discoveryIds.Clear();

        int sector = _sector.GetSelectedId() - 1;
        var names = _gameState.SiteLabels();
        _catalogList.FixedIconSize = new(20,20);
        foreach (var discovery in _gameState.GetDiscoveries().Where(d => sector < 0 || d.Sector == sector).OrderByDescending(d => d.Sector))
        {
            int size = _gameState.FullKit ? 0 : Campaign.VisibleAreas(_gameState.Data,discovery);
            string range = size > 0 ? $"{discovery.Areas.Take(size).Count(a => a.Clears > 0)}/{size}" : $"Tier {discovery.DifficultyTier}";
            var saved = size == 0 ? null : discovery.Areas.Take(size)
                .Where(a => a.Clears==0 && a.StagesCleared>0).MaxBy(a => a.StagesCleared);
            if (saved != null) range = $"{saved.StagesCleared}/{saved.Approach.Length+1} saved";
            int row = _catalogList.AddItem($"{names[discovery]}   {range}",EquipmentArt.Icon(discovery.PrimaryMineral.ToString()));
            _catalogList.SetItemTooltip(row,$"{Campaign.Sectors[discovery.Sector]} · {discovery.DisplayName}\n" +
                $"{Faction.Control(discovery)}\n{discovery.Deposits} · {discovery.Clears} clears" +
                (saved==null ? "" : $"\n{range} · Continue {saved.StageLabel}"));
            _discoveryIds.Add(discovery.Id);
        }

        RefreshStorage();

        if (_discoveryIds.Count == 0)
        {
            GameUi.SetEnabled(_launchButton,false);
            return;
        }

        var selectedIndex = _discoveryIds.FindIndex(id =>
        {
            var site = _gameState.GetDiscovery(id)!;
            int index = _gameState.NextArea(site);
            return index >= 0 && site.Areas[index].StagesCleared > 0;
        });
        if (selectedIndex < 0) selectedIndex = _discoveryIds.FindIndex(id => _gameState.NextArea(_gameState.GetDiscovery(id)!) >= 0);
        if (selectedIndex < 0) selectedIndex = 0;
        if (string.IsNullOrEmpty(selectedDiscoveryId) == false)
        {
            var foundIndex = _discoveryIds.IndexOf(selectedDiscoveryId);
            if (foundIndex >= 0)
            {
                selectedIndex = foundIndex;
            }
        }

        _catalogList.Select(selectedIndex);
        ShowDiscoveryDetails(selectedIndex);
    }

    private void Purchase(GameState.Upgrade upgrade)
    {
        _gameState.Purchase(upgrade);
        RefreshStorage();
        _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError : $"{upgrade} upgraded to level {_gameState.Level(upgrade)}.";
    }

    private void RefreshStorage()
    {
        var data = _gameState.Data;
        var focus = GetViewport().GuiGetFocusOwner();
        RefreshProbes();
        RefreshRecipeMarkers();
        _summaryLabel.Text = $"{EquipmentArt.Inline("Power",21)} [color=#ffcc44]Power {_gameState.Power}[/color]     {MaterialTable.Storage(_gameState)}";
        _summaryLabel.TooltipText = $"{data.CompletedMissionCount} extractions, {data.FailedMissionCount} failed rides";
        SetUpgrade(_hull, GameState.Upgrade.Hull);
        if (Campaign.Gate(data))
        {
            _travel.Text = $"Upgrade engine and travel to {Campaign.Sectors[data.Sector + 1]} · {Campaign.EngineCost(data)} scrap";
            GameUi.SetEnabled(_travel,data.Scrap >= Campaign.EngineCost(data));
        }
        void SystemButton(string name, int level, int cap)
        {
            if (data.CampaignVersion == 0) return;
            var b = _systems.GetNode<Button>(name);
            int cost = _gameState.SystemCost(level);
            GameUi.SetEnabled(b,level < cap && data.TotalMinerals >= cost);
            _systems.GetNode<Label>(name+"Level").Text = $"{name}   {level}/{cap}";
            b.Text = level >= cap ? (name == "Core" ? "Advance campaign" : "Upgrade core first") :
                b.Disabled ? $"Requires {cost} minerals" : $"Upgrade · {cost} minerals";
        }
        SystemButton("Reactor",data.Reactor,_gameState.SystemLimit);
        SystemButton("Armor",data.Armor,_gameState.SystemLimit);
        SystemButton("Core",data.Core,data.Sector + 1 + data.Prestige);
        SetUpgrade(_ollie, GameState.Upgrade.Ollie);
        GameUi.SetEnabled(_miningShip,data.MiningShipLevel < GameState.MaxLevel && data.Scrap >= _gameState.MiningUpgradeCost);
        _systems.GetNode<Label>("MiningShipLevel").Text = $"Mining ship   {data.MiningShipLevel}/{GameState.MaxLevel}";
        _miningShip.Text = data.MiningShipLevel >= GameState.MaxLevel ? "Max level" :
            $"{(_miningShip.Disabled ? "Requires" : "Upgrade ·")} {_gameState.MiningUpgradeCost} scrap";
        if (_systems.IsVisibleInTree()) LinkSystems();
        if (focus is Button { Disabled:true } && focus.GetParent() == _systems)
        {
            var next = _systems.GetChildren().OfType<Button>().Where(b => !b.Disabled)
                .MinBy(b => System.Math.Abs(b.GetIndex()-focus.GetIndex()));
            (next ?? GetNode<Button>($"{ContentRoot}/Navigation/Upgrades")).GrabFocus();
        }
    }

    private void LinkSystems()
    {
        var tab = GetNode<Button>($"{ContentRoot}/Navigation/Upgrades");
        GameUi.FocusLine(true,false,[tab,.. _systems.GetChildren().OfType<Button>()]);
    }

    private void SetUpgrade(Button button, GameState.Upgrade upgrade)
    {
        GameUi.SetEnabled(button,_gameState.CanUpgrade(upgrade));
        int level = _gameState.Level(upgrade);
        int cost = _gameState.Cost(upgrade);
        int scrap = System.Math.Min(_gameState.Data.Scrap, cost);
        string price = scrap == cost ? $"{cost} scrap" : $"{scrap} scrap + {cost - scrap} minerals";
        _systems.GetNode<Label>($"{button.Name}Level").Text = $"{upgrade}   {level}/{GameState.MaxLevel}";
        button.Text = level >= GameState.MaxLevel ? "Max level" : button.Disabled
            ? $"Need {cost - scrap - _gameState.GetTotalRecoveredMinerals()} more scrap or minerals" : $"Upgrade · {price}";
    }

    private void OnCatalogItemSelected(long index)
    {
        ShowDiscoveryDetails((int)index);
    }

    private void ShowDiscoveryDetails(int index,bool retainArea = false)
    {
        if (index < 0 || index >= _discoveryIds.Count)
        {
            _detailLabel.Text = "No destination selected.";
            GameUi.SetEnabled(_launchButton,false);
            return;
        }

        var discovery = _gameState.GetDiscovery(_discoveryIds[index]);
        if (discovery == null)
        {
            _detailLabel.Text = "Selected destination could not be loaded.";
            GameUi.SetEnabled(_launchButton,false);
            return;
        }

        _preview.ShowSite(discovery);
        _catalogList.EnsureCurrentIsVisible();
        static string Ore(MineralType mineral) => $"{EquipmentArt.Inline(mineral.ToString(),17)} " +
            $"[color=#{EquipmentArt.Mineral(mineral).ToHtml(false)}]{mineral}[/color]";
        _survey.Text = $"[b]{_preview.SiteType.ToUpperInvariant()}[/b]\n" +
            $"Main    {Ore(discovery.PrimaryMineral)}\nOther   {Ore(discovery.SecondaryMineral)}" +
            (discovery.ThirdMineral is { } third ? $"    {Ore(third)}" : "");
        _survey.TooltipText = $"{Faction.Control(discovery)}\n{discovery.Deposits}";
        // The sector filter already names the sector unless it shows all destinations.
        _conditions.Text = (_sector.GetSelectedId() == 0 ? $"{Campaign.Sectors[discovery.Sector]}\n" : "") +
            Campaign.Conditions[discovery.Sector];
        SelectArea(discovery,retainArea ? _areaIndex : System.Math.Max(0,_gameState.NextArea(discovery)));
    }

    private void OnLaunchPressed()
    {
        var selectedItems = _catalogList.GetSelectedItems();
        if (selectedItems.Length == 0)
        {
            _statusLabel.Text = "Select a destination first.";
            return;
        }

        var index = selectedItems[0];
        var discoveryId = _discoveryIds[index];
        if (!_gameState.PrepareMission(discoveryId, _areaIndex))
        {
            _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError : "Failed to prepare mission.";
            return;
        }

        _gameState.Sounds.Play(GameAudio.Cue.Launch);
        if (GetTree().ChangeSceneToFile("res://scenes/world/World.tscn") != Error.Ok)
        {
            _gameState.CancelLaunch();
            _statusLabel.Text = "Unable to land. Your chart is unchanged.";
        }
    }
}
