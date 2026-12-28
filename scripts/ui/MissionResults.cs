using Godot;
using System.Linq;

public partial class MissionResults : Control
{
	// Keep the packed Bridge scene alive across rapid returns and slot reloads.
	private static readonly PackedScene TerminalScene = GD.Load<PackedScene>("res://scenes/game/MissionTerminal.tscn");
	private GameState _gameState = null!;
	private Label _titleLabel = null!;
	private Label _summaryLabel = null!;
	private Label _detailsLabel = null!;
	private Label _totalsLabel = null!;
	private Button _back = null!;
	private Button _inventory = null!;
	private ScrollContainer _details = null!;
	private float _countTime;
	private RiderModel _courier;

	public override void _Process(double delta)
	{
		if (_gameState.Settings.ReducedMotion) return;
		if (_countTime<.85f)
		{
			_countTime += (float)delta;
			foreach (Control tile in GetNode("Panel/Margin/VBox/Gains").GetChildren()) tile.QueueRedraw();
		}
		_courier?.TurnPreview((float)delta,_gameState.Settings.ReducedFlash);
	}

	public override void _Ready()
	{
		Theme = GameUi.Create();
		MenuArt.Backdrop(GetNode<ColorRect>("Backdrop"));
		GameUi.Frame(GetNode<Panel>("Panel"));
		_gameState = GetNode<GameState>("/root/GameState");
		_titleLabel = GetNode<Label>("Panel/Margin/VBox/TitleLabel");
		_summaryLabel = GetNode<Label>("Panel/Margin/VBox/SummaryLabel");
		_details = GetNode<ScrollContainer>("Panel/Margin/VBox/Breakdown/Rewards/Details");
		GameUi.StickScroll(_details.GetVScrollBar(),_gameState.Settings);
		_detailsLabel = GetNode<Label>("Panel/Margin/VBox/DetailsLabel");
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
		if (_gameState.Settings.ReducedMotion) _countTime = 1;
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

		var breakdown = GetNode<HBoxContainer>("Panel/Margin/VBox/Breakdown");
		var table = MaterialTable.Build(_gameState, result: result.Succeeded ? result : null);
		table.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		breakdown.AddChild(table);
		breakdown.MoveChild(table,0);
		if (result.Succeeded) ShowGains(result);
		bool campaign = _gameState.Data.CampaignVersion > 0;
		if (campaign) _titleLabel.Draw += DrawProgress;
		if (campaign && result.Succeeded) ShowLoot(result);
		else
		{
			_detailsLabel.Text = result.Succeeded ? $"Mods: {result.ModifierSummary}" : "Unbanked cargo lost.";
			_detailsLabel.AddThemeColorOverride("font_color",result.Succeeded ? GameUi.Muted : GameUi.Warning);
		}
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
		if (result.Opening && _inventory.Visible)
			_totalsLabel.Text += _gameState.Data.TrickKeys.Values.Contains(result.Gear.First().Id)
				? "   ·   Nose grab equipped. Visit Augments for a free part."
				: "   ·   Equip Nose grab in Inventory, then visit Augments for a free part.";
		else if (campaign && result.Succeeded && _inventory.Visible)
			_totalsLabel.Text += "   ·   Scrap, minerals and tools: Inventory → Materials";
		if (result.RideSummary.Length > 0 && _gameState.SaveError.Length == 0)
		{
			var ride = result.Transmission.Length > 0 ? GetNode<Label>("Panel/Margin/VBox/Ride") : _summaryLabel;
			ride.Text = result.RideSummary;
			ride.Show();
		}
		if (_gameState.SaveError.Length > 0)
		{
			_totalsLabel.Text += "\n" + _gameState.SaveError;
			_totalsLabel.AddThemeColorOverride("font_color",GameUi.Warning);
		}
	}

