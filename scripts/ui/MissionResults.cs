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
	private Button _launch;
	private ScrollContainer _details = null!;
	private float _countTime;
	private RiderModel _courier;
	private bool _showingStory;

	public override void _Process(double delta)
	{
		if (_showingStory || _gameState.Settings.ReducedMotion) return;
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
		_back.Pressed += () => ReturnToTerminal(false);
		_inventory.Pressed += () => ReturnToTerminal(true);
		_back.FocusEntered += RefreshHint;
		_inventory.FocusEntered += RefreshHint;
		bool next = _gameState.LastMissionResult is { NextStage.Length:>0 };
		if (_inventory.Visible && _gameState.LastMissionResult is { AreaIndex:>=0 } result && (!result.Succeeded || next))
		{
			_launch = new Button { Name = next ? "ContinueStage" : "Retry", CustomMinimumSize = new(184,40) };
			_back.GetParent().AddChild(_launch);
			_launch.FocusEntered += RefreshHint;
			_launch.Pressed += Relaunch;
		}
		GameUi.FocusLine(false,true,_back,_inventory,_launch);
		var primary = next && _launch!=null ? _launch : _back;
		GameUi.Primary(primary);
		primary.GrabFocus();

		UpdateView();
		if (_gameState.Settings.ReducedMotion) _countTime = 1;
		GameUi.FollowInput(this,_gameState.Settings,RefreshHint);
		// Only a first guardian clear unlocks a transmission at the end of
		// the sector. Leave retries, Prestige, and save errors on the receipt.
		if (_gameState.LastMissionResult is { Succeeded:true, Transmission.Length:>0 } &&
			_gameState.Data.Objective==Campaign.Objectives && _gameState.SaveError.Length==0)
		{
			var panel = GetNode<Panel>("Panel");
			panel.Hide();
			panel.ProcessMode = ProcessModeEnum.Disabled;
			_showingStory = true;
			var scene = new GuardianSequence { Name = "GuardianStory" };
			scene.Finished += () =>
			{
				_showingStory = false;
				panel.ProcessMode = ProcessModeEnum.Inherit;
				panel.Show();
				primary.GrabFocus();
			};
			AddChild(scene);
		}
	}

	private void RefreshHint()
	{
		var action = _gameState.SaveError.Length > 0 ? "Retry save and return" : "Return to ship";
		var settings = _gameState.Settings;
		_back.Text = $"{action}   [{(_back.HasFocus() ? settings.AcceptHint : settings.BackHint)}]";
		_inventory.Text = $"Inventory   [{(_inventory.HasFocus() ? settings.AcceptHint : settings.InventoryHint)}]";
		if (_launch!=null)
		{
			var result = _gameState.LastMissionResult;
			string label = result.Succeeded ? "Next stage" : result.StageLabel.Length>0 ? "Retry stage" :
				$"Retry area {result.AreaIndex+1:00}";
			_launch.Text = label + (_launch.HasFocus() ? $"   [{settings.AcceptHint}]" : "");
		}
	}

	private void Relaunch()
	{
		if (_gameState.LastMissionResult is not { } result || result.Succeeded && result.NextStage.Length==0 ||
			_gameState.SaveError.Length>0 || !_gameState.PrepareMission(result.DiscoveryId,result.AreaIndex)) return;
		if (GetTree().ChangeSceneToFile("res://scenes/world/World.tscn")!=Error.Ok)
		{
			_gameState.CancelLaunch();
			_detailsLabel.Text = "Unable to land. Your chart is unchanged.";
			return;
		}
		_gameState.ClearLastMissionResult();
		_gameState.Sounds.Play(GameAudio.Cue.Launch);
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
		if (_showingStory && !@event.IsActionPressed("inventory")) return;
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
			if (accept && _launch?.HasFocus()==true) Relaunch();
			else ReturnToTerminal(inventory || accept && _inventory.HasFocus());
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

		_titleLabel.Text = result.NextStage.Length>0 ? "Stage complete" : result.Succeeded ? "Extraction complete" : "Extraction failed";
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
			_detailsLabel.Text = result.Succeeded ? $"Mods: {result.ModifierSummary}" :
				result.Failure.Length>0 ? result.Failure : "Unbanked cargo lost.";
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
				: "   ·   Learn Chain Lightning with Nose grab. Compare finds in Inventory. Free part at Augments.";
		else if (result.ExplorationReward)
			_totalsLabel.Text += $"   ·   Exploration: +{Campaign.ExplorationMinerals} {result.PrimaryMineral}, extractor & installer";
		else if (result.NextStage.Length>0 && _inventory.Visible)
			_totalsLabel.Text += "   ·   Cargo saved. Resume here or at the Bridge.";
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
				GameUi.Wash(tile,new(0,1,w,49),new Color(accent,0),new Color(accent,value>0 ? .12f : .035f),true);
				tile.DrawLine(new(0,50),new(w,50),new Color(accent,.23f));
				if (value>0)
				{
					float end = w*progress;
					tile.DrawLine(new(0,50),new(end,50),accent,2);
					if (progress<1 && !_gameState.Settings.ReducedFlash)
						tile.DrawCircle(new(end,50),3,new Color(GameUi.Cream,1-progress),true,-1,true);
				}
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
		var kit = _gameState.Loadout();
		var equipped = kit.GetAllModules().Select(m => m.InstanceId).ToHashSet();
		bool compare = result.Gear.Any(gear => !equipped.Contains(gear.Id));
		var heading = GameUi.Heading($"EQUIPMENT   /   {result.Gear.Count+result.Parts.Count}" +
			(!_inventory.Visible ? "     ·     Save pending" : compare ? "     ·     ↑ Compare gear" : "     ·     Mint line in Inventory"),14);
		heading.Name = "EquipmentHeading";
		rewards.AddChild(heading);
		rewards.MoveChild(heading,0);
		var loot = new VBoxContainer { Name = "Loot", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_details.AddChild(loot);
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
		if (style.BestPoints>0) podium.AccessibilityName += $"\nBest combo   /   {style.BestLine}   +{style.BestPoints}";
		string medals = string.Join("  ·  ",result.NewMedals);
		if (medals.Length>0) podium.AccessibilityName += $"\nMedals   /   {medals}";
		podium.TooltipText = podium.AccessibilityName;
		podium.Draw += () =>
		{
			var rank = style.Score>=700 ? GameUi.Amber : GameUi.Cyan;
			GameUi.Wash(podium,new(0,0,podium.Size.X,90),new Color(rank,.1f),new Color(rank,0));
			podium.DrawString(GameUi.Italic,new(72,24),$"STYLE  {style.Grade}   /   {style.Score:N0} pts",fontSize:17,modulate:rank);
			podium.DrawString(GameUi.Body,new(72,42),style.Distances,fontSize:13,modulate:GameUi.Cream);
			if (style.BestPoints>0)
				podium.DrawString(GameUi.Body,new(72,61),$"Best +{style.BestPoints}  /  {style.BestLine}",HorizontalAlignment.Left,203,13,GameUi.Amber);
			if (medals.Length>0)
			{
				var p = new Vector2(podium.Size.X-26,19);
				for (int s=-1;s<=1;s+=2) podium.DrawLine(p,p+new Vector2(5*s,14),GameUi.Rust,6,true);
				podium.DrawCircle(p,10,GameUi.Amber,true,-1,true);
				podium.DrawCircle(p,7,GameUi.Ink,true,-1,true);
				podium.DrawColoredPolygon([p+Vector2.Up*5,p+Vector2.Right*4,p+Vector2.Down*5,p+Vector2.Left*4],GameUi.Amber);
			}
			string record = medals.Length>0 ? "Medal   /   "+result.NewMedals[0]+(result.NewMedals.Count>1 ? $"  +{result.NewMedals.Count-1}" : "") :
				style.Record.Length > 0 ? style.Record.Split("   /   ")[0] :
				_inventory.Visible ? "Records   /   Bridge → Arcade" : "";
			podium.DrawString(GameUi.Body,new(72,79),record,HorizontalAlignment.Left,203,13,GameUi.Mint);
		};
		if (!_gameState.Settings.ReducedMotion)
		{
			picture.Modulate = new Color(Colors.White,0);
			picture.CreateTween().TweenProperty(picture,"modulate",Colors.White,.38);
		}
		(ModuleRarity Quality,int Gain,string Title,GearItem Gear,SubmoduleItem Part)? best = null;
		int power = Campaign.Rating(_gameState.Data,kit);
		Panel Card(string title, string detail, EquipmentArt.LevelBadge badge, Color color, string tooltip, System.Action<Control> draw, int gain = 0)
		{
			var rarity = badge.Quality;
			var card = new Panel { CustomMinimumSize = new(0,60), TooltipText = tooltip, ClipContents = true,
				AccessibilityName = title, AccessibilityDescription = tooltip };
			card.AddThemeStyleboxOverride("panel",new StyleBoxEmpty());
			card.Draw += () =>
			{
				GameUi.Wash(card,new(0,1,card.Size.X,58),new Color(color,.14f),new Color(color,0));
				card.DrawLine(new(0,59),new(card.Size.X,59),new Color(color,.25f));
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
			card.AddChild(new Label { Name = "Detail", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
				Text = detail, AnchorRight = 1, OffsetLeft = 87, OffsetRight = -6, OffsetTop = 31, OffsetBottom = 53, Modulate = GameUi.Muted });
			loot.AddChild(card);
			if (!_gameState.Settings.ReducedMotion)
			{
				if (rarity>=ModuleRarity.Legendary)
					card.CreateTween().TweenMethod(Callable.From<float>(_ => card.QueueRedraw()),0f,1f,.76);
				card.Modulate = new Color(Colors.White,.4f);
				card.CreateTween().TweenProperty(card,"modulate",Colors.White,.16).SetDelay(Mathf.Min(.18f,card.GetIndex()*.06f));
			}
			return card;
		}
		var finds = result.Gear.Select(gear =>
		{
			var item = gear.Build();
			bool worn = equipped.Contains(gear.Id);
			var (key,rating) = worn ? (0,power) : Campaign.BestSwap(_gameState.Data,kit,item);
			return (gear,item,worn,slot:EquipmentArt.ModuleSlot(item,key+1),gain:rating-power);
		}).ToArray();
		int highest = finds.Select(f => f.gain).DefaultIfEmpty().Max();
		Panel first = null, previous = null;
		foreach (var (gear,item,worn,slot,gain) in finds)
		{
			if (best is not { } current || gear.Rarity>current.Quality || gear.Rarity==current.Quality && gain>current.Gain)
				best = (gear.Rarity,gain,EquipmentArt.Name(item),gear,null);
			string detail = gear.Gear is { } piece
				? $"{piece.Passives.Length} passive{(piece.Passives.Length == 1 ? "" : "s")}"
				: gear.Trick is { Slots.Count: > 0 } trick
				? trick.Slots.OrderBy(s => s.Key).First().Value.Active.Name +
					(trick.Slots.Count > 1 ? $" +{trick.Slots.Count-1}" : "")
				: $"{gear.Rarity}   /   {gear.Type}";
			string where = worn ? "Equipped" : "Bag";
			var card = Card(EquipmentArt.Name(item),$"{where}  ·  " + (gear.Synergy == null ? detail : $"Synergy: {gear.Synergy.Name}"),new(item),EquipmentArt.Accent(item),
				GearItem.Describe(item),c =>
				{
					EquipmentArt.Glyph(c,new(27,30),item,40);
					if (gear.Synergy != null) EquipmentArt.SynergyMark(c,new(43,13));
				},gain);
			if (worn || !_inventory.Visible) continue;
			card.MouseDefaultCursorShape = CursorShape.PointingHand;
			card.TooltipText += "\nSelect to compare in Inventory.";
			card.AccessibilityDescription = card.TooltipText;
			card.FocusMode = FocusModeEnum.All;
			card.FocusEntered += () => { _details.EnsureControlVisible(card); card.QueueRedraw(); RefreshHint(); };
			card.FocusExited += card.QueueRedraw;
			card.Draw += () =>
			{
				if (card.HasFocus()) card.DrawRect(new(Vector2.One,card.Size-Vector2.One*2),GameUi.Amber,false,2);
			};
			if (previous != null) previous.FocusNeighborBottom = previous.GetPathTo(card);
			first ??= card;
			card.FocusNeighborTop = card.GetPathTo(previous ?? card);
			card.FocusNeighborBottom = card.GetPathTo(_inventory);
			previous = card;
			card.GuiInput += e =>
			{
				if (!e.IsActionPressed("ui_accept") && e is not InputEventMouseButton { ButtonIndex:MouseButton.Left,Pressed:true }) return;
				card.AcceptEvent();
				ReturnToTerminal(true,gear.Id);
			};
			if (!result.Opening) continue;
			string reason = gear == result.Gear[0] ? "Learn Chain Lightning" :
				gain>0 && gain==highest ? "Best Power gain" : detail;
			var line = card.GetNode<Label>("Detail");
			line.AddThemeFontSizeOverride("font_size",14);
			GameUi.FollowInput(card,_gameState.Settings,() =>
			{
				line.Text = $"[{EquipmentArt.SlotLabel(slot)}]   {reason}";
				card.AccessibilityDescription = $"{line.Text}. {card.TooltipText}";
			});
		}
		if (previous != null)
		{
			// Keep Return as the fast exit. Entering the first haul from
			// there starts on the guaranteed lesson, even with extra drops.
			foreach (var action in new[] { _back,_inventory,_launch })
				if (action!=null) action.FocusNeighborTop = action.GetPathTo(result.Opening && action == _back ? first : previous);
		}
		foreach (var part in result.Parts)
		{
			if (best==null || part.Quality>best.Value.Quality)
				best = (part.Quality,0,part.Active.Name,null,part);
			Card(part.Active.Name,$"Loose part in bag  ·  {part.Mineral}",new(part),EquipmentArt.Mineral(part.Mineral),
				part.Describe(),c => EquipmentArt.DrawPart(c,new(27,30),part.Active,38));
		}
		if (best is { } find)
		{
			ShowFind(find.Gear,find.Part,find.Title,find.Quality,find.Gain);
			if (find.Quality>=ModuleRarity.Legendary)
				_gameState.Sounds.Play(GameAudio.Cue.Quartz,pitch:find.Quality==ModuleRarity.Unique ? 1.36f : 1.13f);
		}
	}

	// Show one real pickup from the haul without reordering the bag or the
	// scrolling list. Power only breaks ties within a quality tier.
	private void ShowFind(GearItem gear,SubmoduleItem part,string title,ModuleRarity quality,int gain)
	{
		var models = new PlaceholderModels();
		var piece = gear?.Gear!=null ? models.GearDrop(gear) : models.ModuleCase(gear?.Build(),part);
		piece.Glow.Hide();
		piece.Rotation = new(.16f,-.32f,.14f);
		var tint = EquipmentArt.QualityColor(quality);
		string detail = quality.ToString().ToUpperInvariant()+(gain>0 ? $"   /   +{gain} POWER" : "");
		var find = new Control { Name = "FeaturedFind", Position = new(382,0), Size = new(196,38),
			AccessibilityName = $"{title}   /   {detail}", TooltipText = title };
		_titleLabel.AddChild(find);
		var art = GameUi.Craft(find,piece,40,256);
		find.Draw += () =>
		{
			find.DrawTextureRect(art,new(-9,-3,86,43),false);
			find.DrawString(GameUi.Italic,new(59,14),detail,fontSize:12,modulate:tint);
		};
		var name = new Label { Text = title, Position = new(59,15), Size = new(137,22), ClipText = true,
			TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Ignore };
		find.AddChild(name);
		if (_gameState.Settings.ReducedMotion) return;
		find.PivotOffset = new(30,18);
		find.Scale = Vector2.One*.74f;
		find.CreateTween().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out)
			.TweenProperty(find,"scale",Vector2.One,.41);
	}

	private void ReturnToTerminal(bool inventory,string compare = null)
	{
		if (_gameState.SaveError.Length > 0 && !_gameState.SaveCampaign()) return;
		var terminal = TerminalScene.Instantiate<MissionTerminal>();
		terminal.OpenInventoryOnArrival = inventory;
		terminal.CompareOnArrival = compare;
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
