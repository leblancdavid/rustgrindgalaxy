using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly List<(Control Label, float Until, ModuleRarity Quality)> _drops = new();

    internal void ShowDrop(ModuleInstance item) =>
        ShowDrop(item.Trick == null ? item.ModuleType.ToString() : EquipmentArt.Name(item),new(item),
            item.CategoryMinerals,(c,center) => EquipmentArt.Glyph(c,center,item,22));

    internal void ShowDrop(SubmoduleItem part) =>
        ShowDrop(part.Active.Name,new(part),[part.Mineral],
            (c,center) => EquipmentArt.DrawPart(c,center,part.Active,22));

    private void ShowDrop(string name, EquipmentArt.LevelBadge badge, IReadOnlyList<MineralType> minerals,
        System.Action<Control,Vector2> drawIcon)
    {
        var quality = badge.Quality;
        var font = GameUi.Italic;
        var tint = minerals.Count == 1 ? EquipmentArt.Mineral(minerals[0]) : GameUi.Paper;
        var sounds = GetNode<GameState>("/root/GameState").Sounds;
        sounds.Play(GameAudio.Cue.Salvage,pitch:.82f+.09f*(int)quality);
        if (quality>=ModuleRarity.Legendary)
        {
            name = $"{quality}   /   {name}";
            tint = EquipmentArt.QualityColor(quality);
            sounds.Play(GameAudio.Cue.Quartz,pitch:quality==ModuleRarity.Unique ? 1.36f : 1.13f);
        }
        float width = 73 + font.GetStringSize(name,fontSize:16).X;
        var label = new Control {
            Name = "DropLabel", Size = new(Mathf.Ceil(width),26), MouseFilter = Control.MouseFilterEnum.Ignore,
            AccessibilityName = $"{name} · {string.Join(", ",minerals)} · {quality}" +
                (badge.Level.HasValue ? $", level {badge.Level}" : "")
        };
        label.Draw += () =>
        {
            GameUi.Slab(label,new(0,0,width,26),new Color("091122f5"),6);
            GameUi.Slab(label,new(0,0,8,26),tint,5);
            if (quality>=ModuleRarity.Legendary)
            {
                float fraction = _settings.ReducedMotion ? 1 : Mathf.SmoothStep(0,.38f,(float)label.GetMeta("age",0f));
                label.DrawLine(new(6,25),new(6+(width-12)*fraction,25),new Color(tint,_settings.ReducedFlash ? .5f : 1),2);
            }
            drawIcon(label,new(22,13));
            label.DrawString(font,new(37,19),name,HorizontalAlignment.Left,-1,16,GameUi.Cream);
            badge.Draw(label,new(width-17,13));
        };
        AddChild(label,true);
        _drops.Add((label,_time+2.4f,quality));
    }

    private void PositionDrops()
    {
        if (_drops.Count == 0) return;
        var size = GetViewportRect().Size;
        var rider = Project(RiderPosition);
        // Leave room for the 3D pickup above the pack. At the top of a jump,
        // move the stack beside the rider, clear of the objective and action bar.
        float top = rider.Y - 117 - 29*_drops.Count;
        // The shuttle collects the case directly over the pack at extraction.
        bool beside = top < 84 || _player.GetParent() is World world && world.IsMissionComplete();
        if (beside) top = Mathf.Max(84,rider.Y-65);
        bool crossing = _player.GetParent() is World ride && !ride.IsMissionComplete() &&
            ride.ActiveLevel.TileGenerator.ActiveTiles[ride.SegmentIndex].IsRailCourse;
        // Reserve the left column between the cast captions and style awards,
        // including when several awards arrive on the same catch.
        float scale = 1;
        if (crossing)
        {
            float first = GetParent<Hud>().CastCaptionTop+20*_captions.Count+6;
            float bottom = Hud.StyleTop-6;
            scale = Mathf.Min(1,(bottom-first)/(29*_drops.Count));
            foreach (var drop in _drops)
                scale = Mathf.Min(scale,Mathf.Max(140,rider.X-108)/drop.Label.Size.X);
            top = bottom-29*_drops.Count*scale;
        }
        top = Mathf.Min(top,size.Y-101-29*_drops.Count);
        for (int i = _drops.Count-1; i >= 0; i--)
        {
            var (label,until,quality) = _drops[i];
            float age = 2.4f-(until-_time);
            float width = 1;
            if (!_settings.ReducedMotion && age<.45f)
            {
                width = .86f+.14f*Mathf.SmoothStep(0,.09f+.04f*(int)quality,age);
                if (quality>=ModuleRarity.Legendary) { label.SetMeta("age",age); label.QueueRedraw(); }
            }
            label.Scale = new Vector2(width,1)*scale;
            if (_time >= until || _player.IsDead)
            {
                label.QueueFree();
                _drops.RemoveAt(i);
                continue;
            }
            float x = rider.X-label.Size.X/2;
            if (beside) x = rider.X < size.X/2 ? rider.X+62 : rider.X-62-label.Size.X;
            if (crossing) x = 16;
            label.Position = new Vector2(Mathf.Clamp(x,10,size.X-label.Size.X-10),top+29*scale*i).Round();
            label.Modulate = Fade(Colors.White,(until-_time)*4);
        }
    }
}
