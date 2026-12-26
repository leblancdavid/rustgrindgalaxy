using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class IndustryPanel : PanelContainer
{
    private readonly VBoxContainer _rows = new();
    private GameState _state = null!;
    private Action _close = null!;
    private bool _hangar;
    private string _selectedSite = "";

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
            var button = new Button { Name = name, Text = text, Disabled = !enabled, CustomMinimumSize = new(0,36) };
            if (name is "Collect" or "Dispatch") GameUi.Primary(button);
            button.Pressed += action;
            parent.AddChild(button);
            return button;
        }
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
                    var target = new OptionButton { Name = "Destination", FitToLongestItem = false };
                    foreach (var d in sites) target.AddItem($"{names[d]}   ·   {_state.MiningYield} {d.PrimaryMineral}");
                    expedition.ShowSite(sites[target.Selected]);
                    target.ItemSelected += _ => expedition.ShowSite(sites[target.Selected]);
                    main.AddChild(target);
                    Add(main,"Dispatch", "Dispatch   ·   Free", true, () =>
                        Refresh(_state.DispatchMiningShip(sites[target.Selected].Id)));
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
                var target = new OptionButton { Name = "Seam", FitToLongestItem = false };
                foreach (var mine in mines) target.AddItem($"{names[mine]} · +{2+data.Sector} {mine.SecondaryMineral} × 5 clears");
                target.Select(Math.Max(0,Array.FindIndex(mines,site => site.Id == _selectedSite)));
                seam.ShowSite(mines[target.Selected],true);
                target.ItemSelected += _ =>
                {
                    _selectedSite = mines[target.Selected].Id;
                    seam.ShowSite(mines[target.Selected],true);
                };
                side.AddChild(target);
                var deploy = new Button { Name = "Drill", Text = "Deploy drill · 4 scrap", Disabled = data.Scrap < 4,
                    TooltipText = "Automatically collects secondary minerals for your next five successful missions." };
                side.AddChild(deploy);
                deploy.Pressed += () => Refresh(_state.DeployDrill(mines[target.Selected].Id));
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
                        Disabled = !data.WorkshopUnlocked || count == 0, CustomMinimumSize = new(84,32) };
                    table.AddChild(refine);
                    refine.Pressed += () =>
                    {
                        Refresh(_state.RefineMineral(mineral,all));
                        if (_rows.FindChild(mineral.ToString(),true,false) is Button { Disabled: false } next) next.GrabFocus();
                    };
                }
            }
        }
        var footer = new HBoxContainer();
        _rows.AddChild(footer);
        footer.AddChild(new Label { Text = message, Modulate = new("ffcf82"), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var back = Add(footer,"Return","",true,Close);
        GameUi.BackHint(back,_state.Settings,"Deck");
        back.GrabFocus();
    }

    private void Close()
    {
        QueueFree();
        _close();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
