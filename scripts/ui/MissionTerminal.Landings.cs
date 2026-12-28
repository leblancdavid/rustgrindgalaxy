using Godot;
using System;
using System.Linq;

public partial class MissionTerminal
{
    private readonly Button[] _areas = new Button[Campaign.AreasPerSite+1];
    private int _areaIndex;
    private (DiscoveryRecord Site, int Index)? _fundingLanding;
    private bool HasLocalSite => _gameState.Data.Discoveries.Any(s => s.Sector == _gameState.Data.Sector);
    private int ProbeShortfall => Campaign.ProbeCost(_gameState.Data,ProbeTier.Basic) - _gameState.Data.Scrap;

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
        _track.Text = area.Visits == 0 ? "Find free landing" :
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
        var row = GetNode<HBoxContainer>($"{ContentRoot}/Areas");
        for (int i=0;i<_areas.Length;i++)
        {
            int index = i;
            var button = new Button { Name = $"Area{i+1}", ToggleMode = true,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0,58),
                SelfModulate = Colors.Transparent };
            _areas[i] = button;
            row.AddChild(button);
            var face = new Control { MouseFilter = MouseFilterEnum.Ignore };
            button.AddChild(face);
            face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            button.Draw += face.QueueRedraw;
            face.Draw += () => DrawArea(face,button,index);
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
            // Pointer clicks still preview the card. Confirm from the keyboard or pad launches it directly.
            button.GuiInput += input =>
            {
                if (!input.IsActionPressed("ui_accept") || button.Disabled || index != _areaIndex) return;
                button.AcceptEvent();
                OnLaunchPressed();
            };
        }
    }

    private static void DrawArea(Control face, Button button, int index)
    {
        bool selected = button.ButtonPressed;
        bool cleared = button.GetMeta("cleared",false).AsBool();
        bool focus = button.HasFocus();
        var text = focus ? GameUi.Ink : button.Disabled ? GameUi.Muted : GameUi.Cream;
        var accent = focus ? GameUi.Ink : button.Disabled ? GameUi.Muted : cleared ? GameUi.Mint : GameUi.Cyan;
        var fill = focus ? GameUi.Amber : button.Disabled ? new Color("151f34") :
            selected ? new Color("164659") : button.IsHovered() ? new Color("324c68") : new Color("1b2c49");
        GameUi.Faceplate(face,new(3,3,face.Size.X-6,52),7,fill,focus ? GameUi.Rust : selected ? GameUi.Cyan : null);
        Vector2 center = new(28,29);
        if (button.Disabled)
        {
            face.DrawArc(center+Vector2.Up*4,6,Mathf.Pi,Mathf.Tau,16,accent,2,true);
            face.DrawRect(new(center+new Vector2(-9,-4),18,14),accent);
            face.DrawCircle(center+Vector2.Down*3,2,GameUi.Ink);
        }
        else if (cleared)
        {
            face.DrawCircle(center,13,accent,false,2,true);
            face.DrawPolyline([center+new Vector2(-7,0),center+new Vector2(-2,5),center+new Vector2(7,-6)],accent,2,true);
        }
        else
        {
            face.DrawCircle(center,13,accent,false,2,true);
            face.DrawCircle(center,3,accent);
            for (int j=0;j<4;j++)
            {
                Vector2 ray = Vector2.FromAngle(j*Mathf.Pi/2);
                face.DrawLine(center+ray*9,center+ray*17,accent,1.5f,true);
            }
        }
        face.DrawString(GameUi.Italic,new(51,23),index == Campaign.Signal ? "SIGNAL" : $"AREA  {index+1:00}",
            fontSize:13,modulate:accent);
        face.DrawString(GameUi.Body,new(51,43),button.Disabled ? "Locked" : button.Text,fontSize:16,modulate:text);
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
        _areaIndex = index = Math.Clamp(index,0,count-1);
        _preview.ShowLanding(index,count);
        for (int i=0;i<_areas.Length;i++)
        {
            var button = _areas[i];
            button.Visible = i < count;
            if (!button.Visible) continue;
            var entry = site.Areas[i];
            button.Text = entry.Visits == 0 ? "Unknown" : MissionRoute.Goals[(int)entry.Goal];
            button.SetMeta("cleared",entry.Clears > 0);
            GameUi.SetEnabled(button,_gameState.CanLand(site,i));
            button.SetPressedNoSignal(i == index);
            button.FocusNeighborBottom = button.GetPathTo(_launchButton);
            button.FocusNeighborTop = button.GetPathTo(_catalogList);
            button.AccessibilityDescription = button.TooltipText = button.Disabled ? "Finish your first landing to unlock." :
                $"Area {i+1:00} · {button.Text} · {entry.Visits} visits · {entry.Clears} clears" +
                (entry.BestSeconds > 0 ? $"\nBest ride: {entry.BestSeconds:0.0}s" : "");
            button.QueueRedraw();
        }
        GameUi.FocusLine(false,true,_areas);
        var area = site.Areas[index];
        _catalogList.FocusNeighborRight = _catalogList.FocusNeighborBottom = _catalogList.GetPathTo(_areas[index]);
        _launchButton.FocusNeighborTop = _launchButton.GetPathTo(_areas[index]);
        bool known = area.Visits > 0;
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
        _launchButton.Text = _launchButton.Disabled ? "Finish your first landing" :
            !known ? index == Campaign.Signal ? "Follow the signal" : $"Land in area {index+1:00}" :
            $"{(area.Clears == 0 ? "Retry" : "Revisit")}  ·  {MissionRoute.Goals[(int)area.Goal]}";
        int tier = site.DifficultyTier;
        // The new signal can exceed the original survey's Power range.
        string power = known ? _gameState.ContractPower(site,area.Goal).ToString() :
            index == Campaign.Signal ? "unknown" : $"{site.MinPower}–{site.MaxPower}";
        _rating.Text = $"{site.DisplayName}   /   Power {power}   ·   Tier {tier}";
        _objective.Text = !known ? $"{location}   /   Mission unknown until landing" :
            area.Goal == MissionGoal.Boss ? $"Defeat {Campaign.Guardians[site.Sector]} and extract" : MissionRoute.Brief(area.Goal,tier);
        string reward = known ? $"+{MissionRoute.Reward(area.Goal,tier)} scrap" : "Unsurveyed";
        _detailLabel.Text = $"{reward}   ·   {site.PrimaryMineral} / {site.SecondaryMineral}\n" +
            $"Route   {MissionRoute.Preview(site,index)}\n{Campaign.Sectors[site.Sector]}   ·   {Campaign.Conditions[site.Sector]}";
        _statusLabel.Text = _gameState.SaveError.Length > 0 ? _gameState.SaveError :
            data.CompletedMissionCount == 0 ? FlightHint :
            Campaign.Finished(data) ? "Return to the signal in Last Orbit to raise your prestige." :
            data.Objective == Campaign.AreaClears ? "The signal appeared at this sector's first destination." :
            gate ? "" : !canExplore && ProbeShortfall > 0 ? $"Need {ProbeShortfall} more scrap for a Basic probe. Revisit for free to earn scrap." :
            !canExplore ? "Launch a probe to discover more areas. Revisit for free to earn scrap." :
            objective ? "Campaign   /   Extract here to advance." : "Side mission   /   Loot only.";
    }
}
