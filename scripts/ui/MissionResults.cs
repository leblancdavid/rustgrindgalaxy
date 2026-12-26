using Godot;

public partial class MissionResults : Control
{
	private GameState _gameState = null!;
	private Label _titleLabel = null!;
	private Label _summaryLabel = null!;
	private Label _detailsLabel = null!;
	private Label _totalsLabel = null!;

	public override void _Ready()
	{
		Theme = GameUi.Create();
		MenuArt.Backdrop(GetNode<ColorRect>("Backdrop"));
		GameUi.Frame(GetNode<Panel>("Panel"));
		_gameState = GetNode<GameState>("/root/GameState");
		_titleLabel = GetNode<Label>("Panel/Margin/VBox/TitleLabel");
		_summaryLabel = GetNode<Label>("Panel/Margin/VBox/SummaryLabel");
		_detailsLabel = GetNode<Label>("Panel/Margin/VBox/Details/DetailsLabel");
		_totalsLabel = GetNode<Label>("Panel/Margin/VBox/TotalsLabel");
		var back = GetNode<Button>("Panel/Margin/VBox/Return");
		MenuArt.Action(back);
		GameUi.Primary(back);
		back.Pressed += ReturnToTerminal;
		back.GrabFocus();

		UpdateView();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("ui_accept"))
		{
			GetViewport()?.SetInputAsHandled();
			ReturnToTerminal();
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
		_titleLabel.AddThemeFontOverride("font",MenuArt.Heading);
		_titleLabel.AddThemeFontSizeOverride("font_size",22);
		_summaryLabel.AddThemeFontSizeOverride("font_size",15);
		_totalsLabel.AddThemeFontSizeOverride("font_size",14);
		_titleLabel.Modulate = new Color(result.Succeeded ? "80e6bc" : "ffab93");
		_titleLabel.Draw += () =>
		{
			for (int i=0;i<3;i++)
			{
				float x = _titleLabel.Size.X-8-i*12;
				_titleLabel.DrawLine(new(x,23),new(x+6,7),new Color(1,1,1,1-.28f*i),6,true);
			}
		};
		_summaryLabel.Text =
			$"{result.MissionTitle}   ·   " +
			$"{result.ThemeLabel} | T{result.DifficultyTier} | Hazard {GetHazardPressureText(result)}";

		GetNode<VBoxContainer>("Panel/Margin/VBox/Breakdown").AddChild(
			MaterialTable.Build(_gameState, result: result.Succeeded ? result : null));
		bool campaign = _gameState.Data.CampaignVersion > 0;
		if (campaign && result.Succeeded) ShowLoot(result);
		else _detailsLabel.Text = result.Succeeded ? $"Mods: {result.ModifierSummary}" : "Unbanked cargo lost.";
		if (result.Transmission.Length > 0)
		{
			_summaryLabel.Text = result.Transmission;
			if (Campaign.Finished(_gameState.Data)) _gameState.Sounds.Signal(this,true);
			_summaryLabel.Modulate = new Color("92e5ff");
			_summaryLabel.AddThemeFontSizeOverride("font_size",16);
		}
		_totalsLabel.Text = campaign
			? $"Campaign   /   {(result.Succeeded ? result.Progress : Campaign.Title(_gameState.Data))}"
			: $"Modules kept: {_gameState.GearFound}";
		if (_gameState.SaveError.Length > 0)
		{
			_totalsLabel.Text += "\n" + _gameState.SaveError;
			GetNode<Button>("Panel/Margin/VBox/Return").Text = "Retry save and return";
		}
	}

	private void ShowLoot(MissionResultData result)
	{
		_detailsLabel.Hide();
		var loot = new HFlowContainer { Name = "Loot", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_detailsLabel.GetParent().AddChild(loot);
		void Card(string title, string grade, ModuleRarity rarity, Color color, string tooltip, System.Action<Control> draw)
		{
			var card = new Panel { CustomMinimumSize = new(222,56), TooltipText = tooltip };
			card.AddThemeStyleboxOverride("panel",GameUi.Box("152831",color.Darkened(.5f).ToHtml(false)));
			card.Draw += () => { draw(card); EquipmentArt.QualityBolt(card,rarity,new(58,38)); };
			card.AddChild(new Label { Text = title, Modulate = color, Position = new(50,6), Size = new(168,21), ClipText = true });
			card.AddChild(new Label { Text = grade, Position = new(72,28), Modulate = GameUi.Muted });
			loot.AddChild(card);
		}
		foreach (var gear in result.Gear)
		{
			var item = gear.Build();
			Card(EquipmentArt.Name(item),gear.Synergy == null ? $"{gear.Rarity}   /   {gear.Type}" : $"Synergy: {gear.Synergy.Name}",gear.Rarity,EquipmentArt.Accent(item),
				GearItem.Describe(item),c =>
				{
					EquipmentArt.Glyph(c,new(24,28),item,1);
					EquipmentArt.Sockets(c,item.Trick,new(24,47));
					if (gear.Synergy != null) EquipmentArt.SynergyMark(c,new(43,13));
				});
		}
		foreach (var part in result.Parts)
			Card(part.Active.Name,$"{part.Quality}   /   {part.Mineral}",part.Quality,EquipmentArt.Mineral(part.Mineral),
				part.Describe(),c => EquipmentArt.Crystal(c,new(24,32),part.Mineral));
	}

	private void ReturnToTerminal()
	{
		if (_gameState.SaveError.Length > 0 && !_gameState.SaveCampaign()) return;
		_gameState.ClearLastMissionResult();
		var terminalScene = GD.Load<PackedScene>("res://scenes/game/MissionTerminal.tscn");
		GetTree().ChangeSceneToPacked(terminalScene);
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
