using Godot;
using System;
using System.Linq;
using System.Text;

// Snapshot the paused rider, or use the mission's player scene with the terminal loadout.
public partial class CharacterSheet : Control
{
    private readonly RichTextLabel _left = new() { BbcodeEnabled = true };
    private readonly RichTextLabel _right = new() { BbcodeEnabled = true };
    private readonly string[] _pages = new string[6];
    private readonly Button[] _tabs = new Button[6];
    private const string Gold = "ffd28a", Mint = "80e6bc", Muted = "a2b7ce";
    private static string Paint(string text, string color = Gold) => $"[color=#{color}]{text}[/color]";
    private static string Bonus(float value, string unit = "%") => $"{value * 100:+0.##;-0.##;0}{unit}";

    public void Open(PlayerController live, PlayerLoadout loadout, GameData data, Action inventory, Action close)
    {
        Size = new(960,540);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        var player = live ?? GD.Load<PackedScene>("res://scenes/player/Player.tscn").Instantiate<PlayerController>();
        try
        {
            if (live == null) player.ConfigureRider(loadout, data);
            Snapshot(player, data, live != null);
        }
        finally { if (live == null) player.Free(); }

        Button Add(string text, int x, int y, int width, Action action)
        {
            var b = new Button { Text = text, Position = new(x,y), Size = new(width,34) };
            AddChild(b);
            b.Pressed += action;
            return b;
        }
        AddChild(new Label { Text = live == null ? "CHARACTER   /   TERMINAL" : "CHARACTER   /   PAUSED", Position = new(20,19), Modulate = new Color(Gold) });
        var settings = GetNode<GameState>("/root/GameState").Settings;
        Add($"Inventory [{settings.NameOf(10)}]", 612, 12, 166, inventory);
        Add($"Close [{settings.NameOf(11)}]", 786, 12, 154, close);
        var labels = new[] { "Overview", "Offense", "Defense", "Movement", "Utility", "Properties" };
        for (int i = 0; i < labels.Length; i++)
        {
            int page = i;
            _tabs[i] = Add(labels[i], 20+i*155, 58, 145, () => Choose(page));
        }
        void Panel(RichTextLabel label, int x, int width)
        {
            AddChild(new ColorRect { Color = new("131e2d"), Position = new(x,104), Size = new(width,416) });
            label.Position = new(x+14,116);
            label.Size = new(width-24,392);
            label.FocusMode = FocusModeEnum.All;
            label.AddThemeConstantOverride("line_separation", 3);
            label.AddThemeFontSizeOverride("normal_font_size",15);
            AddChild(label);
        }
        Panel(_left,20,368);
        Panel(_right,400,540);
        Choose(0);
        _tabs[0].GrabFocus();
    }

