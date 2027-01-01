using Godot;

public partial class ModuleBar : Control
{
    private PlayerLoadout _loadout;
    private int _hp = -1, _maxHp, _active, _barrier;
    private float _charge, _jump, _integrity;
    private int _recoveryTenths;
    private float _buildup, _progress = -1;
    private int _repeatSlot = -1;
    private int _revision = -1, _airFlips;
    private const int UltimateSlot = EquipmentArt.UltimateSlot, UltimateBit = 1 << UltimateSlot;
    private readonly TrickBonuses[] _bonuses = new TrickBonuses[EquipmentArt.Keys.Length];
    private float _nextPower = 1;
    private string RepeatLabel => $"Next {_nextPower:0%}";
    private const int SlotsX = 198, Step = 80;
    private static readonly Color Ink = GameUi.Ink, Gold = GameUi.Amber;

    public override void _Ready()
    {
        Theme = GameUi.Create();
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        GetNode<Label>("Health").AddThemeFontOverride("font",GameUi.Display);
        GameUi.FollowInput(this,GetNode<GameState>("/root/GameState").Settings,QueueRedraw);
    }

    public void UpdateState(PlayerController player)
    {
        int barrier = Mathf.CeilToInt(player.Barrier);
        // Keep the plate fill and warning accurate with fractional damage and regen.
        float integrity = Mathf.Clamp(player.Life / Mathf.Max(1,player.Capacity),0,1);
        if (_hp != player.CurrentHealth || _maxHp != player.MaxHealth || (_integrity <= .25f) != (integrity <= .25f))
        {
            (_hp,_maxHp) = (player.CurrentHealth,player.MaxHealth);
            var hp = GetNode<Label>("Health");
            hp.Text = $"{_hp}/{_maxHp}";
            hp.AddThemeFontSizeOverride("font_size",hp.Text.Length > 7 ? 13 : hp.Text.Length > 6 ? 16 : 19);
            hp.Modulate = integrity <= .25f ? new("ff8874") : Colors.White;
        }
        float charge = player.OverclockActive ? player.OverclockFraction : player.UltimateCharge;
        int recovery = Mathf.CeilToInt(player.UltimateRecovery * 10);
        int active = (player.JumpCharge > 0 ? 1 : 0) | (player.IsGrinding ? 2 : 0)
            | (player.ActiveTrickKey > 0 ? 1 << (player.ActiveTrickKey + 1) : 0)
            | (player.OverclockActive ? UltimateBit : 0);
        if (_integrity == integrity && _barrier == barrier && _recoveryTenths == recovery &&
            _loadout == player.Loadout && _charge == charge && _jump == player.JumpCharge && _active == active &&
            _buildup == player.ChannelBuildup && _progress == player.ChannelProgress &&
            _repeatSlot == player.RepeatSlot && _nextPower == player.NextRepeatPower && _revision == player.SynergyRevision &&
            _airFlips == player.AirFlips) return;
        if (player.Loadout != null && (_revision != player.SynergyRevision || _active != active || _loadout != player.Loadout ||
            _airFlips != player.AirFlips))
        {
            _revision = player.SynergyRevision;
            _airFlips = player.AirFlips;
            for (int i = 1; i < UltimateSlot; i++)
                _bonuses[i] = player.SocketBonuses(EquipmentArt.Slot(player.Loadout,i), (active & (1 << i)) != 0);
        }
        (_integrity,_barrier) = (integrity,barrier);
        (_buildup,_progress) = (player.ChannelBuildup,player.ChannelProgress);
        _jump = player.JumpCharge;
        (_repeatSlot, _nextPower) = (player.RepeatSlot, player.NextRepeatPower);
        (_loadout, _charge, _active) = (player.Loadout, charge, active);
        _recoveryTenths = recovery;
        QueueRedraw();
    }

