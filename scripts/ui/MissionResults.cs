using Godot;
using System.Linq;

public partial class MissionResults : Control
{
	private GameState _gameState = null!;
	private Label _titleLabel = null!;
	private Label _summaryLabel = null!;
	private Label _detailsLabel = null!;
	private Label _totalsLabel = null!;
	private Button _back = null!;
	private Button _inventory = null!;
	private ScrollContainer _details = null!;

	public override void _Ready()
	{
		Theme = GameUi.Create();
		MenuArt.Backdrop(GetNode<ColorRect>("Backdrop"));
		GameUi.Frame(GetNode<Panel>("Panel"));
		_gameState = GetNode<GameState>("/root/GameState");
		_titleLabel = GetNode<Label>("Panel/Margin/VBox/TitleLabel");
		_summaryLabel = GetNode<Label>("Panel/Margin/VBox/SummaryLabel");
		_details = GetNode<ScrollContainer>("Panel/Margin/VBox/Details");
		GameUi.StickScroll(_details.GetVScrollBar(),_gameState.Settings);
		_detailsLabel = _details.GetNode<Label>("DetailsLabel");
		_totalsLabel = GetNode<Label>("Panel/Margin/VBox/TotalsLabel");
		GameUi.Title(_titleLabel,29);
		_back = GetNode<Button>("Panel/Margin/VBox/Actions/Return");
		_inventory = GetNode<Button>("Panel/Margin/VBox/Actions/Inventory");
		_inventory.Visible = _gameState.LastMissionResult != null && _gameState.SaveError.Length == 0;
		GameUi.Primary(_back);
		_back.Pressed += () => ReturnToTerminal(false);
		_inventory.Pressed += () => ReturnToTerminal(true);
		_back.FocusEntered += RefreshHint;
		_inventory.FocusEntered += RefreshHint;
		GameUi.FocusLine(false,true,_back,_inventory);
		_back.GrabFocus();

		UpdateView();
		GameUi.FollowInput(this,_gameState.Settings,RefreshHint);
	}

	private void RefreshHint()
	{
		var action = _gameState.SaveError.Length > 0 ? "Retry save and return" : "Return to ship";
		var settings = _gameState.Settings;
		_back.Text = $"{action}   [{(_inventory.HasFocus() ? settings.BackHint : settings.AcceptHint)}]";
		_inventory.Text = $"Inventory   [{(_inventory.HasFocus() ? settings.AcceptHint : settings.InventoryHint)}]";
	}

