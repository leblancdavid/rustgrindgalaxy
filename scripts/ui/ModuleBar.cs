using Godot;

public partial class ModuleBar : Control
{
    private PlayerLoadout _loadout;
    private int _hp = -1, _maxHp, _active;
    private float _charge;
    private int _repeatSlot = -1;
    private float _nextPower = 1;
    private bool _pad;
    private string RepeatLabel => _nextPower < .01f ? "Next <1%" : $"Next {_nextPower:0.#%}";
    private static readonly Color Ink = new("090e18"), Gold = new("ffc364");

    public void UpdateState(PlayerController player)
    {
        if (_hp != player.CurrentHealth || _maxHp != player.MaxHealth)
        {
            _hp = player.CurrentHealth;
            _maxHp = player.MaxHealth;
            ((ShaderMaterial)GetNode<ColorRect>("Orb").Material).SetShaderParameter("health", (float)_hp / Mathf.Max(1, _maxHp));
            GetNode<Label>("Health").Text = $"{_hp}/{_maxHp}";
        }
        float charge = player.OverclockActive ? player.OverclockFraction : player.UltimateCharge;
        int active = (player.JumpCharge > 0 ? 1 : 0) | (player.IsGrinding ? 2 : 0)
            | (player.ActiveTrickKey > 0 ? 1 << (player.ActiveTrickKey + 1) : 0)
            | (player.OverclockActive ? 64 : 0);
        if (_pad == GameSettings.UsingPad && _loadout == player.Loadout && _charge == charge && _active == active &&
            _repeatSlot == player.RepeatSlot && _nextPower == player.NextRepeatPower) return;
        _pad = GameSettings.UsingPad;
        (_repeatSlot, _nextPower) = (player.RepeatSlot, player.NextRepeatPower);
        (_loadout, _charge, _active) = (player.Loadout, charge, active);
        QueueRedraw();
    }

    public override string _GetTooltip(Vector2 p)
    {
        if (p.X < 66) return "Hull health";
        if (p.Y >= 63) return _loadout?.Ultimate == null ? "Ultimate offline" : $"Ultimate   {_charge:0%}   /   Land tricks, hit enemies or grind";
        int i = (int)(p.X - 66) / 70;
        if (_loadout == null || i >= 7) return "";
        if (EquipmentArt.Slot(_loadout,i) is not { } item) return i == 6 ? "Ultimate offline" : "Empty trick slot";
        var settings = GetNode<GameState>("/root/GameState").Settings;
        string repeat = i == _repeatSlot ? $"\n{RepeatLabel} power. Switch tricks or wait to restore full power." : "";
        return $"{EquipmentArt.Keys[i]}   /   {item.ModuleType}{repeat}\n{GearItem.Describe(item)}\n[{settings.NameOf(10)}] Inventory";
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(30, 5, 529, 68), Ink);
        DrawCircle(new(32,38), 33, Ink);
        DrawArc(new(32,38), 29, 0, Mathf.Tau, 64, Gold, 2, true);
        if (_loadout == null) return;
        for (int i = 0; i < 7; i++)
        {
            var item = EquipmentArt.Slot(_loadout, i);
            var color = item == null ? new Color("73879c") : EquipmentArt.Accent(item.ModuleType);
            bool lit = (_active & (1 << i)) != 0 || i == 6 && _charge >= 1;
            int x = 67 + 70 * i;
            var rect = new Rect2(x, 7, 68, 55);
            DrawRect(rect, Ink.Lerp(color, lit ? .46f : .12f));
            DrawRect(rect, lit ? Colors.White : color.Darkened(.42f), false, lit ? 2 : 1);
            if (item != null) EquipmentArt.Glyph(this, new(x + 34, 34), item, 1.05f, lit);
            else DrawString(ThemeDB.FallbackFont,new(x+1,42),"+",HorizontalAlignment.Center,66,18,color);
            void Caption(string text, int y, Color tint, int size) =>
                DrawString(ThemeDB.FallbackFont, new(x+1,y), text, HorizontalAlignment.Center, 66, size, tint);
            Caption(EquipmentArt.Keys[i] + (item?.ModuleType == ModuleType.Grab ? "  HOLD" : ""), 19, color, 10);
            if (i == _repeatSlot && item?.Trick != null)
            {
                DrawRect(new Rect2(x+2,46,64,14), Ink);
                Caption(RepeatLabel, 57, Gold, 10);
            }
            else if (item?.Trick != null) EquipmentArt.Sockets(this,item.Trick,new(x+34,55));
            else Caption(item != null ? "Jump" : i == 6 ? "Offline" : "Empty", 57, color, 10);
        }
        if (_loadout.Ultimate == null) return;
        DrawRect(new Rect2(67,65,488,5), new Color("423443"));
        DrawRect(new Rect2(67,65,488 * _charge,5), (_active & 64) != 0 ? Colors.Cyan : Gold);
    }
}
