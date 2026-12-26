using Godot;

public partial class ModuleBar : Control
{
    private PlayerLoadout _loadout;
    private int _hp = -1, _maxHp, _active, _barrier;
    private float _charge, _jump, _integrity;
    private int _repeatSlot = -1;
    private int _revision = -1;
    private readonly TrickBonuses[] _bonuses = new TrickBonuses[7];
    private float _nextPower = 1;
    private bool _pad;
    private string RepeatLabel => _nextPower < .01f ? "Next <1%" : $"Next {_nextPower:0.#%}";
    private const int SlotsX = 198, Step = 80;
    private static readonly Color Ink = GameUi.Ink, Gold = GameUi.Amber;
    private static readonly StyleBoxFlat Slot = GameUi.Box("162832","41515a");
    private static readonly StyleBoxFlat Live = GameUi.Box("14444c","70f6ff");
    private static readonly StyleBoxFlat Empty = GameUi.Box("0c161e","30404a");

    public override void _Ready()
    {
        Theme = GameUi.Create();
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        GetNode<Label>("Health").AddThemeFontOverride("font",GameUi.Display);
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
        int active = (player.JumpCharge > 0 ? 1 : 0) | (player.IsGrinding ? 2 : 0)
            | (player.ActiveTrickKey > 0 ? 1 << (player.ActiveTrickKey + 1) : 0)
            | (player.OverclockActive ? 64 : 0);
        if (_integrity == integrity && _barrier == barrier && _pad == GameSettings.UsingPad &&
            _loadout == player.Loadout && _charge == charge && _jump == player.JumpCharge && _active == active &&
            _repeatSlot == player.RepeatSlot && _nextPower == player.NextRepeatPower && _revision == player.SynergyRevision) return;
        if (player.Loadout != null && (_revision != player.SynergyRevision || _active != active || _loadout != player.Loadout))
        {
            _revision = player.SynergyRevision;
            for (int i = 1; i <= 5; i++)
                _bonuses[i] = player.SocketBonuses(EquipmentArt.Slot(player.Loadout,i), (active & (1 << i)) != 0);
        }
        (_integrity,_barrier) = (integrity,barrier);
        _pad = GameSettings.UsingPad;
        _jump = player.JumpCharge;
        (_repeatSlot, _nextPower) = (player.RepeatSlot, player.NextRepeatPower);
        (_loadout, _charge, _active) = (player.Loadout, charge, active);
        QueueRedraw();
    }

    public override string _GetTooltip(Vector2 p)
    {
        if (p.X < SlotsX) return $"Hull integrity   {_hp} / {_maxHp} HP\nShield   {_barrier} HP";
        int i = (int)(p.X - SlotsX) / Step;
        if (_loadout == null || i >= 7) return "";
        if (EquipmentArt.Slot(_loadout,i) is not { } item) return i == 6 ? "Ultimate offline" : "Empty trick slot";
        var settings = GetNode<GameState>("/root/GameState").Settings;
        string repeat = i == _repeatSlot ? $"\n{RepeatLabel} power. Switch tricks or wait to restore full power." : "";
        string special = i == 6 ? "\nLand tricks, hit enemies or grind to charge." : "";
        string sockets = item.Trick == null ? GearItem.Describe(item) : EquipmentArt.SocketSummary(item);
        foreach (var slot in System.Enum.GetValues<TrickTrigger>())
            if (_bonuses[i][slot] is { Percent: > 0 } bonus)
                sockets += $"\n{EquipmentArt.Trigger(slot)} +{bonus.Percent}%   /   {bonus.Sources}";
        return $"{EquipmentArt.Keys[i]}   /   {EquipmentArt.Name(item)}   ·   {item.ModuleType}\n{EquipmentArt.Grade(item.Rarity)}{repeat}{special}\n{sockets}\n[{settings.NameOf(10)}] Inventory";
    }

    private void Hull()
    {
        bool low = _integrity <= .25f;
        Color tint = EquipmentArt.HullColor(_integrity);
        EquipmentArt.Symbol(this,"Hull",new(30,23),29);
        DrawString(GameUi.Display,new(49,29),low ? "HULL LOW" : "HULL",HorizontalAlignment.Left,-1,
            low ? 12 : 14,low ? tint : GameUi.Paper);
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
        DrawString(GameUi.Display,new(43,71),"SHIELD",HorizontalAlignment.Left,-1,12,shield);
        DrawLine(new(95,66),new(119,66),shield.Darkened(.6f),1);
        DrawString(GameUi.Display,new(122,71),$"{_barrier} HP",HorizontalAlignment.Right,60,13,shield);
    }

    public override void _Draw()
    {
        GameUi.DrawFrame(this);
        Hull();
        if (_loadout == null) return;
        for (int i = 0; i < 7; i++)
        {
            var item = EquipmentArt.Slot(_loadout, i);
            bool lit = (_active & (1 << i)) != 0 || i == 6 && _charge >= 1;
            int x = SlotsX + Step*i;
            DrawStyleBox(item == null ? Empty : lit ? Live : Slot,new Rect2(x,10,Step-4,68));
            if (lit) DrawLine(new(x+1,11),new(x+75,11),GameUi.Cyan,2);
            string key = EquipmentArt.Keys[i];
            int keyWidth = key.Length <= 2 ? 23 : 49;
            var ink = item == null ? GameUi.Muted : GameUi.Paper;
            DrawRect(new Rect2(x+4,13,keyWidth,17),lit ? GameUi.Cyan : Ink);
            DrawString(GameUi.Display,new(x+4,26),key,HorizontalAlignment.Center,keyWidth,key.Length > 5 ? 11 : 13,lit ? Ink : ink);
            if (item != null)
            {
                EquipmentArt.Glyph(this,new(x+20,43),item,.88f,lit);
                EquipmentArt.QualityBolt(this,item.Rarity,new(x+64,21));
                var bonus = _bonuses[i];
                EquipmentArt.Sockets(this,item.Trick,new(x+54,46),11,bonus.Mask);
                if (bonus.Peak > 0)
                    DrawString(GameUi.Display,new(x+35,38),$"+{bonus.Peak}%",HorizontalAlignment.Center,38,11,Gold);
                else if (item.ModuleType == ModuleType.Grab)
                    DrawString(GameUi.Display,new(x+36,38),"HOLD",HorizontalAlignment.Center,36,10,GameUi.Muted);
            }
            else DrawString(GameUi.Body,new(x,48),"+",HorizontalAlignment.Center,76,22,new("637884"));
            string label = item == null ? (i == 6 ? "Offline" : "Empty") : EquipmentArt.SlotName(item);
            if (i == 0) label = _jump > 0 ? $"Jump {_jump:0%}" : "Jump";
            if (i == 6 && item != null)
            {
                bool active = (_active & 64) != 0;
                label = active ? $"Live {_charge:0%}" : lit ? "READY" : $"Ult {_charge:0%}";
                ink = active ? GameUi.Cyan : Gold;
            }
            if (i == _repeatSlot && item?.Trick != null) { label = RepeatLabel; ink = Gold; }
            DrawString(GameUi.Body,new(x+1,70),label,HorizontalAlignment.Center,74,label.Length>10 ? 12 : 14,ink);
            if (item == null || i != 6 && (i != 0 || _jump == 0)) continue;
            DrawRect(new Rect2(x+2,73,72,4),Ink);
            DrawRect(new Rect2(x+2,73,72*(i == 6 ? _charge : _jump),4),i == 0 || (_active & 64) != 0 ? GameUi.Cyan : Gold);
        }
    }
}
