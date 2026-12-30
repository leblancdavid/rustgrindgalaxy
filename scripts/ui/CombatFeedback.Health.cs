using Godot;

public partial class CombatFeedback
{
    private float _reveal = -2;
    internal void IntroduceGuardian() => _reveal = _time;

    private void DrawHealth()
    {
        if (_settings.Contrast && _player.GetParent() is World world)
        {
            var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
            for (int i = Mathf.Max(0,world.SegmentIndex-1); i <= Mathf.Min(tiles.Count-1,world.SegmentIndex+1); i++)
                foreach (var node in tiles[i].GetChildren())
                    if (node is GrindRail rail && !rail.IsCollapsed)
                    {
                        var start = Project(rail.StartPoint,PlaceholderModels.RailDepth);
                        var end = Project(rail.EndPoint,PlaceholderModels.RailDepth);
                        DrawLine(start,end,Ink,6);
                        DrawLine(start,end,rail.Mineral is { } mineral ? GrindRail.Inlay(mineral) :
                            rail.IsWorn ? Colors.OrangeRed : Colors.Silver,3);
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
        string phase = !_boss.IsWarden ? "" : _boss.FinalPhase ? "   III" : _boss.Enraged ? "   II" : "   I";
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
        float elapsed = _time-_reveal;
        if (_boss.IsWarden && !_boss.PressWarning && elapsed<1.32f && !_boss.Enraged)
        {
            string identity = _boss.Sector switch
            {
                0 => "HYDRAULIC CRUSHER", 1 => "QUARTZ SHEARS", 2 => "SPORE REACTOR",
                3 => "SOLAR FURNACE", 4 => "ORBITAL FRAGMENTS", _ => "RUST MONARCH"
            };
            float fade = 1-Mathf.SmoothStep(.95f,1.32f,elapsed);
            float slide = _settings.ReducedMotion ? 0 : 1-Mathf.SmoothStep(0,.28f,elapsed);
            var start = origin+new Vector2(32-28*slide,16);
            GameUi.Slab(this,new(start,new(216,22)),Fade(GameUi.Ink,fade),6);
            GameUi.Slab(this,new(start,new(34,22)),Fade(GameUi.Rust,fade),6);
            Text($"{_boss.Sector+1:00}",start+new Vector2(8,16),14,Fade(Hot,fade));
            Text(identity,start+new Vector2(42,16),13,Fade(GameUi.Amber,fade));
        }
        if (!_boss.PressWarning || !_boss.Engaged || _player.IsDead) return;
        foreach (var zone in _boss.StrikeZones)
        {
            // With a pitched perspective lens the top of the strike projects wider.
            var topLeft = Project(zone.Position,0);
            var topRight = Project(new(zone.End.X,zone.Position.Y),0);
            var bottomRight = Project(zone.End,0);
            var bottomLeft = Project(new(zone.Position.X,zone.End.Y),0);
            DrawColoredPolygon([topLeft,topRight,bottomRight,bottomLeft],
                Fade(Colors.OrangeRed,_settings.ReducedFlash ? .16f : .14f + .18f*_boss.PressProgress));
            DrawPolyline([topLeft,topRight,bottomRight,bottomLeft,topLeft],Gold,2);
            float inset = Mathf.Clamp((85-topLeft.Y)/(bottomLeft.Y-topLeft.Y),0,1);
            var edge = topLeft.Lerp(bottomLeft,inset);
            DrawLine(edge,edge.Lerp(topRight.Lerp(bottomRight,inset),_boss.PressProgress),Colors.White,4);
        }
        GameUi.Slab(this,new(origin.X+68,origin.Y+20,144,23),GameUi.Ink,5);
        DrawString(GameUi.Italic,origin+new Vector2(68,36),_boss.PressAdvice,HorizontalAlignment.Center,144,14,GameUi.Amber);
    }

    private void DrawChill(EnemyBase enemy, Vector2 at) =>
        Text($"CHILL {Mathf.Ceil(enemy.SlowRemaining*10)/10:0.0}s",at,12,GameUi.Cyan);
}