    public override string _GetTooltip(Vector2 p)
    {
        if (p.X < SlotsX) return $"Hull integrity   {_hp} / {_maxHp} HP\nShield   {_barrier} HP";
        int column = (int)(p.X - SlotsX) / Step;
        if (_loadout == null || column >= EquipmentArt.RideOrder.Length) return "";
        int i = EquipmentArt.RideOrder[column];
        if (EquipmentArt.Slot(_loadout,i) is not { } item) return i switch {
            0 => "No jump module. You can still jump.", 1 => "No grind module. You can still grind.",
            UltimateSlot => "Ultimate offline", _ => "Empty trick slot"
        };
        var settings = GetNode<GameState>("/root/GameState").Settings;
        string repeat = Repeating(item) ? $"\n{RepeatLabel} power. Land or switch tricks to restore full power." : "";
        string special = i == UltimateSlot ? "\nLand tricks, hit enemies or grind to charge." :
            item.ModuleType == ModuleType.Grab ? "\nTap in the air for a full grab. Hold to extend the grip.\nLeave time to release before landing." : "";
        if (i == UltimateSlot && item.Trick?.Variant == 0)
            special += $"\nAfter Overclock, charge builds during {PlayerController.OverclockRecoverySeconds:0.0}s of recovery.";
        string sockets = item.Trick == null ? GearItem.Describe(item) : EquipmentArt.SocketSummary(item);
        foreach (var slot in System.Enum.GetValues<TrickTrigger>())
            if (_bonuses[i][slot] is { Percent: > 0 } bonus)
                sockets += $"\n{EquipmentArt.Trigger(slot)} +{bonus.Percent}%   /   {bonus.Sources}";
        return $"{EquipmentArt.Keys[i]}   /   {EquipmentArt.Name(item)}   ·   {item.ModuleType}\n{EquipmentArt.LevelLabel(item)}{repeat}{special}\n{sockets}\n[{settings.InventoryHint}] Inventory";
    }

    private bool Repeating(ModuleInstance item) => _repeatSlot >= 0 && item?.Trick != null &&
        EquipmentArt.Slot(_loadout,_repeatSlot)?.InstanceId == item.InstanceId;

    private void Hull()
    {
        bool low = _integrity <= .25f;
        Color tint = EquipmentArt.HullColor(_integrity);
        EquipmentArt.Symbol(this,"RiderHelmet",new(30,23),29,EquipmentArt.RiderColor(_loadout,ModuleType.Hull));
        DrawLine(new(21,24),new(39,24),EquipmentArt.RiderColor(_loadout,ModuleType.Visor),4);
        DrawLine(new(22,22),new(38,22),new Color(1,1,1,.42f),1);
        DrawString(GameUi.Italic,new(47,29),low ? "HULL LOW" : "HULL",HorizontalAlignment.Left,-1,
            low ? 11 : 15,low ? tint : GameUi.Cream);
        var plate = EquipmentArt.Icon("HullPlate");
        DrawRect(new Rect2(14,36,170,19),Ink);
        for (int i=0;i<10;i++)
        {
            var position = new Vector2(17+i*16,38);
            float fill = Mathf.Clamp(_integrity*10-i,0,1);
            if (fill < 1) DrawTextureRect(plate,new Rect2(position,20,15),false,new Color("374a55"));
            if (fill > 0) DrawTextureRectRegion(plate,new Rect2(position,20*fill,15),
                new Rect2(0,0,plate.GetWidth()*fill,plate.GetHeight()),tint);
        }
        var shield = _barrier > 0 ? GameUi.Cyan : GameUi.Muted;
        DrawTextureRect(EquipmentArt.Icon("Shield"),new Rect2(19,57,19,19),false,shield);
        DrawString(GameUi.Italic,new(43,71),"SHIELD",HorizontalAlignment.Left,-1,12,shield);
        DrawLine(new(95,66),new(119,66),shield.Darkened(.6f),1);
        DrawString(GameUi.Display,new(122,71),$"{_barrier} HP",HorizontalAlignment.Right,60,13,shield);
    }

