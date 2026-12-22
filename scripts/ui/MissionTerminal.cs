using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class MissionTerminal : Control
{
    private const string ContentRoot = "Panel/Margin/Scroll/VBox";

    private GameState _gameState = null!;
    private ItemList _catalogList = null!;
    private Label _summaryLabel = null!;
    private Label _detailLabel = null!;
    private Label _statusLabel = null!;
    private Button _launchButton = null!;
    private OptionButton _goal = null!;
    private Button _hull = null!;
    private Button _ollie = null!;
    private readonly List<string> _discoveryIds = new();

    public override void _Ready()
    {
        _gameState = GetNode<GameState>("/root/GameState");
        _catalogList = GetNode<ItemList>($"{ContentRoot}/CatalogList");
        _summaryLabel = GetNode<Label>($"{ContentRoot}/SummaryLabel");
        _detailLabel = GetNode<Label>($"{ContentRoot}/DetailLabel");
        _statusLabel = GetNode<Label>($"{ContentRoot}/StatusLabel");
        _launchButton = GetNode<Button>($"{ContentRoot}/Actions/LaunchButton");
        _goal = GetNode<OptionButton>($"{ContentRoot}/Actions/Goal");
        foreach (string goal in MissionRoute.Goals) _goal.AddItem(goal);
        _goal.ItemSelected += _ =>
        {
            var selected = _catalogList.GetSelectedItems();
            if (selected.Length > 0) ShowDiscoveryDetails(selected[0]);
        };

        GetNode<Button>($"{ContentRoot}/ProbeButtons/BasicButton").Pressed += () => LaunchProbe(ProbeTier.Basic);
        GetNode<Button>($"{ContentRoot}/ProbeButtons/SurveyButton").Pressed += () => LaunchProbe(ProbeTier.Survey);
        GetNode<Button>($"{ContentRoot}/ProbeButtons/DeepScanButton").Pressed += () => LaunchProbe(ProbeTier.DeepScan);
        _catalogList.ItemSelected += OnCatalogItemSelected;
        _launchButton.Pressed += OnLaunchPressed;
        _hull = GetNode<Button>($"{ContentRoot}/Actions/Upgrade");
        _ollie = GetNode<Button>($"{ContentRoot}/Actions/Ollie");
        _hull.Pressed += () => Purchase(GameState.Upgrade.Hull);
        _ollie.Pressed += () => Purchase(GameState.Upgrade.Ollie);

        RefreshCatalog();
        GetNode<Button>($"{ContentRoot}/ProbeButtons/Gear").Pressed += () => OpenGear(false);
        if (_gameState.SaveError.Length > 0) _statusLabel.Text = _gameState.SaveError;
        GetNode<Button>($"{ContentRoot}/ProbeButtons/BasicButton").GrabFocus();
    }

    public override void _Input(InputEvent e)
    {
        if (GetNode<Control>("Panel").Visible && e is InputEventKey { Keycode: Key.I or Key.C, Pressed: true, Echo: false } key)
        {
            GetViewport().SetInputAsHandled();
            OpenGear(key.Keycode == Key.C);
        }
    }

    private void OpenGear(bool stats)
    {
        var menu = GetNode<Control>("Panel");
        menu.Hide();
        var screen = new InventoryScreen { Name = "Loadout" };
        AddChild(screen);
        screen.Open(_gameState, null, () =>
        {
            RefreshStorage();
            menu.Show();
            GetNode<Button>($"{ContentRoot}/ProbeButtons/Gear").GrabFocus();
        }, stats);
    }

    private void LaunchProbe(ProbeTier probeTier)
    {
        var discovery = _gameState.GenerateDiscovery(probeTier);
        _statusLabel.Text = "Choose a mission type. Extract to bank cargo and earn the scrap reward.";
        RefreshCatalog(discovery.Id);
    }

    private void RefreshCatalog(string? selectedDiscoveryId = null)
    {
        _catalogList.Clear();
        _discoveryIds.Clear();

        foreach (var discovery in _gameState.GetDiscoveries())
        {
            var label = $"{discovery.DisplayName}  T{discovery.DifficultyTier}";
            _catalogList.AddItem(label);
            _discoveryIds.Add(discovery.Id);
        }

        RefreshStorage();

        if (_discoveryIds.Count == 0)
        {
            _detailLabel.Text = "Launch a probe to discover a new destination.";
            _launchButton.Disabled = true;
            return;
        }

        var selectedIndex = 0;
        if (string.IsNullOrEmpty(selectedDiscoveryId) == false)
        {
            var foundIndex = _discoveryIds.IndexOf(selectedDiscoveryId);
            if (foundIndex >= 0)
            {
                selectedIndex = foundIndex;
            }
        }

        _catalogList.Select(selectedIndex);
        _catalogList.EnsureCurrentIsVisible();
        ShowDiscoveryDetails(selectedIndex);
    }

    private void Purchase(GameState.Upgrade upgrade)
    {
        _gameState.Purchase(upgrade);
        RefreshStorage();
        _statusLabel.Text = $"{upgrade} upgraded to level {_gameState.Level(upgrade)}.";
    }

    private void RefreshStorage()
    {
        var data = _gameState.Data;
        _summaryLabel.Text = $"{_gameState.GetTotalRecoveredMinerals()} minerals  /  {data.Scrap} scrap  /  Hull {data.HullLevel}  /  Ollie {data.OllieLevel}  /  {data.CompletedMissionCount} clear  /  {data.FailedMissionCount} lost";
        SetUpgrade(_hull, GameState.Upgrade.Hull, "+1 HP");
        SetUpgrade(_ollie, GameState.Upgrade.Ollie, "Higher ollie");
    }

    private void SetUpgrade(Button button, GameState.Upgrade upgrade, string label)
    {
        button.Disabled = !_gameState.CanUpgrade(upgrade);
        button.Text = _gameState.Level(upgrade) >= GameState.MaxLevel ? $"{upgrade} maxed" : $"{label}  /  {_gameState.Cost(upgrade)} salvage";
    }

    private void OnCatalogItemSelected(long index)
    {
        ShowDiscoveryDetails((int)index);
    }

    private void ShowDiscoveryDetails(int index)
    {
        if (index < 0 || index >= _discoveryIds.Count)
        {
            _detailLabel.Text = "No destination selected.";
            _launchButton.Disabled = true;
            return;
        }

        var discovery = _gameState.GetDiscovery(_discoveryIds[index]);
        if (discovery == null)
        {
            _detailLabel.Text = "Selected destination could not be loaded.";
            _launchButton.Disabled = true;
            return;
        }

        var goal = (MissionGoal)_goal.Selected;
        int tier = discovery.DifficultyTier;
        _detailLabel.Text = $"{MissionRoute.Preview(discovery)}   •   5–10 min\n" +
            $"{MissionRoute.Brief(goal,tier)}   •   +{MissionRoute.Reward(goal,tier)} scrap\n" +
            $"{discovery.PrimaryMineral}/{discovery.SecondaryMineral}   •   Hazard: {EnvironmentCatalog.GetHazardPressureText(discovery.EnvironmentTheme,tier)}   •   Visits: {discovery.TimesVisited}";

        _launchButton.Disabled = false;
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
        if (_gameState.PrepareMission(discoveryId, (MissionGoal)_goal.Selected) == false)
        {
            _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError : "Failed to prepare mission.";
            return;
        }

        var worldScene = GD.Load<PackedScene>("res://scenes/world/World.tscn");
        GetTree().ChangeSceneToPacked(worldScene);
    }
}