	private void ShowGains(MissionResultData result)
	{
		var gains = GetNode<HBoxContainer>("Panel/Margin/VBox/Gains");
		gains.Show();
		void Total(string icon, string title, int value, Color tint)
		{
			var tile = new Control { Name = icon, SizeFlagsHorizontal = SizeFlags.ExpandFill,
				AccessibilityName = $"{title}: {(value>0 ? "+" : "")}{value}" };
			gains.AddChild(tile);
			tile.Draw += () =>
			{
				float w = tile.Size.X;
				float progress = Mathf.SmoothStep(0,.48f+.12f*tile.GetIndex(),_countTime);
				string text = value > 0 ? $"+{Mathf.RoundToInt(value*progress)}" : "0";
				var accent = value > 0 ? tint : GameUi.Muted;
				GameUi.Faceplate(tile,new(0,1,w,50),8,GameUi.Ink.Lerp(accent,value > 0 ? .19f : .07f),accent);
				EquipmentArt.Symbol(tile,icon,new(36,26),32,value > 0 ? Colors.White : GameUi.Muted);
				tile.DrawString(GameUi.Italic,new(62,32),title,fontSize:16,modulate:accent);
				tile.DrawString(GameUi.Italic,new(0,35),text,HorizontalAlignment.Right,w-21,25,
					value > 0 ? GameUi.Cream : GameUi.Muted);
			};
		}
		// Scrap and minerals already include the mission payout. Drill output is credited separately.
		Total("Scrap","SCRAP",result.Scrap,GameUi.Amber);
		Total("Minerals","MINERALS",result.TotalCollected+result.DrillYield,GameUi.Mint);
		Total("Tuner","TUNERS",result.CarriedTuners+result.RewardTuners,GameUi.Cyan);
	}

