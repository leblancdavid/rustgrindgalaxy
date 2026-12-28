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
    private string _shipSite = "", _drillSite = "";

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
        var title = GameUi.Title(_hangar ? "Hangar   /   Expeditions" : "Foundry   /   Materials",23);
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
            panel.AddThemeStyleboxOverride("panel",GameUi.Box("17243d","445c81",14));
            columns.AddChild(panel);
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation",10);
            panel.AddChild(column);
            column.AddChild(GameUi.Heading(title.ToUpperInvariant(),16));
            return column;
        }
        var main = Column(_hangar ? "Mining ship" : "Refine   /   1 raw → 1 plasma",_hangar ? 406 : 500);
        var side = Column(_hangar ? "Drill" : "Craft tools",0);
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
            var expedition = OrbitPreview.Create(new("52d8f2"),126);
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
                Add(main,"Collect", _state.ExpeditionReady ? $"Unload {data.ExpeditionYield} {site.PrimaryMineral}" : "Returns after one clear",
                    _state.ExpeditionReady, () => Refresh(_state.CollectExpedition()));
            }
            else
            {
                var sites = _state.GetDiscoveries();
                main.AddChild(new Label { Text = sites.Count == 0 ? "Find sites at the Bridge."
                    : "Primary mineral   ·   Returns after one clear" });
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
                var output = new Label { Text = $"Online   /   {data.DrillTrips} clears left\n+{data.Drills} {mine?.SecondaryMineral} per clear" };
                if (mine != null) EquipmentArt.Prefix(output,mine.SecondaryMineral.ToString(),30);
                side.AddChild(output);
            }
            else if (mines.Length > 0)
            {
                side.AddChild(new Label { Text = "Secondary mineral   ·   Automatic collection" });
                var target = new OptionButton { Name = "Seam", AccessibilityName = "Drill site" };
                foreach (var mine in mines) target.AddItem($"{names[mine]} · +{2+data.Sector} {mine.SecondaryMineral} × 5 clears");
                target.Select(Math.Max(0,Array.FindIndex(mines,site => site.Id == _drillSite)));
                seam.ShowSite(mines[target.Selected],true);
                target.ItemSelected += _ =>
                {
                    _drillSite = mines[target.Selected].Id;
                    seam.ShowSite(mines[target.Selected],true);
                };
                side.AddChild(target);
                var deploy = new Button { Name = "Drill", Text = "Deploy drill · 4 scrap",
                    TooltipText = "Automatically collects secondary minerals for your next five successful missions." };
                GameUi.SetEnabled(deploy,data.Scrap >= 4);
                side.AddChild(deploy);
                deploy.Pressed += () => Refresh(_state.DeployDrill(mines[target.Selected].Id));
                GameUi.InlineChoice(target,() => (deploy.Disabled ? back : deploy).GrabFocus());
                GameUi.SetEnabled(target,mines.Length > 1);
            }
            else side.AddChild(new Label { Text = "Clear a site to deploy a drill." });
        }
        else
        {
            var extractor = new Label { Text = $"Extractors   /   {data.Extractors}\nRemove a part intact." };
            EquipmentArt.Prefix(extractor,"Extractor",30);
            side.AddChild(extractor);
            Add(side,"BuyExtractor","Craft extractor   ·   3 scrap",data.WorkshopUnlocked && data.Scrap >= 3,
                () => Refresh(_state.CraftTool(GameState.Work.BuyExtractor)));
            var installer = new Label { Text = $"Installers   /   {data.Installers}\nFit a part in an empty socket." };
            EquipmentArt.Prefix(installer,"Installer",30);
            side.AddChild(installer);
            Add(side,"BuyInstaller","Craft installer   ·   2 scrap",data.WorkshopUnlocked && data.Scrap >= 2,
                () => Refresh(_state.CraftTool(GameState.Work.BuyInstaller)));
            if (!data.WorkshopUnlocked) side.AddChild(new Label { Text = "Unlock at Augments after one clear.", AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new("ffd493") });
            var table = new GridContainer { Columns = 5 };
            table.AddThemeConstantOverride("v_separation",8);
            GameUi.StripeRows(table);
            main.AddChild(table);
            void Cell(string value,int width,bool header = false)
            {
                var cell = header ? GameUi.Heading(value,14) : new Label { Text = value };
                cell.CustomMinimumSize = new(width,0);
                cell.SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill;
                cell.HorizontalAlignment = width == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                table.AddChild(cell);
            }
            Cell("Mineral",0,true);
            Cell("Raw",46,true);
            Cell("Plasma",56,true);
            Cell("",84);
            Cell("",84);
            foreach (var mineral in MineralWheel.Order)
            {
                int count = data.RecoveredMinerals.GetValueOrDefault(mineral.ToString());
                var plasma = data.Plasma.GetValueOrDefault(mineral);
                Cell(mineral.ToString(),0);
                var label = table.GetChild<Label>(-1);
                label.AddThemeColorOverride("font_color",EquipmentArt.Mineral(mineral));
                EquipmentArt.Prefix(label,mineral.ToString(),24);
                Cell(count.ToString(),46);
                Cell(plasma.ToString(),56);
                foreach (bool all in new[] { false,true })
                {
                    var refine = new Button { Name = mineral + (all ? "All" : ""), Text = all ? "Refine all" : "Refine 1",
                        CustomMinimumSize = new(84,32) };
                    GameUi.SetEnabled(refine,data.WorkshopUnlocked && count > 0);
                    table.AddChild(refine);
                    refine.Pressed += () => Refresh(_state.RefineMineral(mineral,all));
                }
            }
        }
        static Button[] Enabled(Control column) => column.FindChildren("*","Button",owned:false)
            .OfType<Button>().Where(b => !b.Disabled).ToArray();
        _left = Enabled(main);
        _right = Enabled(side);
        if (_hangar) GameUi.FocusLine(true,false,_left);
        else
        {
            // The Foundry has two actions per available mineral. Stay in the
            // same column when skipping rows that have no raw material.
            for (int column=0;column<2;column++)
                GameUi.FocusLine(true,false,_left.Where((_,i) => i%2 == column).ToArray());
        }
        GameUi.FocusLine(true,false,_right);
        foreach (var button in _left) button.FocusEntered += () => _lastLeft = button.Name;
        foreach (var button in _right) button.FocusEntered += () => _lastRight = button.Name;
        if (message.Length > 0)
            footer.AddChild(new Label { Text = message, Modulate = new("ffcf82"), SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var hints = GameUi.Shortcuts(footer,_state.Settings,focus =>
        {
            bool choosing = focus is OptionButton;
            string action = !choosing ? "Select" : focus.Name == "Destination" ? "Go to Dispatch" :
                _right.Length > 1 ? "Go to Deploy" : "Done";
            return [(_state.Settings.SideHint,_left.Length > 0 && _right.Length > 0 ? "Switch side" : ""),
                ("← →",choosing ? "Destination" : ""),(_state.Settings.AcceptHint,action)];
        });
        hints.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hints.SizeFlagsStretchRatio = 1.5f;
        hints.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        footer.MoveChild(back,-1);
        // Rebuilds replace every button. Keep a repeatable action under the cursor.
        var enabled = _left.Concat(_right);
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
            var sameKind = other.Where(b => (b is OptionButton) == (focus is OptionButton));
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