    private void Choose(int page)
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].ToggleMode = true;
            _tabs[i].ButtonPressed = i == page;
            _tabs[i].Modulate = i == page ? new Color(Gold) : Colors.White;
        }
        _right.Text = _pages[page];
        _right.ScrollToLine(0);
    }

    private void Snapshot(PlayerController p, GameData data, bool live)
    {
        var s = p.Stats;
        var gear = p.Loadout;
        var body = new StringBuilder();
        void Row(string name, string value) => body.AppendLine($"{Paint(name, Muted)}   {value}");
        body.AppendLine(Paint($"POWER {Campaign.Rating(data,gear)}   /   HULL {data.HullLevel}   /   OLLIE {data.OllieLevel}"));
        Row("Life", $"{p.Life:0.##} / {p.Capacity:0.##} HP");
        Row("Barrier", $"{p.Barrier:0.##} HP");
        Row("Critical hit", $"{s["critical_chance"]:0.#%}   ×{1.5f+s["critical_damage"]:0.##}");
        Row("Dodge", $"{s["dodge"]:0.#%}");
        Row("Hit immunity", $"{p.RecoveryProtection:0.##} s");
        Row("Aim range", $"{s.TargetRange:0.#} px");
        Row("Ground speed", $"{p.GroundSpeed:0.#} px/s");
        Row("Rail limit", $"{p.RailSpeedLimit:0.#} px/s");
        Row("Full jump", $"{p.LaunchSpeed:0.#} px/s");
        Row("Landing tolerance", $"±{p.LandingDegrees:0.#}°");
        Row("Combo window", $"{s.ComboSeconds:0.##} s");
        Row("Pre-jump buffer", $"{s.BufferSeconds*1000:0} ms");
        if (live)
        {
            Row("Speed now", $"{p.Velocity.Length():0.#} px/s");
            Row("Ultimate", p.OverclockActive ? $"{p.OverclockFraction:0%} remaining" : $"{p.UltimateCharge:0%} charged");
        }
        _left.Text = body.ToString().TrimEnd();
        body.Clear();
        body.AppendLine(Paint("EQUIPPED   /   POWER   /   TIME"));
        for (int i = 1; i < EquipmentArt.Keys.Length; i++)
        {
            var m = EquipmentArt.Slot(gear,i);
            if (m?.Trick is not { } trick) continue;
            string name = $"[{EquipmentArt.Keys[i]}]  {EquipmentArt.Name(m)}";
            body.AppendLine($"{Paint(name, EquipmentArt.Accent(m.ModuleType).ToHtml(false))}    {trick.Rating(m.ModuleType):0.#}    {trick.Duration(m.ModuleType,s["trick_speed"]):0.00}s" +
                (m.ModuleType == ModuleType.Grab ? " + hold" : ""));
        }
        body.AppendLine(Paint("DAMAGE   /   INCLUDING ALL DAMAGE"));
        foreach (var mineral in Enum.GetValues<MineralType>())
            body.AppendLine($"{Paint(mineral.ToString(), EquipmentArt.Mineral(mineral).ToHtml(false))}   {Bonus(s.DamageBonus(mineral))}");
        body.Append(Paint("Totals exclude temporary and conditional effects.", Muted));
        _pages[0] = body.ToString();
        foreach (var role in Enum.GetValues<SubmoduleRole>())
        {
            body.Clear();
            body.AppendLine(Paint($"{role.ToString().ToUpperInvariant()}   /   EQUIPPED PASSIVES"));
            if (role == SubmoduleRole.Defense)
            {
                body.AppendLine("Passive reduction • contact / projectile, above half HP");
                foreach (string mode in new[] { "Ground", "Air", "Rail" })
                    body.AppendLine($"{mode}   {s.Reduction(mode=="Rail",mode=="Air",false,true,false):0.#%} / {s.Reduction(mode=="Rail",mode=="Air",true,false,false):0.#%}");
            }
            foreach (var stat in SubmoduleCatalog.Passives.Where(a => a.Role == role).OrderByDescending(a => Math.Abs(s[a.Id])))
            {
                string unit = stat.Unit == BonusUnit.Percent ? "%" : " pp";
                float total = s[stat.Id], cap = RiderStats.Limit(stat.Id);
                string value = Paint(Bonus(total,unit), total == 0 ? Muted : Mint);
                body.AppendLine($"\n{stat.Stat}   {value}   " + Paint($"limit {cap*100:0}{unit}", Muted));
                foreach (var source in s.Sources(stat.Id))
                    body.AppendLine(Paint($"  {EquipmentArt.Name(source.Host)} · {source.Item.Active.Name}   {source.Percent:+0.##;-0.##}{unit}", EquipmentArt.Mineral(source.Item.Mineral).ToHtml(false)));
                if (Math.Abs(s.Raw(stat.Id)) > cap) body.AppendLine(Paint($"  Capped from {Bonus(s.Raw(stat.Id),unit)}"));
            }
            _pages[(int)role+1] = body.ToString();
        }
        body.Clear();
        if (live)
        {
            body.AppendLine(Paint("ACTIVE EFFECTS   /   PAUSED"));
            foreach (var effect in p.CurrentEffects().DefaultIfEmpty("No active submodule effects"))
                body.AppendLine(effect);
            body.AppendLine();
        }
        body.AppendLine(Paint("INTRINSIC PROPERTIES   /   EQUIPPED"));
        foreach (var m in gear.GetAllModules().Where(m => m.Properties.Count > 0))
        {
            body.AppendLine("\n" + Paint(m.DisplayName, EquipmentArt.Accent(m.ModuleType).ToHtml(false)));
            foreach (var roll in m.Properties)
            {
                var def = ModulePropertyCatalog.GetDefinition(roll.PropertyId);
                body.AppendLine($"{def.DisplayName}   ×{roll.BaseRollValue + .05f * roll.RefinementLevel:0.##}");
                body.AppendLine(Paint(def.Description, Muted));
            }
        }
        _pages[5] = body.ToString();
    }
}
