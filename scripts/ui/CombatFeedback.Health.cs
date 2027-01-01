using Godot;

public partial class CombatFeedback
{
    private float _reveal = -2;
    internal void IntroduceGuardian() => _reveal = _time;

    private void DrawHealth(Rect2 rider,Rect2 meter)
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
            string status = enemy.Judgment > 0 ? "MARK" : enemy.Infected > 0 ? "SPORE" :
                enemy.AcidTicks > 0 ? "ACID" : enemy.LockRemaining > 0 ? "LOCK" : enemy.WeaknessRemaining > 0 ? "WEAK" : "";
            bool chilled = enemy.SlowRemaining > 0;
            float top = chilled || status.Length>0 ? 17 : 2;
            float start = chilled ? Mathf.Min(at.X,at.X+width/2-32) : at.X;
            float end = Mathf.Max(at.X+width,(chilled ? at.X+width/2+34 : at.X)+(status.Length>0 ? 45 : 0));
            var bounds = new Rect2(start,at.Y-top,end-start,top+8);
            // A patrol can pass directly behind Ren. Resume its bar in place
            // once clear, so it never appears to belong to a different enemy.
            if (bounds.Intersects(rider) || bounds.Intersects(meter)) continue;
            _reserved.Add(bounds);
            float alpha = Mathf.Min(1,(until-_time)*4);
            DrawRect(new(at, new(width,6)),Fade(Ink,alpha));
            DrawRect(new(at+Vector2.One,new((width-2)*enemy.CurrentHealth/enemy.MaxHealth,4)),Fade(Colors.Salmon,alpha));
            if (chilled) DrawChill(enemy,at+new Vector2(width/2-30,-3));
            if (status != "") Text(status,at+new Vector2(chilled ? width/2+34 : 0,-3),10,Fade(Hot,alpha));
        }
        if (!IsInstanceValid(_boss) || !_boss.ShowArena) return;
        var origin = new Vector2(GetViewportRect().Size.X/2-140,34);
        string name = _boss.IsWarden ? Campaign.Guardians[_boss.Sector] : "Sentinel";
        string phase = !_boss.IsWarden ? "" : _boss.FinalPhase ? "   III" : _boss.Enraged ? "   II" : "   I";
        var tint = _boss.Enraged ? Colors.Salmon : Gold;
        Text($"{name}{phase}",origin-Vector2.Down*6,14,Hot);
        string hp = $"{_boss.CurrentHealth} / {_boss.MaxHealth}";
        Text(hp,origin+new Vector2(280-GameUi.Italic.GetStringSize(hp,fontSize:13).X,-6),13,tint);
        DrawRect(new(origin-Vector2.One,new(282,10)),Ink);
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
            Text($"{_boss.Sector+1:00}",start+new Vector2(8,16),14,Fade(GameUi.Warning,fade));
            DrawLine(start+new Vector2(34,4),start+new Vector2(29,18),Fade(GameUi.Rust,fade),2,true);
            Text(identity,start+new Vector2(42,16),13,Fade(GameUi.Amber,fade));
        }
        if (!_boss.PressWarning || !_boss.Engaged || _player.IsDead) return;
        foreach (var zone in _boss.StrikeZones)
            WarnStrike(zone,_boss.StrikePattern,_boss.PressProgress);
        var cue = StrikeTint(_boss.StrikePattern);
        float span = GameUi.Italic.GetStringSize(_boss.PressAdvice,fontSize:15).X*.5f;
        Text(_boss.PressAdvice,origin+new Vector2(140-span,29),15,cue);
        for (int s=-1;s<=1;s+=2)
        {
            var p = origin+new Vector2(140+s*(span+10),23);
            DrawPolyline([p+new Vector2(s*5,-5),p,p+new Vector2(s*5,5)],cue,2.5f,true);
        }
    }

    private void DrawChill(EnemyBase enemy, Vector2 at) =>
        Text($"CHILL {Mathf.Ceil(enemy.SlowRemaining*10)/10:0.0}s",at,12,GameUi.Cyan);
}
