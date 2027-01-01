using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen
{
    private readonly HBoxContainer _views = new() { Name = "InspectorViews" };
    private readonly Control _pair = new() { Name = "SwapPreview", MouseFilter = MouseFilterEnum.Ignore };
    private ModuleInstance _outgoing, _incoming;
    private int _compareSlot;
    private bool _applied;
    private readonly ScrollContainer _comparison = new() { Name = "Comparison", FocusMode = FocusModeEnum.All,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly VBoxContainer _changes = new() { Name = "Totals", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _parts = new() { Name = "Parts", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private (PlayerLoadout Before, int Slot)? _lastSwap;
    private Action _pendingComparison;
    private int? _pinnedView;
    private int _target = -1, _dragSlot = -1;
    private VScrollBar InspectorBar => _comparison.Visible ? _comparison.GetVScrollBar() : _info.GetVScrollBar();

    private void AddComparison()
    {
        Place(_pair,629,67,300,58);
        _pair.Draw += DrawPair;
        Place(_views,629,InspectorTop,300,30);
        // A mouse can still read the comparison while the pad stays on destinations.
        _views.MouseBehaviorRecursive = _comparison.MouseBehaviorRecursive = _info.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Enabled;
        _views.AddThemeConstantOverride("separation",4);
        foreach (string name in new[] { "Changes","Parts","Details" })
        {
            var button = new Button { Text = name, Name = name, ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            GameUi.InspectorTab(button);
            _views.AddChild(button);
            button.FocusEntered += () => PinView(button.GetIndex());
            button.Pressed += () => PinView(button.GetIndex());
        }
        Place(_comparison,629,InspectorTop+36,300,454-InspectorTop-36);
        foreach (var page in new[] { _changes, _parts })
        {
            page.AddThemeConstantOverride("separation",2);
            _comparison.AddChild(page);
        }
        _comparison.GuiInput += input => ScrollInspector(input,_comparison.GetVScrollBar());
        _info.GuiInput += input => ScrollInspector(input,_info.GetVScrollBar());
        foreach (var bar in new[] { _comparison.GetVScrollBar(), _info.GetVScrollBar() })
        {
            GameUi.StickScroll(bar,_state.Settings);
            bar.VisibilityChanged += () => _shortcuts?.QueueRedraw();
        }
    }

    private void DrawPair()
    {
        void Card(int x, ModuleInstance item, string status, Color tint)
        {
            GameUi.Faceplate(_pair,new(x,0,142,58),6,new("152640"),tint);
            if (item != null) Glyph(_pair,new(x+23,29),item,34);
            else Symbol(_pair,"EmptySocket",new(x+23,29),32);
            _pair.DrawString(GameUi.Italic,new(x+44,15),status,HorizontalAlignment.Left,96,12,tint);
            string name = item == null ? "Empty" : EquipmentArt.Name(item);
            int size = GameUi.Body.GetStringSize(name,fontSize:14).X > 95 ? 12 : 14;
            if (item != null && GameUi.Body.GetStringSize(name,fontSize:size).X > 95)
                name = SlotName(item);
            _pair.DrawString(GameUi.Body,new(x+44,33),name,HorizontalAlignment.Left,96,size,GameUi.Paper);
            if (item == null) return;
            string level = item.IsPracticeSample ? "Practice" : item.Level > 0 ? $"Lv {item.Level}" : item.Rarity.ToString();
            _pair.DrawString(GameUi.Body,new(x+44,50),level,HorizontalAlignment.Left,95,13,QualityColor(item.Rarity));
        }
        Card(0,_outgoing,_applied ? "BEFORE" : "CURRENT",Muted);
        Card(158,_incoming,_applied ? "EQUIPPED" : "PROPOSED",_applied ? GameUi.Mint : GameUi.Cyan);
        _pair.DrawPolyline([new(147,23),new(153,29),new(147,35)],GameUi.Cyan,2,true);
    }

    private void ScrollInspector(InputEvent input,VScrollBar bar)
    {
        if (!bar.Visible) return;
        if (GameSettings.MenuPress(input,"ui_down") && bar.Value < bar.MaxValue-bar.Page) bar.Value += 72;
        else if (GameSettings.MenuPress(input,"ui_up") && bar.Value > 0) bar.Value -= 72;
        else return;
        AcceptEvent();
    }

    private void PinView(int index)
    {
        bool changed = _pinnedView!=index;
        _pinnedView = index;
        ShowView(index);
        if (changed && !_state.Settings.ReducedMotion)
        {
            var page = _comparison.Visible ? (Control)_comparison : _info;
            page.Modulate = new(1,1,1,.58f);
            page.CreateTween().TweenProperty(page,"modulate",Colors.White,.13);
        }
    }

    private void ShowView(int index)
    {
        if (index is 0 or 1 && _pendingComparison != null)
        {
            _pendingComparison();
            _pendingComparison = null;
        }
        _views.Visible = index >= 0;
        if (_views.Visible) GameUi.FocusLine(false,true,_views.GetChildren().Cast<Button>().ToArray());
        _changes.Visible = index == 0;
        _parts.Visible = index == 1;
        _comparison.Visible = _changes.Visible || _parts.Visible;
        _pair.Visible = _comparison.Visible;
        _previewIcon.Visible = !_pair.Visible && (_previewItem != null || _previewPart != null);
        _inspect.Visible = _kind.Visible = _grade.Visible = _motion.Visible = !_pair.Visible;
        _info.Visible = !_comparison.Visible;
        LayoutDetails();
        for (int i=0;i<_views.GetChildCount();i++)
        {
            var button = _views.GetChild<Button>(i);
            button.ButtonPressed = index == i;
            button.FocusNeighborBottom = button.GetPathTo(_comparison.Visible ? _comparison : DetailsFocus);
        }
        _comparison.ScrollVertical = 0;
        _info.ScrollToLine(0);
    }

    private void ResetComparison()
    {
        _pendingComparison = null;
        _detailHost = null;
        ShowView(-1);
        if (_target >= 0) _slots.GetChild<Control>(_target).QueueRedraw();
        _target = -1;
        _shortcuts.QueueRedraw();
    }

    private void PreviewDrop(ModuleInstance item,int slot)
    {
        if (_dragSlot == slot) return;
        _dragSlot = slot;
        Inspect(item,null,true,slot);
    }

    private void EndPreview()
    {
        _dragSlot = -1;
        Inspect(_selected,_loose);
    }

    public override void _Notification(int what)
    {
        if (what != NotificationDragEnd || _dragSlot < 0) return;
        EndPreview();
    }

    private static HBoxContainer Line(Container page,bool header = false)
    {
        var row = new HBoxContainer { CustomMinimumSize = new(0,header ? 21 : 19) };
        row.AddThemeConstantOverride("separation",4);
        Color fill = GameUi.Band(page.GetChildCount(),header);
        row.Draw += () => row.DrawRect(new Rect2(Vector2.Zero,row.Size),fill);
        page.AddChild(row);
        return row;
    }

    private static Label Column(Container row,string text,Color tint,int width = 0)
    {
        var cell = new Label { Text = text, CustomMinimumSize = new(width,0), VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill,
            HorizontalAlignment = width == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right };
        if (width == 0) cell.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        cell.AddThemeColorOverride("font_color",tint);
        cell.AddThemeFontSizeOverride("font_size",13);
        row.AddChild(cell);
        return cell;
    }

    private void Change(string label,float before,float after,string unit = "",bool neutral = false,bool parts = false,bool power = false)
    {
        float delta = MathF.Round(MathF.Round(after,2)-MathF.Round(before,2),2);
        if (delta == 0 && !power && !parts) return;
        var tint = neutral ? GameUi.Cyan : ChangeColor(delta);
        var row = Line(parts ? _parts : _changes,parts || power);
        if (power) row.Name = "Power";
        Column(row," "+label,parts || power ? Gold : GameUi.Paper);
        if (parts) Column(row,$"{before:0.##}{unit} → {after:0.##}{unit}",GameUi.Paper,1);
        else
        {
            Column(row,$"{before:0.##}{unit}",Muted,54);
            if (!power) Column(row,"→",Muted,16);
            Column(row,$"{after:0.##}{unit}",delta==0 ? GameUi.Paper : tint,54);
            if (!power)
            {
                Column(row,neutral ? "" : delta > 0 ? "▲ " : "▼ ",tint,18);
                return;
            }
        }
        var change = Column(row,delta == 0 ? "— " : $"{delta:+0.##;-0.##}{unit} ",tint,59);
        if (delta != 0)
        {
            var badge = new StyleBoxFlat { BgColor = new(tint,.11f), BorderColor = new(tint,.55f), BorderWidthLeft = 2 };
            badge.SetContentMarginAll(0);
            change.AddThemeStyleboxOverride("normal",badge);
        }
    }

    // Speed on a Board or a socket can change a different equipped trick.
    private void CompareTiming(ModuleInstance host, RiderStats before, RiderStats after)
    {
        var type = host.ModuleType;
        var trick = host.Trick;
        var attack = trick.Slots.GetValueOrDefault(TrickTrigger.During)?.Active;
        if (type == ModuleType.Ultimate)
        {
            if (attack?.TimedAttack == true && before["ultimate_trick_speed"] != after["ultimate_trick_speed"])
                Column(_changes,$"{attack.Name} interval: {attack.TickInterval(type,before):0.###}s → {attack.TickInterval(type,after):0.###}s",GameUi.Cyan);
            return;
        }
        if (type == ModuleType.Grab && attack?.BuildsPower == true && before.GripBuildSeconds != after.GripBuildSeconds)
            Column(_changes,$"{EquipmentArt.Name(host)} grip to ×2: {before.GripBuildSeconds:0.##}s → {after.GripBuildSeconds:0.##}s",GameUi.Cyan);
        float start = trick.Duration(type,before.TrickSpeed(type)), end = trick.Duration(type,after.TrickSpeed(type));
        if (Mathf.IsEqualApprox(start,end)) return;
        string label = EquipmentArt.Name(host) + (type is ModuleType.Grind or ModuleType.Grab ? " minimum" : "");
        Change(label,start,end,"s",neutral:true);
        if (type == ModuleType.Flip && attack?.TimedAttack == true && attack.FlipTicks(start) != attack.FlipTicks(end))
            Column(_changes,$"{attack.Name} pulses: {attack.FlipTicks(start)} → {attack.FlipTicks(end)}",
                ChangeColor(attack.FlipTicks(end)-attack.FlipTicks(start)));
    }

    // Use the same loadouts the rider uses: one host on several keys still contributes only once.
    private void Compare(PlayerLoadout before,PlayerLoadout after,RiderStats totals,int slot,bool applied)
    {
        var old = Slot(before,slot);
        var item = Slot(after,slot);
        if (!applied)
        {
            _target = slot;
            _slots.GetChild<Control>(slot).QueueRedraw();
        }
        _outgoing = old;
        _incoming = item;
        _compareSlot = slot;
        _applied = applied;
        _pair.QueueRedraw();
        UpdatePairLabel();
        // Keep the selected comparison tab as the player moves between candidates.
        int view = _dragSlot < 0 && _pinnedView.HasValue ? _pinnedView.Value :
            old == null && !_placing && _dragSlot < 0 ? 2 : 0;
        if (view==2 && old==null)
        {
            _views.GetChild<Button>(1).Visible = totals.Contributes(item.InstanceId) ||
                before.GetAllModules().Any(m=>m.InstanceId==item.InstanceId);
            _pendingComparison = () => BuildComparison(before,after,totals,slot);
        }
        else BuildComparison(before,after,totals,slot);
        ShowView(view == 1 && !_views.GetChild<Button>(1).Visible ? 0 : view);
    }

    private void UpdatePairLabel()
    {
        _pair.AccessibilityName = $"{(_applied ? "Equipped" : "Preview")}  [{SlotLabel(_compareSlot)}]   " +
            $"{(_outgoing == null ? "Empty" : EquipmentArt.Name(_outgoing))} → {(_incoming == null ? "Empty" : EquipmentArt.Name(_incoming))}";
    }

    private void BuildComparison(PlayerLoadout before,PlayerLoadout after,RiderStats totals,int slot)
    {
        var old = Slot(before,slot);
        var item = Slot(after,slot);
        var stats = new RiderStats();
        stats.Resolve(before);
        foreach (var page in new[] { _changes, _parts })
            foreach (Node child in page.GetChildren()) { page.RemoveChild(child); child.QueueFree(); }
        string from = old == null ? "Empty" : EquipmentArt.Name(old);
        Change("Rider power",Campaign.Rating(_state.Data,before),Campaign.Rating(_state.Data,after),power:true);
        if (before.HasRangedAirTrick && !after.HasRangedAirTrick)
            Column(_changes,"No ranged attack left on flips or grabs.",Loss);
        if (!before.HasRangedAirTrick && after.HasRangedAirTrick)
            Column(_changes,"Adds a ranged air attack.",GameUi.Mint);
        if (old?.Trick is { } current && item?.Trick is { } next)
        {
            Change("Output",MathF.Round(current.Rating(old.ModuleType),1),MathF.Round(next.Rating(item.ModuleType),1));
            string timing = item.ModuleType == ModuleType.Grind ? "Min. grind time" :
                old.ModuleType == ModuleType.Grab || item.ModuleType == ModuleType.Grab ? "Min. time" : "Duration";
            float oldTime = current.Duration(old.ModuleType,stats.TrickSpeed(old.ModuleType));
            float newTime = next.Duration(item.ModuleType,totals.TrickSpeed(item.ModuleType));
            Change(timing,oldTime,newTime,"s",neutral:true);
            if (item.ModuleType is ModuleType.Flip or ModuleType.Grab && old.ModuleType is ModuleType.Flip or ModuleType.Grab)
                Change("Output / second",MathF.Round(current.Rating(old.ModuleType)/oldTime,1),
                    MathF.Round(next.Rating(item.ModuleType)/newTime,1));
            if (item.ModuleType == ModuleType.Ultimate && (current.Variant == 0 || next.Variant == 0))
                Change("Damage immunity",current.Variant == 0 ? oldTime : 0,next.Variant == 0 ? newTime : 0,"s");
        }
        if (old?.Properties.Count > 0 || item?.Properties.Count > 0)
        {
            // Intrinsic rolls on flips and grabs apply to the individual key.
            var a = old == null ? new ResolvedModuleEffects() : ModuleEffectResolver.ResolveModule(old);
            var b = item == null ? new ResolvedModuleEffects() : ModuleEffectResolver.ResolveModule(item);
            var rolls = (old?.Properties ?? Array.Empty<RolledModuleProperty>()).Concat(item?.Properties ?? Array.Empty<RolledModuleProperty>());
            foreach (var property in rolls.Select(p => ModulePropertyCatalog.GetDefinition(p.PropertyId)).DistinctBy(p => p.Effect))
                if (!Mathf.IsEqualApprox(a[property.Effect],b[property.Effect]))
                    Change(property.DisplayName,a[property.Effect],b[property.Effect],"×");
        }

        if (item?.Trick != null || old?.Trick != null || item?.Gear != null || old?.Gear != null ||
            item?.OllieBonus != null || old?.OllieBonus != null)
        {
            if (item?.Gear != null || old?.Gear != null)
            {
                if (old?.Synergy != null) Column(_changes,"Out: " + old.Synergy.Describe(null,before),Loss);
                if (item?.Synergy != null) Column(_changes,"In: " + item.Synergy.Describe(null,after),Gold);
            }
            foreach (var host in after.GetAllModules())
                if (host.Trick != null && host.InstanceId != item?.InstanceId) CompareTiming(host,stats,totals);
            if (!totals.TimedUltimate && totals["ultimate_trick_speed"] > 0 &&
                (stats.TimedUltimate || totals["ultimate_trick_speed"] != stats["ultimate_trick_speed"]))
                Column(_changes,"Ultimate attack speed inactive · needs a timed During attack.",Gold);
            bool keep = old != null && after.GetAllModules().Any(m => m.InstanceId == old.InstanceId);
            bool shared = item != null && before.GetAllModules().Any(m => m.InstanceId == item.InstanceId);
            bool changed = false, points = false;
            foreach (var stat in PassiveCatalog.All)
            {
                var id = stat.Id;
                var outgoing = stats.Sources(id).Where(s => s.Host.InstanceId == old?.InstanceId).ToArray();
                var incoming = totals.Sources(id).Where(s => s.Host.InstanceId == item?.InstanceId).ToArray();
                if (outgoing.Length + incoming.Length == 0) continue;
                string label = stat.BonusName() + (Math.Abs(totals.Raw(id)) > RiderStats.Limit(id) ? " (capped)" : "");
                // All rolls for a given passive have the same polarity. Show
                // protection as a magnitude, including zero when it goes away.
                float start = Math.Abs(stats[id])*100, end = Math.Abs(totals[id])*100;
                if (!Mathf.IsEqualApprox(stats[id],totals[id]))
                {
                    if (!changed) ComparisonHeading("PASSIVE TOTALS","Socket",GameUi.Mint);
                    changed = true;
                    points |= stat.Unit == BonusUnit.PercentagePoints;
                    Change(label,start,end,Unit(stat));
                }
                // Keep both sources beside their net result, even if their triggers differ or they cancel out.
                Change(label,start,end,Unit(stat),parts:true);
                foreach (var source in outgoing) Part(source,stat,false,keep);
                foreach (var source in incoming) Part(source,stat,true,shared);
            }
            if (points) Column(_changes,"pp = percentage points",Muted);
            if (keep) Column(_changes,$"{from} stays on another key. Its bonuses remain active.",Muted);
            if (shared) Column(_changes,$"{EquipmentArt.Name(item)} already contributes its bonuses on another key.",Muted);
            if (keep || shared) Column(_parts,"Shared parts stay active on another key and count once.",Muted);
            if (shared) Column(_changes,"Both keys share repeat power. Land or switch tricks for full strength.",Gold);
            if (item?.Trick != null) CompareActives(old,item,totals);
            else if (!keep && old?.Trick != null)
                foreach (var (trigger,part) in old.Trick.Slots.OrderBy(p => p.Key))
                    Prefix(Column(_changes,$"{Trigger(trigger)}   /   {part.Active.Name} → Empty",Loss),RoleIcon(part.Active.Role),18);
        }
        _views.GetChild<Button>(1).Visible = _parts.GetChildCount() > 1;
    }

    private void ComparisonHeading(string title,string icon,Color tint)
    {
        var label = GameUi.Heading(title,13);
        Prefix(label,icon,16);
        label.AddThemeColorOverride("font_color",tint);
        _changes.AddChild(label);
    }

    // Keep the numerical changes together. Pulse and buildup details live on the chip.
    private void CompareActives(ModuleInstance old,ModuleInstance item,RiderStats totals)
    {
        var type = item.ModuleType;
        var trick = item.Trick;
        ComparisonHeading("ACTIVE CHIPS","Plasma",GameUi.Cyan);
        if (old?.Trick == null)
        {
            string hold = type == ModuleType.Grab ? " minimum" : "";
            Column(_changes,$"{type}   ·   {trick.Duration(type,totals.TrickSpeed(type)):0.00}s{hold}" +
                $"   ·   Output {trick.Rating(type):0.#}",GameUi.Paper);
        }
        if (type == ModuleType.Grab) Column(_changes,GrabTiming(item,totals),Gold);
        foreach (var trigger in Enum.GetValues<TrickTrigger>())
        {
            var prior = old?.Trick?.Slots.GetValueOrDefault(trigger)?.Active;
            var incoming = trick.Slots.GetValueOrDefault(trigger)?.Active;
            if (prior == null && incoming == null) continue;
            string change = prior == null || prior == incoming ? "" : $"{prior.Name} → ";
            var label = Column(_changes,$"{Trigger(trigger)}   /   {change}{incoming?.Name ?? "Empty"}",
                incoming == null ? Loss : GameUi.Paper);
            Prefix(label,incoming == null ? "EmptySocket" : RoleIcon(incoming.Role),18);
            string range = incoming == null ? "" : AttackRange(incoming,trigger,type,totals);
            if (range != "") Column(_changes,$"   {range}",GameUi.Paper);
        }
    }

    private void Part(RiderStats.Contribution source,PassiveDefinition stat,bool adding,bool alreadyActive)
    {
        var row = Line(_parts);
        string name = (adding ? "In" : "Out") + "   ·   " + (source.Item == null ? EquipmentArt.Name(source.Host) :
            $"{source.Item.Active.Name}   /   {Trigger(source.Slot.Value)}");
        Prefix(Column(row,name,Mineral(source.Mineral)),source.Mineral.ToString(),18);
        decimal amount = (adding ? source.Percent : -source.Percent)*stat.BonusSign;
        var value = alreadyActive ? Column(row,"Shared ",Muted,80) :
            Column(row,$"{amount:+0.##;-0.##}{Unit(stat)} ",ChangeColor((float)amount),80);
        new RollBadge(source.Roll).Attach(value);
    }
}
