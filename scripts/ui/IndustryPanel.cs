using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class IndustryPanel : PanelContainer
{
    private readonly VBoxContainer _rows = new();
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private GameState _state = null!;
    private Action _close = null!;
    private bool _hangar;
    private string _selectedSite = "";

    public void Open(GameState state, ShipDeck.Station station, Action close)
    {
        _state = state;
        _close = close;
        _hangar = station == ShipDeck.Station.Hangar;
        Size = new(780, _hangar ? 320 : 494);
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
            if (child != _status) child.QueueFree();
        }
        var data = _state.Data;
        var top = new HBoxContainer();
        _rows.AddChild(top);
        top.AddChild(new Label { Text = _hangar ? "Hangar" : "Mining", Modulate = new Color("63e6ff"),
            SizeFlagsHorizontal = SizeFlags.ExpandFill });
        top.AddChild(new Label { Text = _hangar ? $"Ship level {data.MiningShipLevel}   ·   {_state.MiningYield} minerals per trip" :
            $"{data.Scrap} scrap   ·   {_state.GetTotalRecoveredMinerals()} raw   ·   {data.Plasma.Values.Sum()} plasma", Modulate = new Color("ffcf82") });
        Button Add(string name, string text, bool enabled, Action action)
        {
            var button = new Button { Name = name, Text = text, Disabled = !enabled, CustomMinimumSize = new(0,36) };
            button.Pressed += action;
            _rows.AddChild(button);
            return button;
        }
        var names = _state.SiteLabels();
        if (_hangar)
        {
            var site = _state.GetDiscovery(data.ExpeditionDestination);
            if (site != null)
            {
                _rows.AddChild(new Label { Text = $"\n{(_state.ExpeditionReady ? "Docked" : "Mining")}   /   {names[site]}\nCargo   {data.ExpeditionYield} {site.PrimaryMineral}" });
                Add("Collect", _state.ExpeditionReady ? $"Unload {data.ExpeditionYield} {site.PrimaryMineral}" : "Complete a mission to bring the ship back",
                    _state.ExpeditionReady, () => Refresh(_state.CollectExpedition()));
            }
            else
            {
                var sites = _state.GetDiscoveries();
                _rows.AddChild(new Label { Text = sites.Count == 0 ? "\nNo mining sites yet. Launch a probe at the bridge."
                    : "\nChoose a destination. The ship returns after one successful mission." });
                if (sites.Count > 0)
                {
                    var target = new OptionButton { Name = "Destination" };
                    foreach (var d in sites) target.AddItem($"{names[d]}   ·   {_state.MiningYield} {d.PrimaryMineral}");
                    _rows.AddChild(target);
                    Add("Dispatch", "Dispatch mining ship · Free", true, () =>
                        Refresh(_state.DispatchMiningShip(sites[target.Selected].Id)));
                }
            }
        }
        else
        {
            var mines = data.Discoveries.Where(site => site.Clears > 0).ToArray();
            if (data.DrillTrips > 0)
                _rows.AddChild(new Label { Text = $"Drill online · {data.DrillTrips} clears left · +{data.Drills} {_state.GetDiscovery(data.DrillSite)?.SecondaryMineral} each" });
            else if (mines.Length > 0)
            {
                var drill = new HBoxContainer();
                _rows.AddChild(drill);
                var target = new OptionButton { Name = "Seam", SizeFlagsHorizontal = SizeFlags.ExpandFill };
                foreach (var site in mines) target.AddItem($"{names[site]} · +{2+data.Sector} {site.SecondaryMineral} × 5 clears");
                target.Select(Math.Max(0,Array.FindIndex(mines,site => site.Id == _selectedSite)));
                target.ItemSelected += _ => _selectedSite = mines[target.Selected].Id;
                drill.AddChild(target);
                var deploy = new Button { Name = "Drill", Text = "Deploy drill · 4 scrap", Disabled = data.Scrap < 4,
                    TooltipText = "Automatically collects secondary minerals for your next five successful missions." };
                drill.AddChild(deploy);
                deploy.Pressed += () => Refresh(_state.DeployDrill(mines[target.Selected].Id));
            }
            else _rows.AddChild(new Label { Text = "Clear a mission to unlock a drill site." });
            _rows.AddChild(new Label { Text = data.WorkshopUnlocked ?
                "Refine raw minerals into matching plasma, one for one." :
                "After one clear, select a trick in Inventory and unlock its Workshop." });
            var table = new GridContainer { Columns = 5 };
            table.AddThemeConstantOverride("v_separation",8);
            _rows.AddChild(table);
            void Cell(string value,int width,bool header = false) => table.AddChild(new Label
            {
                Text = value, CustomMinimumSize = new(width,0),
                Modulate = header ? new Color("ffcf82") : Colors.White,
                SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill
            });
            Cell("Mineral",0,true);
            Cell("Raw",70,true);
            Cell("Plasma",70,true);
            Cell("",84);
            Cell("",84);
            foreach (var mineral in Enum.GetValues<MineralType>())
            {
                int count = data.RecoveredMinerals.GetValueOrDefault(mineral.ToString());
                int plasma = data.Plasma.GetValueOrDefault(mineral);
                Cell(mineral.ToString(),0);
                Cell(count.ToString(),70);
                Cell(plasma.ToString(),70);
                foreach (bool all in new[] { false,true })
                {
                    var refine = new Button { Name = mineral + (all ? "All" : ""), Text = all ? "Refine all" : "Refine 1",
                        Disabled = !data.WorkshopUnlocked || count == 0, CustomMinimumSize = new(108,32) };
                    table.AddChild(refine);
                    refine.Pressed += () =>
                    {
                        Refresh(_state.RefineMineral(mineral,all));
                        if (_rows.FindChild(mineral.ToString(),true,false) is Button { Disabled: false } next) next.GrabFocus();
                    };
                }
            }
        }
        _status.Text = message;
        _status.SizeFlagsVertical = SizeFlags.ExpandFill;
        _status.Modulate = new("ffcf82");
        _rows.AddChild(_status);
        Add("Return", "Return to deck [Esc]", true, Close).GrabFocus();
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
