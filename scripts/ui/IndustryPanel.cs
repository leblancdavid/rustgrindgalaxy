using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class IndustryPanel : PanelContainer
{
    private readonly VBoxContainer _rows = new();
    private GameState _state = null!;
    private Action _close = null!;
    private Button[] _left = [], _right = [];
    private string _lastLeft, _lastRight;
    private bool _hangar;
    private Texture2D _ship;
    private string _shipSite = "", _drillSite = "";
    private MineralType? _mineral;
    private int _effectIndex, _trickIndex;

    public void Open(GameState state, ShipDeck.Station station, Action close)
    {
        _state = state;
        _close = close;
        _hangar = station == ShipDeck.Station.Hangar;
        Theme = GameUi.Create();
        GameUi.Frame(this);
        Size = new(900, 462);
        _rows.AddThemeConstantOverride("separation",10);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        var margin = new MarginContainer();
        AddChild(margin);
        foreach (string side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride($"margin_{side}", 20);
        margin.AddChild(_rows);
        Refresh(state.SaveError);
    }

    private void Refresh(string message)
    {
        var prior = GetViewport().GuiGetFocusOwner()?.Name;
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
        var data = _state.Data;
        var top = new HBoxContainer();
        _rows.AddChild(top);
        var title = GameUi.Title(_hangar ? "Hangar   /   Expeditions" : "Foundry   /   Crafting",23,
            () => EquipmentArt.StationIcon(_hangar ? ShipDeck.Station.Hangar : ShipDeck.Station.Mining));
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(title);
        top.AddChild(new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off, SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Text = MaterialTable.Storage(_state,_hangar) });
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation",20);
        _rows.AddChild(columns);
        VBoxContainer Column(string title, int width)
        {
            var panel = new PanelContainer { CustomMinimumSize = new(width,0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var padding = new StyleBoxEmpty();
            padding.SetContentMarginAll(14);
            panel.AddThemeStyleboxOverride("panel",padding);
            if (width==0)
                panel.Draw += () => GameUi.Wash(panel,new(-10,12,1,panel.Size.Y-24),new("678db8af"),new("678db828"),true);
            columns.AddChild(panel);
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation",10);
            panel.AddChild(column);
            column.AddChild(GameUi.Heading(title.ToUpperInvariant(),16));
            return column;
        }
        var main = Column(_hangar ? "Mining ship" : "Socket part   /   Common",_hangar ? 406 : 444);
        var side = Column(_hangar ? "Drill" : "Tools   /   Any minerals",0);
        Button Add(Container parent, string name, string text, bool enabled, Action action)
        {
            var button = new Button { Name = name, Text = text, CustomMinimumSize = new(0,36) };
            GameUi.SetEnabled(button,enabled);
            if (name is "Collect" or "Dispatch") GameUi.Primary(button);
            button.Pressed += action;
            parent.AddChild(button);
            return button;
        }
        var footer = new HBoxContainer();
        _rows.AddChild(footer);
        var back = Add(footer,"Return","",true,Close);
        GameUi.BackHint(back,_state.Settings,"Deck");
        var names = _state.SiteLabels();
        if (_hangar)
        {
            _ship ??= GameUi.MinerPortrait(this,new PlaceholderModels());
            var expedition = OrbitPreview.Create(new("52d8f2"),126,_ship);
            var seam = OrbitPreview.Create(new("ffc163"),126);
            main.AddChild(expedition);
            side.AddChild(seam);
            var site = _state.GetDiscovery(data.ExpeditionDestination);
            if (site != null)
            {
                expedition.ShowSite(site);
                var cargo = new Label { Text = $"{(_state.ExpeditionReady ? "Docked" : "Mining")}   /   {names[site]}\nCargo   {data.ExpeditionYield} {site.PrimaryMineral}" };
                EquipmentArt.Prefix(cargo,site.PrimaryMineral.ToString(),30);
                main.AddChild(cargo);
                Add(main,"Collect", _state.ExpeditionReady ? $"Unload {data.ExpeditionYield} {site.PrimaryMineral}" : "Returns after one extraction",
                    _state.ExpeditionReady, () => Refresh(_state.CollectExpedition()));
            }
            else
            {
                var sites = _state.GetDiscoveries();
                main.AddChild(new Label { Text = sites.Count == 0 ? "Find sites at the Bridge."
                    : "Main mineral   ·   Returns after one extraction" });
                if (sites.Count > 0)
                {
                    var target = new OptionButton { Name = "Destination", AccessibilityName = "Mining ship destination" };
                    foreach (var d in sites)
                    {
                        target.AddItem($"{names[d]}   ·   {_state.MiningYield} {d.PrimaryMineral}");
                        if (d.Id == _shipSite) target.Select(target.ItemCount-1);
                    }
                    expedition.ShowSite(sites[target.Selected]);
                    target.ItemSelected += _ =>
                    {
                        _shipSite = sites[target.Selected].Id;
                        expedition.ShowSite(sites[target.Selected]);
                    };
                    main.AddChild(target);
                    var dispatch = Add(main,"Dispatch", "Dispatch   ·   Free", true, () =>
                        Refresh(_state.DispatchMiningShip(sites[target.Selected].Id)));
                    GameUi.InlineChoice(target,() => dispatch.GrabFocus());
                    GameUi.SetEnabled(target,sites.Count > 1);
                }
            }
            var mines = data.Discoveries.Where(site => site.Clears > 0).ToArray();
            if (data.DrillTrips > 0)
            {
                var mine = _state.GetDiscovery(data.DrillSite);
                if (mine != null) seam.ShowSite(mine,true);
                var output = new Label { Text = $"Online   /   {data.DrillTrips} remaining\n+{data.Drills} {mine?.SecondaryMineral} per extraction" };
                if (mine != null) EquipmentArt.Prefix(output,mine.SecondaryMineral.ToString(),30);
                side.AddChild(output);
            }
            else if (mines.Length > 0)
            {
                side.AddChild(new Label { Text = "Secondary mineral   ·   Automatic collection" });
                var target = new OptionButton { Name = "Seam", AccessibilityName = "Drill site" };
                foreach (var mine in mines) target.AddItem($"{names[mine]} · +{2+data.Sector} {mine.SecondaryMineral} × 5");
                target.Select(Math.Max(0,Array.FindIndex(mines,site => site.Id == _drillSite)));
                seam.ShowSite(mines[target.Selected],true);
                target.ItemSelected += _ =>
                {
                    _drillSite = mines[target.Selected].Id;
                    seam.ShowSite(mines[target.Selected],true);
                };
                side.AddChild(target);
                var deploy = new Button { Name = "Drill", Text = $"Deploy drill · {Campaign.DrillCost} scrap",
                    TooltipText = "Automatically collects secondary minerals on your next five extractions." };
                GameUi.SetEnabled(deploy,data.Scrap >= Campaign.DrillCost);
                side.AddChild(deploy);
                deploy.Pressed += () => Refresh(_state.DeployDrill(mines[target.Selected].Id));
                GameUi.InlineChoice(target,() => (deploy.Disabled ? back : deploy).GrabFocus());
                GameUi.SetEnabled(target,mines.Length > 1);
            }
            else side.AddChild(new Label { Text = "Clear an area to deploy a drill." });
        }
        else
        {
            void Tool(GameState.Work action, string icon, int count, string use, (int Scrap,int Minerals) price)
            {
                var label = new Label { Text = $"{icon}   ×{count}   /   {use}" };
                EquipmentArt.Prefix(label,icon,29);
                side.AddChild(label);
                Add(side,action.ToString(),$"Craft   ·   {price.Scrap} scrap + {price.Minerals} minerals",
                    data.WorkshopUnlocked && data.Scrap >= price.Scrap && data.TotalMinerals >= price.Minerals,
                    () => Refresh(_state.CraftTool(action)));
            }
            Tool(GameState.Work.BuyExtractor,"Extractor",data.Extractors,"Remove a part intact",Campaign.ExtractorCost);
            Tool(GameState.Work.BuyInstaller,"Installer",data.Installers,"Fit a part in a socket",Campaign.InstallerCost);
            Tool(GameState.Work.BuyTuner,"Tuner",data.Tuners,"Tune power or speed",Campaign.TunerCost);
            side.AddChild(new Label { Text = data.WorkshopUnlocked ? "Uses your largest mineral stacks first."
                : "Unlock at Augments after one clear.", Modulate = data.WorkshopUnlocked ? GameUi.Muted : GameUi.Amber });

            main.AddThemeConstantOverride("separation",7);
            OptionButton Choice(string name, string label)
            {
                var field = new OptionButton { Name = name, AccessibilityName = label, CustomMinimumSize = new(0,34) };
                main.AddChild(field);
                return field;
            }
            var stock = data.RecoveredMinerals;
            _mineral ??= MineralWheel.Order.MaxBy(m => stock.GetValueOrDefault(m));
            var mineral = Choice("Mineral","Recipe mineral");
            foreach (var m in MineralWheel.Order)
            {
                EquipmentArt.AddChoice(mineral,EquipmentArt.Icon(m.ToString()),$"{m}   /   {stock.GetValueOrDefault(m)} stored");
                if (m == _mineral) mineral.Select(mineral.ItemCount-1);
            }
            var effect = Choice("Effect","Part effect");
            var trick = Choice("Family","Preview on trick");
            var families = SubmoduleCatalog.Families;
            foreach (var type in families.Take(data.Sector >= 2 ? 4 : 3))
                EquipmentArt.AddChoice(trick,EquipmentArt.Icon(type.ToString()),$"Preview on   /   {type}");
            trick.Select(_trickIndex);
            var badge = new TextureRect { CustomMinimumSize = new(52,52), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
            var preview = new HBoxContainer();
            main.AddChild(preview);
            preview.AddChild(badge);
            var description = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new(0,80), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            description.AddThemeFontSizeOverride("font_size",14);
            description.AddThemeConstantOverride("line_spacing",2);
            preview.AddChild(description);
            var bonus = new RichTextLabel { Name = "RecipeBonus", BbcodeEnabled = true, HintUnderlined = false,
                FitContent = true, ScrollActive = false };
            bonus.AddThemeFontOverride("normal_font",GameUi.Italic);
            bonus.AddThemeFontSizeOverride("normal_font_size",14);
            bonus.AddThemeColorOverride("default_color",GameUi.Mint);
            main.AddChild(bonus);
            SubmoduleActive[] choices = [];
            var craft = Add(main,"CraftPart","",false,() =>
                Refresh(_state.CraftPart(choices[_effectIndex].Id,families[_trickIndex])));
            GameUi.Primary(craft);
            void ShowRecipe()
            {
                _effectIndex = effect.Selected;
                _trickIndex = trick.Selected;
                var active = choices[_effectIndex];
                badge.Texture = EquipmentArt.PartIcon(active);
                description.Text = $"Start / Complete: {active.OneShot}\nDuring: {active.During}";
                var family = families[_trickIndex];
                var stat = PassiveCatalog.FamilyBonus(family,active.Role != SubmoduleRole.Offense);
                var scale = family == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1;
                var roll = new PassiveRoll(stat.Id,stat.Minimum);
                bonus.Text = new EquipmentArt.RollBadge(roll).Inline(stat.Describe(roll.Value*scale)) + "   ·   Adapts on install";
                var price = Campaign.PartCost;
                craft.Text = $"Craft part   ·   {price.Scrap} scrap + {price.Minerals} {active.Mineral}";
                GameUi.SetEnabled(craft,data.WorkshopUnlocked && data.Scrap >= price.Scrap &&
                    stock.GetValueOrDefault(active.Mineral) >= price.Minerals);
                GameUi.FocusLine(true,false,mineral,effect,trick,craft);
            }
            void ListParts()
            {
                _mineral = MineralWheel.Order[mineral.Selected];
                choices = SubmoduleCatalog.Actives.Where(a => a.Mineral == _mineral).ToArray();
                effect.Clear();
                foreach (var part in choices)
                    EquipmentArt.AddChoice(effect,EquipmentArt.PartIcon(part),$"{part.Role}   /   {part.Name}");
                effect.Select(_effectIndex);
                ShowRecipe();
            }
            mineral.ItemSelected += _ => ListParts();
            effect.ItemSelected += _ => ShowRecipe();
            trick.ItemSelected += _ => ShowRecipe();
            GameUi.InlineChoice(mineral,() => effect.GrabFocus());
            GameUi.InlineChoice(effect,() => trick.GrabFocus());
            GameUi.InlineChoice(trick,() => (craft.Disabled ? mineral : craft).GrabFocus());
            ListParts();
        }
        static Button[] Enabled(Control column) => column.FindChildren("*","Button",owned:false)
            .OfType<Button>().Where(b => !b.Disabled).ToArray();
        _left = _hangar ? Enabled(main) : main.GetChildren().OfType<Button>().ToArray();
        _right = Enabled(side);
        GameUi.FocusLine(true,false,_left);
        GameUi.FocusLine(true,false,_right);
        foreach (var button in _left) button.FocusEntered += () => _lastLeft = button.Name;
        foreach (var button in _right) button.FocusEntered += () => _lastRight = button.Name;
        if (message.Length > 0)
            footer.AddChild(new Label { Text = message, Modulate = new("ffcf82"), SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var hints = GameUi.Shortcuts(footer,_state.Settings,focus =>
        {
            bool choosing = focus is OptionButton;
            string action = !choosing ? "Select" : !_hangar ? "Next" : focus.Name == "Destination" ? "Go to Dispatch" :
                _right.Length > 1 ? "Go to Deploy" : "Done";
            return [(_state.Settings.SideHint,_left.Length > 0 && _right.Length > 0 ? "Switch side" : ""),
                ("← →",choosing ? (_hangar ? "Destination" : "Change") : ""),(_state.Settings.AcceptHint,action)];
        });
        hints.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hints.SizeFlagsStretchRatio = 1.5f;
        hints.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        footer.MoveChild(back,-1);
        // Rebuilds replace every button. Keep a repeatable action under the cursor.
        var enabled = _left.Concat(_right).Where(b => !b.Disabled);
        var next = enabled.FirstOrDefault(b => b.Name == prior)
            ?? enabled.FirstOrDefault(b => b.Name == "Collect" || b.Name == "Dispatch")
            ?? enabled.FirstOrDefault();
        (next ?? back).GrabFocus();
    }

    private void Close()
    {
        QueueFree();
        _close();
    }

    public override void _Input(InputEvent e)
    {
        if ((GameSettings.SwitchSide(e) || GameSettings.TabStep(e) != 0) && _left.Length > 0 && _right.Length > 0)
        {
            var focus = GetViewport().GuiGetFocusOwner();
            bool left = _left.Contains(focus);
            var other = left ? _right : _left;
            var sameKind = other.Where(b => !b.Disabled && (!_hangar || (b is OptionButton) == (focus is OptionButton)));
            var next = sameKind.FirstOrDefault(b => b.Name == (left ? _lastRight : _lastLeft)) ?? sameKind.FirstOrDefault();
            (next ?? other[0]).GrabFocus();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