    public override void _Draw()
    {
        var rule = new Color("627e9c95");
        DrawLine(new(0,19),new(0,75),rule);
        Hull();
        if (_loadout == null) return;
        for (int column = 0; column < EquipmentArt.RideOrder.Length; column++)
        {
            int i = EquipmentArt.RideOrder[column];
            var item = EquipmentArt.Slot(_loadout, i);
            bool lit = (_active & (1 << i)) != 0 || i == UltimateSlot && _charge >= 1 && _recoveryTenths == 0;
            bool channel = lit && i is > 0 and < UltimateSlot && _buildup > 0;
            int x = SlotsX + Step*column;
            // Let the active socket light up the strip. Idle slots share the
            // background and are separated by short instrument ticks.
            DrawLine(new(x-3,18),new(x-3,74),column==0 ? rule : new("58779969"));
            var accent = i == UltimateSlot && (_active & UltimateBit) == 0 ? Gold : GameUi.Cyan;
            if (lit)
            {
                GameUi.Wash(this,new(x,9,Step-5,70),new Color(accent,.31f),new Color(accent,0),true);
                DrawLine(new(x,9),new(x+Step-5,9),accent,2);
            }
            string key = EquipmentArt.Keys[i];
            int keyWidth = key.Length <= 2 ? 23 : 43;
            var ink = item == null ? GameUi.Muted : GameUi.Paper;
            if (lit) GameUi.Slab(this,new(x+3,12,keyWidth+2,18),accent,3);
            DrawString(GameUi.Display,new(x+4,26),key,HorizontalAlignment.Center,keyWidth,key.Length > 5 ? 11 : 13,
                lit ? Ink : item == null ? GameUi.Muted : GameUi.Paper);
            if (item != null)
            {
                if (!item.IsPracticeSample) new EquipmentArt.LevelBadge(item).Draw(this,new(x+62,22));
                int bonus = _bonuses[i].Peak;
                bool hold = item.ModuleType == ModuleType.Grab;
                EquipmentArt.Glyph(this,new(x+(hold || bonus > 0 || channel ? 21 : 38),44),item,30,lit);
                if (channel)
                    DrawString(GameUi.Display,new(x+35,bonus > 0 ? 42 : 48),$"×{_buildup:0.00}",
                        HorizontalAlignment.Center,38,12,GameUi.Mint);
                if (bonus > 0)
                {
                    string boost = _airFlips > 0 ? $"×{1+bonus/100f:0.##}" : $"+{bonus}%";
                    DrawString(GameUi.Display,new(x+35,channel ? 55 : 48),boost,HorizontalAlignment.Center,38,
                        boost.Length > 5 ? 10 : 12,Gold);
                }
                else if (hold && !channel)
                    DrawString(GameUi.Display,new(x+36,48),EquipmentArt.TapGrab(item) ? "TAP" : "HOLD",
                        HorizontalAlignment.Center,36,11,GameUi.Muted);
            }
            else DrawString(GameUi.Body,new(x,48),"+",HorizontalAlignment.Center,76,22,new("637884"));
            string label = item == null ? (i == UltimateSlot ? "Offline" : "Empty") : EquipmentArt.SlotName(item);
            if (i == 0) label = _jump > 0 ? $"Jump {_jump:0%}" : "Jump";
            if (i == 1 && item == null) label = "Grind";
            if (i == UltimateSlot && item != null)
            {
                bool active = (_active & UltimateBit) != 0;
                label = active ? $"Live {_charge:0%}" : lit ? "READY" : $"Ult {_charge:0%}";
                if (_recoveryTenths > 0) label = $"Wait {_recoveryTenths/10f:0.0}s";
                ink = active ? GameUi.Cyan : Gold;
            }
            if (Repeating(item)) { label = RepeatLabel; ink = Gold; }
            DrawString(GameUi.Body,new(x+1,70),label,HorizontalAlignment.Center,74,label.Length>10 ? 12 : 14,ink);
            float fill = i switch
            {
                0 when _jump > 0 => _jump,
                UltimateSlot => _charge,
                _ when channel => _progress,
                _ => -1
            };
            if (item == null || fill < 0) continue;
            GameUi.Slab(this,new(x+2,74,70,4),new Color("354658"),2);
            if (fill > 0) GameUi.Slab(this,new(x+2,74,70*fill,4),accent,2);
        }
    }
}
