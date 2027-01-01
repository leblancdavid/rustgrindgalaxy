using Godot;
using System;
using System.Linq;

public partial class MissionTerminal
{
    private readonly Button[] _areas = new Button[Campaign.AreasPerSite+1];
    private int _areaIndex;
    private Faction? _patrolOwner;
    private (DiscoveryRecord Site, int Index)? _fundingLanding;
    private bool HasLocalSite => _gameState.Data.Discoveries.Any(s => s.Sector == _gameState.Data.Sector);
    private int ProbeShortfall => Campaign.ProbeCost(_gameState.Data,ProbeTier.Basic) - _gameState.Data.Scrap;

    private static bool Supplies(DiscoveryRecord site, MineralType mineral, int area) =>
        mineral==site.PrimaryMineral || mineral==site.SecondaryMineral ||
        (area>=2 || site.Areas?[area].OnApproach==true) && mineral==site.ThirdMineral || mineral==Faction.Owner(site,area)?.Mineral;

    private void RefreshRecipeMarkers()
    {
        var needs = _gameState.RecipeProgress().Shortages;
        for (int row=0;row<_discoveryIds.Count;row++)
        {
            var site = _gameState.GetDiscovery(_discoveryIds[row])!;
            // Area 03 includes the far-side deposit and the main patrol.
            bool match = needs.Any(m=>Supplies(site,m,2));
            string label = _catalogList.GetItemText(row);
            bool marked = label.StartsWith("◆ ",StringComparison.Ordinal);
            if (match==marked) continue;
            _catalogList.SetItemText(row,match ? "◆ "+label : label[2..]);
            _catalogList.SetItemCustomFgColor(row,match ? GameUi.Mint : default);
        }
    }

    private void OpenScanner()
    {
        _scanning = true;
        ShowPage(false);
        FocusScanner();
    }

    private void FocusScanner()
    {
        var basic = GetNode<Button>($"{ContentRoot}/ProbeButtons/BasicButton");
        if (!basic.IsVisibleInTree()) return;
        if (!basic.Disabled) basic.GrabFocus();
        else if (_track.IsVisibleInTree()) _track.GrabFocus();
        else GetNode<Button>($"{ContentRoot}/Navigation/Missions").GrabFocus();
    }

    private void OfferFreeLanding(DiscoveryRecord? selected = null)
    {
        _fundingLanding = _gameState.FundingLanding();
        _track.Visible = false;
        if (_fundingLanding is not { } landing || landing.Site == selected && landing.Index == _areaIndex) return;
        var area = landing.Site.Areas[landing.Index];
        _track.Text = area.Visits == 0 || area.OnApproach ? "Find free landing" :
            $"Find free {(area.Clears > 0 ? "revisit" : "retry")}   ·   {MissionRoute.Goals[(int)area.Goal]}   +{MissionRoute.Reward(area.Goal,landing.Site.DifficultyTier)} scrap";
        _track.TooltipText = $"Show {landing.Site.DisplayName}, area {landing.Index+1:00}. Extract to bank the reward.";
        _track.Visible = true;
    }

    private void RefreshProbes()
    {
        if (_gameState.FullKit) return;
        var data = _gameState.Data;
        foreach (var type in Enum.GetValues<ProbeTier>())
        {
            var button = GetNode<Button>($"{ContentRoot}/ProbeButtons/{type}Button");
            int cost = Campaign.ProbeCost(data,type);
            string price = cost == 0 ? "Free" : $"{cost} scrap";
            GameUi.SetEnabled(button,data.Scrap >= cost);
            button.AccessibilityDescription = button.TooltipText =
                $"{price}. Tier {Campaign.SurveyTier(data,type)}. Discover {Campaign.AreasPerSite} unknown areas." +
                (button.Disabled ? $" Need {cost-data.Scrap} more scrap." : "");
            button.QueueRedraw();
        }
    }