	private void ShowLoot(MissionResultData result)
	{
		_detailsLabel.Hide();
		var rewards = _details.GetParent<VBoxContainer>();
		rewards.Show();
		var heading = GameUi.Heading($"EQUIPMENT   /   {result.Gear.Count+result.Parts.Count}" +
			(_inventory.Visible ? "     ·     Mint line in Inventory" : "     ·     Save pending"),14);
		rewards.AddChild(heading);
		rewards.MoveChild(heading,0);
		var loot = new VBoxContainer { Name = "Loot", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_details.AddChild(loot);
		var kit = _gameState.Loadout();
		var equipped = kit.GetAllModules().Select(m => m.InstanceId).ToHashSet();
		var podium = new Control { Name = "Podium", CustomMinimumSize = new(0,91), ClipContents = true };
		rewards.AddChild(podium);
		rewards.MoveChild(podium,0);
		var style = result.Style;
		var picture = new TextureRect { Position = new(7,0), Size = new(61,90),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
		podium.AddChild(picture);
		picture.Texture = RiderModel.Portrait(picture,out _courier);
		_courier.ApplyGear(kit);
		_courier.ColorsFor(_gameState.Data.Style);
		_courier.PhotoPose()(style.Score>=350 ? 2 : 1);
		podium.AccessibilityName = style.Summary+"   "+style.Record;
		podium.TooltipText = podium.AccessibilityName;
		podium.Draw += () =>
		{
			var rank = style.Score>=700 ? GameUi.Amber : GameUi.Cyan;
			GameUi.Faceplate(podium,new(0,0,podium.Size.X,90),9,new("11223d"),rank);
			podium.DrawString(GameUi.Italic,new(72,24),$"STYLE  {style.Grade}   /   {style.Score:N0} pts",fontSize:17,modulate:rank);
			podium.DrawString(GameUi.Body,new(72,44),style.Distances,fontSize:14,modulate:GameUi.Cream);
			string record = style.Record.Length > 0 ? style.Record.Split("   /   ")[0] :
				_inventory.Visible ? "Records   /   Inventory → Arcade" : "";
			podium.DrawString(GameUi.Body,new(72,68),record,HorizontalAlignment.Left,203,13,GameUi.Mint);
		};
		if (!_gameState.Settings.ReducedMotion)
		{
			picture.Modulate = new Color(Colors.White,0);
			picture.CreateTween().TweenProperty(picture,"modulate",Colors.White,.38);
		}
		var rarest = ModuleRarity.Common;
		int power = Campaign.Rating(_gameState.Data,kit);
		void Card(string title, string detail, EquipmentArt.LevelBadge badge, Color color, string tooltip, System.Action<Control> draw, int gain = 0)
		{
			var rarity = badge.Quality;
			var card = new Panel { CustomMinimumSize = new(0,60), TooltipText = tooltip, ClipContents = true,
				AccessibilityName = title, AccessibilityDescription = tooltip };
			var plate = GameUi.Box("182842",color.Darkened(.39f).ToHtml(false));
			plate.BorderWidthLeft = 4;
			card.AddThemeStyleboxOverride("panel",plate);
			card.Draw += () =>
			{
				GameUi.Slab(card,new(-6,1,61,58),new Color(color,.12f),10);
				if (rarity>=ModuleRarity.Legendary)
				{
					var rare = EquipmentArt.QualityColor(rarity);
					float x = card.Size.X*Mathf.SmoothStep(0,.69f,_countTime);
					card.DrawLine(new(0,57),new(x,57),rare,3);
					if (!_gameState.Settings.ReducedFlash && x<card.Size.X)
						GameUi.Slab(card,new(x-18,0,28,60),new Color(rare,.21f),14);
				}
				draw(card);
				badge.Draw(card,new(70,42));
			};
			var name = GameUi.Heading(title,16);
			name.AddThemeColorOverride("font_color",color);
			name.ClipText = true;
			name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			name.AnchorRight = 1;
			name.OffsetLeft = 58;
			name.OffsetRight = -8;
			name.OffsetTop = 6;
			name.OffsetBottom = 28;
			card.AddChild(name);
			if (gain > 0)
			{
				var bonus = GameUi.Heading($"+{gain} Power",13);
				bonus.Name = "PowerGain";
				bonus.AddThemeColorOverride("font_color",GameUi.Mint);
				var box = GameUi.Box("133c43","316161",2);
				box.ContentMarginLeft = box.ContentMarginRight = 6;
				bonus.AddThemeStyleboxOverride("normal",box);
				bonus.MouseFilter = MouseFilterEnum.Ignore;
				card.AddChild(bonus);
				float width = bonus.GetCombinedMinimumSize().X;
				bonus.AnchorLeft = bonus.AnchorRight = 1;
				bonus.OffsetLeft = -8-width;
				bonus.OffsetRight = -8;
				bonus.OffsetTop = 6;
				name.OffsetRight -= width+6;
				card.TooltipText = $"Best swap: +{gain} Power.\n{tooltip}";
			}
			card.AddChild(new Label { ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
				Text = detail, AnchorRight = 1, OffsetLeft = 87, OffsetRight = -6, OffsetTop = 31, OffsetBottom = 53, Modulate = GameUi.Muted });
			loot.AddChild(card);
			if (rarity>=ModuleRarity.Legendary)
			{
				if (rarity>rarest) rarest = rarity;
				if (!_gameState.Settings.ReducedMotion)
					card.CreateTween().TweenMethod(Callable.From<float>(_ => card.QueueRedraw()),0f,1f,.76);
			}
			if (!_gameState.Settings.ReducedMotion)
			{
				card.Modulate = new Color(Colors.White,.4f);
				card.CreateTween().TweenProperty(card,"modulate",Colors.White,.16).SetDelay(Mathf.Min(.18f,card.GetIndex()*.06f));
			}
		}
		foreach (var gear in result.Gear)
		{
			var item = gear.Build();
			bool worn = equipped.Contains(gear.Id);
			int gain = worn ? 0 : Campaign.BestSwap(_gameState.Data,kit,item).Power - power;
			string detail = gear.Gear is { } piece
				? $"{piece.Passives.Length} passive{(piece.Passives.Length == 1 ? "" : "s")}"
				: gear.Trick is { Slots.Count: > 0 } trick
				? trick.Slots.OrderBy(s => s.Key).First().Value.Active.Name +
					(trick.Slots.Count > 1 ? $" +{trick.Slots.Count-1}" : "")
				: $"{gear.Rarity}   /   {gear.Type}";
			string where = worn ? "Equipped" : "Bag";
			Card(EquipmentArt.Name(item),$"{where}  ·  " + (gear.Synergy == null ? detail : $"Synergy: {gear.Synergy.Name}"),new(item),EquipmentArt.Accent(item),
				GearItem.Describe(item),c =>
				{
					EquipmentArt.Glyph(c,new(27,30),item,40);
					if (gear.Synergy != null) EquipmentArt.SynergyMark(c,new(43,13));
				},gain);
		}
		foreach (var part in result.Parts)
			Card(part.Active.Name,$"Loose part in bag  ·  {part.Mineral}",new(part),EquipmentArt.Mineral(part.Mineral),
				part.Describe(),c => EquipmentArt.DrawPart(c,new(27,30),part.Active,38));
		if (rarest>=ModuleRarity.Legendary)
			_gameState.Sounds.Play(GameAudio.Cue.Quartz,pitch:rarest==ModuleRarity.Unique ? 1.36f : 1.13f);
	}

	private void ReturnToTerminal(bool inventory)
	{
		if (_gameState.SaveError.Length > 0 && !_gameState.SaveCampaign()) return;
		var terminal = TerminalScene.Instantiate<MissionTerminal>();
		terminal.OpenInventoryOnArrival = inventory;
		terminal.UnloadCargo = _gameState.LastMissionResult?.Succeeded==true;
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
