using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly List<(Control Label, float Until)> _drops = new();

    internal void ShowDrop(string name, ModuleRarity quality, IReadOnlyList<MineralType> minerals)
    {
        var font = GameUi.Italic;
        var tint = minerals.Count == 1 ? EquipmentArt.Mineral(minerals[0]) : GameUi.Paper;
        float width = 48 + 23*minerals.Count + font.GetStringSize(name,fontSize:16).X;
        var label = new Control {
            Name = "DropLabel", Size = new(Mathf.Ceil(width),26), MouseFilter = Control.MouseFilterEnum.Ignore,
            AccessibilityName = $"{name} · {string.Join(", ",minerals)} · {quality}"
        };
        label.Draw += () =>
        {
            GameUi.Slab(label,new(0,0,width,26),new Color("091122f5"),6);
            GameUi.Slab(label,new(0,0,8,26),tint,5);
            float x = 12;
            foreach (var mineral in minerals)
            {
                EquipmentArt.Symbol(label,mineral.ToString(),new(x+9,13),20);
                x += 23;
            }
            label.DrawString(font,new(x,19),name,HorizontalAlignment.Left,-1,16,GameUi.Cream);
            EquipmentArt.QualityBolt(label,quality,new(width-17,13));
        };
        AddChild(label,true);
        _drops.Add((label,_time+2.4f));
    }

    private void PositionDrops()
    {
        if (_drops.Count == 0) return;
        var size = GetViewportRect().Size;
        var rider = Project(RiderPosition);
        // Leave room for the 3D pickup above the pack. At the top of a jump,
        // move the stack beside the rider, clear of the objective and action bar.
        float top = rider.Y - 117 - 29*_drops.Count;
        bool beside = top < 84;
        if (beside) top = Mathf.Max(84,rider.Y-65);
        top = Mathf.Min(top,size.Y-101-29*_drops.Count);
        for (int i = _drops.Count-1; i >= 0; i--)
        {
            var (label,until) = _drops[i];
            if (_time >= until || _player.IsDead)
            {
                label.QueueFree();
                _drops.RemoveAt(i);
                continue;
            }
            float x = rider.X-label.Size.X/2;
            if (beside) x = rider.X < size.X/2 ? rider.X+62 : rider.X-62-label.Size.X;
            label.Position = new Vector2(Mathf.Clamp(x,10,size.X-label.Size.X-10),top+29*i).Round();
            label.Modulate = Fade(Colors.White,(until-_time)*4);
        }
    }
}