    private void ChooseProbe(ProbeTier tier)
    {
        // Resolve only the destination category. Browsing and canceling do not
        // consume a seed, spend scrap or expose any of the four assignments.
        var dialog = new AcceptDialog { Name = "ProbeTarget", Title = tier==ProbeTier.Survey ? "Survey probe" : "Deep probe" };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        var rows = new VBoxContainer { CustomMinimumSize = new(420,0) };
        dialog.AddChild(rows);
        rows.AddChild(GameUi.Heading("DESTINATION"));
        var site = new OptionButton { Name = "Destination" };
        rows.AddChild(site);
        site.AddItem(Campaign.NextDestination(_gameState.Data).Destination switch
        {
            DestinationType.Planet => "Sector planet", DestinationType.MineralWorld => "Mineral world",
            DestinationType.Asteroid => "Asteroid field", DestinationType.BarrenPlanet => "Barren planet",
            DestinationType.RivalShip => "Rival warship", _ => "Local signal"
        });
        site.AddItem("Abandoned ship");
        site.AddItem("Abandoned station");
        var ore = new OptionButton { Name = "Mineral" };
        var launch = new Button { Name = "Launch", Text = $"Launch   /   {Campaign.ProbeCost(_gameState.Data,tier)} scrap" };
        if (tier==ProbeTier.DeepScan)
        {
            rows.AddChild(GameUi.Heading("MAIN MINERAL"));
            rows.AddChild(ore);
            ore.AddItem("Natural deposit");
            var needed = _gameState.RecipeProgress().Shortages;
            foreach (var mineral in MineralWheel.Order)
                ore.AddItem(mineral + (needed.Contains(mineral) ? "   ·   Pinned recipe" : ""));
            if (needed.Length>0) ore.Select(1+MineralWheel.Order.ToList().IndexOf(needed[0]));
            GameUi.InlineChoice(ore,launch.GrabFocus);
        }
        else ore.Free();
        GameUi.InlineChoice(site,() => (tier==ProbeTier.DeepScan ? (Control)ore : launch).GrabFocus());
        rows.AddChild(new Label { Text = "Four areas · Missions revealed on landing" });
        rows.AddChild(launch);
        GameUi.Primary(launch);
        launch.Pressed += () =>
        {
            DestinationType? alternate = site.Selected switch { 1=>DestinationType.AbandonedShip, 2=>DestinationType.AbandonedStation, _=>null };
            MineralType? target = tier==ProbeTier.DeepScan && ore.Selected>0 ? MineralWheel.Order[ore.Selected-1] : null;
            dialog.Hide();
            LaunchProbe(tier,alternate,target);
        };
        dialog.PopupCentered();
        site.GrabFocus();
    }

    private void SetupAreas()
    {
        if (_gameState.FullKit)
        {
            // Only the full-kit smoke suite needs to force each gate condition.
            var actions = GetNode($"{ContentRoot}/Actions");
            var fixture = new OptionButton { Name = "Goal", CustomMinimumSize = new(188,0) };
            GameUi.InlineChoice(fixture,() => _launchButton.GrabFocus());
            actions.AddChild(fixture);
            actions.MoveChild(fixture,0);
            foreach (var goal in MissionRoute.Goals) fixture.AddItem(goal);
            fixture.ItemSelected += i => _areaIndex = (int)i;
            return;
        }
        for (int i=0;i<_areas.Length;i++)
        {
            int index = i;
            var button = new Button { Name = $"Area{i+1}", ToggleMode = true,
                ClipText = true, SelfModulate = Colors.Transparent };
            _areas[i] = button;
            _preview.AddMarker(button,index);
            void Preview()
            {
                if (button.Disabled || _catalogList.GetSelectedItems() is not [var selected]) return;
                var site = _gameState.GetDiscovery(_discoveryIds[selected]);
                if (site != null) SelectArea(site,index);
            }
            button.FocusEntered += Preview;
            button.Pressed += () =>
            {
                if (button.HasFocus()) Preview();
                else if (!button.Disabled) button.GrabFocus();
            };
            // A pointer click previews a landing. Confirm from the keyboard or pad launches it directly.
            button.GuiInput += input =>
            {
                if (!input.IsActionPressed("ui_accept") || button.Disabled || index != _areaIndex) return;
                button.AcceptEvent();
                OnLaunchPressed();
            };
        }
    }

    private void FocusArea()
    {
        if (_gameState.FullKit) { _catalogList.GrabFocus(); return; }
        var area = _areas[_areaIndex];
        if (!area.Disabled) area.GrabFocus();
        else _catalogList.GrabFocus();
    }

