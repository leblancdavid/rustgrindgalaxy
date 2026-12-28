using Godot;

public partial class CombatFeedback
{
    private void DrawHealth()
    {
        if (_settings.Contrast && _player.GetParent() is World world)
        {
            var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
            for (int i = Mathf.Max(0,world.SegmentIndex-1); i <= Mathf.Min(tiles.Count-1,world.SegmentIndex+1); i++)
                foreach (var node in tiles[i].GetChildren())
                    if (node is GrindRail rail && !rail.IsCollapsed)
                    {
                        var start = Project(rail.StartPoint);
                        var end = Project(rail.EndPoint);
                        DrawLine(start,end,Ink,6);
                        DrawLine(start,end,rail.IsWorn ? Colors.OrangeRed : Colors.Yellow,3);
                    }
        }
        foreach (var (enemy, until) in _bars)
        {
            if (!IsInstanceValid(enemy) || enemy.CurrentHealth <= 0) continue;
            float size = enemy is BiomeMob mob ? mob.Species.Size : 1;
            float width = Mathf.Round(36 * size);
            var at = Project(enemy.GlobalPosition) + new Vector2(-width / 2, enemy is RaiderEnemy ? -53 : -32 * size);
            float alpha = Mathf.Min(1,(until-_time)*4);
            DrawRect(new(at, new(width,6)),Fade(Ink,alpha));
            DrawRect(new(at+Vector2.One,new((width-2)*enemy.CurrentHealth/enemy.MaxHealth,4)),Fade(Colors.Salmon,alpha));
            string status = enemy.Judgment > 0 ? "MARK" : enemy.Infected > 0 ? "SPORE" :
                enemy.AcidTicks > 0 ? "ACID" : enemy.LockRemaining > 0 ? "LOCK" : enemy.WeaknessRemaining > 0 ? "WEAK" : "";
            bool chilled = enemy.SlowRemaining > 0;
            if (chilled) DrawChill(enemy,at+new Vector2(width/2-30,-3));
            if (status != "") Text(status,at+new Vector2(chilled ? width/2+34 : 0,-3),10,Fade(Hot,alpha));
        }
        if (!IsInstanceValid(_boss) || !_boss.ShowArena) return;
        var origin = new Vector2(GetViewportRect().Size.X/2-140,34);
        string name = _boss.IsWarden ? Campaign.Guardians[_boss.Sector] : "Sentinel";
        string phase = !_boss.IsWarden ? "" : _boss.IsCrown && _boss.CurrentHealth*3 < _boss.MaxHealth
            ? "   III" : _boss.Enraged ? "   II" : "   I";
        var tint = _boss.Enraged ? Colors.Salmon : Gold;
        GameUi.Slab(this,new(origin-new Vector2(11,22),new(302,35)),new Color(GameUi.Ink,.95f),7);
        GameUi.Slab(this,new(origin-new Vector2(14,22),new(11,35)),GameUi.Rust,7);
        Text($"{name}{phase}",origin-Vector2.Down*6,14,Hot);
        string hp = $"{_boss.CurrentHealth} / {_boss.MaxHealth}";
        Text(hp,origin+new Vector2(280-GameUi.Italic.GetStringSize(hp,fontSize:13).X,-6),13,tint);
        DrawRect(new(origin,new(280,8)),new Color("432739"));
        DrawRect(new(origin,new(280f*_boss.CurrentHealth/_boss.MaxHealth,8)),tint);
        DrawRect(new(origin,new(280f*_boss.CurrentHealth/_boss.MaxHealth,2)),tint.Lightened(.47f));
        void Threshold(float x) => DrawLine(origin+Vector2.Right*x,origin+new Vector2(x,8),Ink,2);
        if (_boss.IsWarden) Threshold(140);
        if (_boss.IsCrown) Threshold(280f/3);
        if (_boss.SlowRemaining > 0) DrawChill(_boss,origin+new Vector2(134,-6));
        if (!_boss.PressWarning || !_boss.Engaged || _player.IsDead) return;
        foreach (var zone in _boss.StrikeZones)
        {
            var start = Project(zone.Position);
            var rect = new Rect2(start,Project(zone.End)-start);
            DrawRect(rect,Fade(Colors.OrangeRed,_settings.ReducedFlash ? .16f : .14f + .18f*_boss.PressProgress));
            DrawRect(rect,Gold,false,2);
            var edge = new Vector2(start.X,Mathf.Max(85,start.Y));
            DrawLine(edge,edge+Vector2.Right*rect.Size.X*_boss.PressProgress,Colors.White,4);
        }
        GameUi.Slab(this,new(origin.X+68,origin.Y+20,144,23),GameUi.Ink,5);
        DrawString(GameUi.Italic,origin+new Vector2(68,36),_boss.PressAdvice,HorizontalAlignment.Center,144,14,GameUi.Amber);
    }

    private void DrawChill(EnemyBase enemy, Vector2 at) =>
        Text($"CHILL {Mathf.Ceil(enemy.SlowRemaining*10)/10:0.0}s",at,12,GameUi.Cyan);
}