	private void DrawProgress()
	{
		var data = _gameState.Data;
		float x = _titleLabel.Size.X-232;
		_titleLabel.DrawString(GameUi.Italic,new(x,15),$"SECTOR {data.Sector+1:00}   /   {Campaign.Progress(data).ToUpperInvariant()}",
			HorizontalAlignment.Right,232,13,GameUi.Cyan);
		GameUi.Meter(_titleLabel,new(x,22,232,7),Campaign.AreaClears,Mathf.Min(data.Objective,Campaign.AreaClears),GameUi.Amber);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_details.GetVScrollBar().Visible && (GameSettings.MenuPress(@event,"ui_down") || GameSettings.MenuPress(@event,"ui_up")))
		{
			_details.ScrollVertical += @event.IsActionPressed("ui_down",true) ? 60 : -60;
			GetViewport().SetInputAsHandled();
			return;
		}
		// Results advance on key-down, before the focused button's release signal.
		bool accept = @event.IsActionPressed("ui_accept");
		bool inventory = _inventory.Visible && @event.IsActionPressed("inventory");
		if (inventory || accept || @event.IsActionPressed("ui_cancel"))
		{
			GetViewport().SetInputAsHandled();
			ReturnToTerminal(inventory || accept && _inventory.HasFocus());
		}
	}

	private void UpdateView()
	{
		var result = _gameState.LastMissionResult;
		if (result == null)
		{
			_titleLabel.Text = "No Mission Result";
			_summaryLabel.Text = "No mission result is available.";
			_detailsLabel.Text = "";
			_totalsLabel.Text = string.Empty;
			return;
		}

		_titleLabel.Text = result.Succeeded ? "Extraction complete" : "Extraction failed";
		_summaryLabel.AddThemeFontSizeOverride("font_size",15);
		_totalsLabel.AddThemeFontSizeOverride("font_size",14);
		_titleLabel.AddThemeColorOverride("font_color",result.Succeeded ? GameUi.Cream : GameUi.Warning);
		_summaryLabel.Text =
			$"{result.MissionTitle}   ·   " +
			$"{result.ThemeLabel} | T{result.DifficultyTier} | Hazard {GetHazardPressureText(result)}";

		GetNode<VBoxContainer>("Panel/Margin/VBox/Breakdown").AddChild(
			MaterialTable.Build(_gameState, result: result.Succeeded ? result : null));
		bool campaign = _gameState.Data.CampaignVersion > 0;
		if (campaign) _titleLabel.Draw += DrawProgress;
		if (campaign && result.Succeeded) ShowLoot(result);
		else _detailsLabel.Text = result.Succeeded ? $"Mods: {result.ModifierSummary}" : "Unbanked cargo lost.";
		if (result.Transmission.Length > 0)
		{
			_summaryLabel.Text = result.Transmission;
			if (Campaign.Finished(_gameState.Data)) _gameState.Sounds.Signal(this,true);
			else _gameState.Sounds.Transmission(this, result.Transmission, _gameState.Data.Sector, _gameState.Data.Objective);
			_summaryLabel.AddThemeColorOverride("font_color",GameUi.Cyan);
			_summaryLabel.AddThemeConstantOverride("line_spacing",0);
		}
		_totalsLabel.Text = campaign
			? $"Campaign   /   {(result.Succeeded ? result.Progress : Campaign.Title(_gameState.Data))}"
			: $"Modules kept: {_gameState.GearFound}";
		if (result.Opening && _gameState.SaveError.Length == 0)
			_totalsLabel.Text += "   ·   Equip Nose grab in Inventory, then visit Augments for a free part.";
		if (result.RideSummary.Length > 0 && _gameState.SaveError.Length == 0)
			_summaryLabel.Text = result.Transmission.Length > 0 ? result.Transmission + "\n" + result.RideSummary : result.RideSummary;
		if (_gameState.SaveError.Length > 0)
		{
			_totalsLabel.Text += "\n" + _gameState.SaveError;
			_totalsLabel.AddThemeColorOverride("font_color",GameUi.Warning);
		}
	}

	private void ShowLoot(MissionResultData result)
	{
		_detailsLabel.Hide();
		var loot = new HFlowContainer { Name = "Loot", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_details.AddChild(loot);
		var kit = _gameState.Loadout();
		int power = Campaign.Rating(_gameState.Data,kit);
		void Card(string title, string grade, ModuleRarity rarity, Color color, string tooltip, System.Action<Control> draw, int gain = 0)
		{
			var card = new Panel { CustomMinimumSize = new(258,56), TooltipText = tooltip, ClipContents = true };
			var plate = GameUi.Box("192641",color.Darkened(.28f).ToHtml(false));
			plate.BorderWidthLeft = 4;
			card.AddThemeStyleboxOverride("panel",plate);
			card.Draw += () => { draw(card); EquipmentArt.QualityBolt(card,rarity,new(58,38)); };
			var name = GameUi.Heading(title,15);
			name.AddThemeColorOverride("font_color",color);
			name.ClipText = true;
			name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			name.Position = new(50,5);
			name.Size = new(201,21);
			card.AddChild(name);
			if (gain > 0)
			{
				var bonus = GameUi.Heading($"+{gain} Power",13);
				bonus.Name = "PowerGain";
				bonus.AddThemeColorOverride("font_color",GameUi.Mint);
				bonus.MouseFilter = MouseFilterEnum.Ignore;
				card.AddChild(bonus);
				float width = bonus.GetCombinedMinimumSize().X;
				bonus.Position = new(251-width,6);
				name.Size = new(195-width,21);
				card.TooltipText = $"Best swap: +{gain} Power. Sort Inventory by Power gain to compare.\n{tooltip}";
			}
			card.AddChild(new Label { ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
				Text = grade, Position = new(72,28), Size = new(180,21), Modulate = GameUi.Muted });
			loot.AddChild(card);
			if (!_gameState.Settings.ReducedMotion)
			{
				card.Modulate = new Color(Colors.White,.4f);
				card.CreateTween().TweenProperty(card,"modulate",Colors.White,.16).SetDelay(Mathf.Min(.18f,card.GetIndex()*.06f));
			}
		}
		foreach (var gear in result.Gear)
		{
			var item = gear.Build();
			int gain = Campaign.BestSwap(_gameState.Data,kit,item).Power - power;
			string detail = gear.Gear is { } piece
				? $"Lv {piece.Level}  /  {gear.Rarity}  /  {piece.Passives.Length} passive{(piece.Passives.Length == 1 ? "" : "s")}"
				: gear.Trick is { Slots.Count: > 0 } trick
				? $"Lv {trick.Level}  /  {trick.Slots.OrderBy(s => s.Key).First().Value.Active.Name}" +
					(trick.Slots.Count > 1 ? $" +{trick.Slots.Count-1}" : "")
				: $"{gear.Rarity}   /   {gear.Type}";
			Card(EquipmentArt.Name(item),gear.Synergy == null ? detail : $"Synergy: {gear.Synergy.Name}",gear.Rarity,EquipmentArt.Accent(item),
				GearItem.Describe(item),c =>
				{
					EquipmentArt.Glyph(c,new(25,28),item,1.25f);
					if (gear.Synergy != null) EquipmentArt.SynergyMark(c,new(43,13));
				},gain);
		}
		foreach (var part in result.Parts)
			Card(part.Active.Name,$"{part.Quality}   /   {part.Mineral}",part.Quality,EquipmentArt.Mineral(part.Mineral),
				part.Describe(),c => EquipmentArt.Crystal(c,new(25,28),part.Mineral));
	}

	private void ReturnToTerminal(bool inventory)
	{
		if (_gameState.SaveError.Length > 0 && !_gameState.SaveCampaign()) return;
		var terminal = GD.Load<PackedScene>("res://scenes/game/MissionTerminal.tscn").Instantiate<MissionTerminal>();
		terminal.OpenInventoryOnArrival = inventory;
		if (GetTree().ChangeSceneToNode(terminal) != Error.Ok)
		{
			terminal.Free();
			return;
		}
		_gameState.ClearLastMissionResult();
	}

	private static string GetHazardPressureText(MissionResultData result)
	{
		return EnvironmentCatalog.GetHazardPressureText(ParseTheme(result.ThemeLabel), result.DifficultyTier);
	}

	private static EnvironmentTheme ParseTheme(string themeLabel)
	{
		return themeLabel switch
		{
			"Industrial" => EnvironmentTheme.Industrial,
			"Rocky" => EnvironmentTheme.Rocky,
			"Frozen" => EnvironmentTheme.Frozen,
			"Derelict" => EnvironmentTheme.Derelict,
			_ => EnvironmentTheme.Industrial,
		};
	}
}