    private void SelectArea(DiscoveryRecord site, int index)
    {
        if (_gameState.FullKit)
        {
            _track.Hide();
            GameUi.SetEnabled(_launchButton,true);
            return;
        }
        var data = _gameState.Data;
        int count = Campaign.VisibleAreas(data,site);
        int rank = Campaign.PatrolRank(data,site);
        string patrol = rank > 0 ? $"Patrol {rank}/{Campaign.MaxPatrolRank}" : "Training patrol";
        _areaIndex = index = Math.Clamp(index,0,count-1);
        _preview.ShowLandings(count);
        for (int i=0;i<_areas.Length;i++)
        {
            var button = _areas[i];
            button.Visible = i < count;
            if (!button.Visible) continue;
            var entry = site.Areas[i];
            button.Text = entry.Visits == 0 ? "Unknown" : MissionRoute.Goals[(int)entry.CurrentGoal];
            GameUi.SetEnabled(button,_gameState.CanLand(site,i));
            button.SetPressedNoSignal(i == index);
            button.FocusNeighborBottom = button.GetPathTo(_launchButton);
            button.FocusNeighborTop = button.GetPathTo(_catalogList);
            string title = i == Campaign.Signal ? "Signal" : $"Area {i+1:00}";
            button.AccessibilityName = $"{title} · {button.Text}" + (entry.Clears > 0 ? " · Cleared" :
                entry.StagesCleared>0 ? $" · {entry.StagesCleared}/{entry.Approach.Length+1} stages saved" : "");
            button.AccessibilityDescription = button.TooltipText = $"{button.AccessibilityName}\n" +
                (Faction.Owner(site,i) is { } owner ? $"{owner.Name} · {patrol} · {owner.Mineral} drops\n" : $"{patrol}\n") +
                (button.Disabled ? "Finish your first landing to unlock." : $"{entry.Visits} visits · {entry.Clears} clears") +
                (entry.StageLabel.Length > 0 ? $"\n{entry.StageLabel} · Each extraction saves your progress." : "") +
                (entry.BestSeconds > 0 ? $"\nBest ride: {entry.BestSeconds:0.0}s" : "");
            button.QueueRedraw();
        }
        GameUi.FocusLine(false,true,_areas);
        var area = site.Areas[index];
        _catalogList.FocusNeighborRight = _catalogList.FocusNeighborBottom = _catalogList.GetPathTo(_areas[index]);
        _launchButton.FocusNeighborTop = _launchButton.GetPathTo(_areas[index]);
        bool known = area.Visits > 0;
        var goal = area.CurrentGoal;
        bool explore = Campaign.ExplorationReward(data,site);
        bool objective = Campaign.CountsForCampaign(data,site,index);
        bool canExplore = data.Discoveries.Any(s => _gameState.NextArea(s) >= 0);
        bool gate = Campaign.Gate(data);
        _fundingLanding = null;
        if (gate ? data.Scrap < Campaign.EngineCost(data) : !canExplore && ProbeShortfall > 0)
            OfferFreeLanding(site);
        else
        {
            _track.Visible = !objective && !gate;
            _track.Text = canExplore ? "Find next area" : "Search with probe";
            _track.TooltipText = canExplore ? "Locate an unfinished landing in the current sector." : "Open Discovery to compare probes.";
        }
        GameUi.SetEnabled(_launchButton,!_areas[index].Disabled);
        string location = index == Campaign.Signal ? "Signal" : $"Area {index+1:00}";
        bool board = site.DestinationType == DestinationType.RivalShip;
        _launchButton.Text = _launchButton.Disabled ? "Finish your first landing" :
            area.StagesCleared > 0 && area.Clears == 0 ? $"Continue  ·  {area.StageLabel}" :
            board && index != Campaign.Signal && !known ? $"Board ship  ·  {index+1:00}" :
            !known ? index == Campaign.Signal ? "Follow the signal" : $"Land in area {index+1:00}" :
            $"{(area.Clears == 0 ? "Retry" : "Revisit")}  ·  {MissionRoute.Goals[(int)goal]}";
        int tier = site.DifficultyTier;
        // The new signal can exceed the original survey's Power range.
        string power = known ? _gameState.ContractPower(site,goal).ToString() :
            index == Campaign.Signal ? "unknown" : $"{site.MinPower}–{site.MaxPower}";
        _patrolOwner = Faction.Owner(site,index);
        _location.Text = $"{location}   /   {_areas[index].Text}".ToUpperInvariant();
        _location.Modulate = area.Clears > 0 ? GameUi.Mint : GameUi.Amber;
        _rating.Text = $"Power {power} · Tier {tier}" + (area.StageLabel.Length > 0 ? $" · {area.StageLabel}" : "");
        _rating.AddThemeFontSizeOverride("font_size",area.StageLabel.Length > 0 ? 14 : 16);
        string patrolName = _patrolOwner?.Name ?? "Independent";
        _patrol.Text = rank > 0 ? $"{patrolName} · {patrol}" : $"{patrolName} patrols";
        if (_patrolOwner is { } faction) _patrol.Text += $" · {faction.Mineral} drops";
        _patrol.AddThemeFontSizeOverride("font_size",rank > 0 ? 14 : 16);
        _patrol.MouseFilter = Control.MouseFilterEnum.Pass;
        _patrol.TooltipText = rank > 0 ? "Higher ranks bring more backup. Patrols take more hits, hit harder and attack sooner and more often." : "";
        _patrol.AddThemeStyleboxOverride("normal",new StyleBoxFlat {
            BgColor = _patrolOwner?.Paint.Secondary ?? GameUi.Band(0),
            ContentMarginLeft = _patrolOwner == null ? 8 : 36, ContentMarginTop = 7, ContentMarginBottom = 7 });
        _patrol.AddThemeColorOverride("font_color",_patrolOwner?.Paint.Trim ?? GameUi.Paper);
        _objective.Text = !known ? "Mission revealed on landing." :
            goal == MissionGoal.Boss ? $"Defeat {Campaign.Guardians[site.Sector]} and extract" : MissionRoute.Brief(goal,tier,area.OnApproach);
        string reward = !known ? "" : area.OnApproach ? $"Final: {MissionRoute.Goals[(int)area.Goal]}   ·   +{MissionRoute.Reward(area.Goal,tier)} scrap\n" :
            goal == MissionGoal.Courier ? $"{MissionRoute.Reward(goal,tier)} scrap + {MissionRunData.FullTip} tip   ·   {area.Clears} clears\n" :
            $"+{MissionRoute.Reward(goal,tier)} scrap   ·   {area.Clears} clears\n";
        _detailLabel.Text = $"{reward}Route   /   {MissionRoute.Preview(site,index,area.OnApproach)}";
        if (area.TrialSignal>0 || !area.OnApproach && objective && data.Objective is 6 or 13)
            _detailLabel.Text += $"\nIva’s signal   /   {CampaignStory.Signals[site.Sector]}";
        if (explore) _detailLabel.Text += $"\nFirst area: +{Campaign.ExplorationMinerals} {site.PrimaryMineral}, extractor & installer";
        var recipe = _gameState.RecipeProgress();
        if (recipe.Text.Length>0)
        {
            var sources = recipe.Shortages.Where(m=>Supplies(site,m,index)).ToArray();
            _detailLabel.Text += "\nPinned   /   "+(recipe.Shortages.Length==0 ? "See Materials" :
                sources.Length>0 ? string.Join(", ",sources) : "No match here");
            _detailLabel.TooltipText = recipe.Text;
        }
        else _detailLabel.TooltipText = "";
        _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError :
            data.CompletedMissionCount == 0 ? FlightHint :
            index==Campaign.Signal ? GuardianTip(site.Sector) :
            area.OnApproach ? "Extract to bank cargo and save each stage. Finish the last stage to clear the area." :
            board && known && goal == MissionGoal.Siege && area.Clears==0 ?
                $"Defend your ship   /   Board the {Faction.Owner(site).Name} raider and silence its guns." :
            board && !gate ? "Artificial gravity is failing. Your boosters engage automatically." :
            Campaign.Finished(data) ? "Return to the signal in Last Orbit to raise your prestige." :
            data.Objective == Campaign.AreaClears ? "The signal appeared at this sector's first destination." :
            gate ? "" : !canExplore && ProbeShortfall > 0 ? $"Need {ProbeShortfall} more scrap for a Basic probe. Revisit for free to earn scrap." :
            !canExplore ? "Launch a probe to discover more areas. Revisit for free to earn scrap." :
            objective ? "Campaign   /   Extract here to advance." : "Side mission   /   Loot only.";
    }

    private void DrawPatrol()
    {
        if (_patrolOwner is not { } faction) return;
        GameUi.Stripes(_patrol,new(16-4*faction.Stripes,_patrol.Size.Y*.5f+6),faction.Stripes,faction.Paint.Primary);
    }

    private string GuardianTip(int sector)
    {
        var data = _gameState.Data;
        var kit = _gameState.Loadout();
        var options = data.StarterTricks.Concat(data.Inventory).Where(g => g.Type is ModuleType.Flip or ModuleType.Grab
            && g.Trick?.HasAttack(true)==true).Select(g => g.Build());
        var pick = options.OrderByDescending(m => Campaign.BestSwap(data,kit,m).Power).FirstOrDefault();
        string advice = sector switch
        {
            0 => "Jump the press, then fire.",
            1 => "Hit high sweeps from range. Stay low on warning.",
            2 => "Cover the wide sweep from the center.",
            3 => "Fire between volleys. Leave the beam.",
            4 => "Keep moving between safe lanes.",
            _ => "Switch attacks between dodges. Watch the strike zones."
        };
        return advice+"   /   "+(pick==null ? "Look for ranged flips." : $"Ranged: {EquipmentArt.Name(pick)}");
    }
}
