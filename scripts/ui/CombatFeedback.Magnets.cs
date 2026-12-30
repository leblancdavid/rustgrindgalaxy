using Godot;

public partial class CombatFeedback
{
    private static readonly Color Magnet = GrindRail.StickyTint;
    private static readonly Color LandingCue = new("60caff");
    private Vector2 RailPoint(Vector2 point) => Plane(MissionView3D.Point(point,PlaceholderModels.RailDepth));

    private void ThrowSparks(Vector2 contact)
    {
        if (_settings.ReducedMotion || !_player.UseSparkFx) return;
        var at = RailPoint(contact);
        for (int i=0;i<18;i++)
        {
            var axis = Vector2.FromAngle(i*2.4f);
            var kick = axis*(PlayerController.SparkRadius*(2.7f+.41f*(i%4)))+Vector2.Up*85;
            _trail.Add((at,kick,_time,.27f+.015f*(i%5),Chip.Filing,i%3==0 ? Gold : Ember,0));
        }
    }

    private void DrawMineralEffects()
    {
        if (_player.IsDead || !_rider.Frame.Visible) return;
        float alpha = _settings.ReducedFlash ? .42f : .91f;
        foreach (var wave in _player.FrostWaves)
        {
            var front = wave.From+wave.Axis*wave.Distance;
            var color = Fade(GrindRail.Inlay(MineralType.Azure),alpha);
            Crescent(front,wave.Axis,0,PlayerController.FrostWidth,3.7f,color);
            if (_settings.ReducedMotion) continue;
            Crescent(front,wave.Axis,-8,PlayerController.FrostWidth*.75f,1.5f,Fade(Hot,alpha));
            for (int i=-2;i<=2;i++)
                Glint(front+wave.Axis.Orthogonal()*(i*18)-wave.Axis*(4*i*i+9),4,color);
        }
        if (_settings.ReducedMotion || !_player.UseSparkFx || _player.ActiveRail is not { Mineral: { } mineral } rail) return;
        var foot = Plane(_rider.GrindContact);
        var tint = GrindRail.Inlay(mineral);
        if (mineral==MineralType.Solar)
        {
            var axis = _player.Velocity.Normalized();
            for (int i=0;i<3;i++)
            {
                var end = foot+Vector2.Up*(4+i*6)-axis*(4+Mathf.PosMod(_time*211+i*11,34));
                Filament(end-axis*(41-i*7),end,1.25f,Fade(tint,alpha));
            }
        }
        else if (mineral==MineralType.Verdant && !rail.Spent && _player.Life<_player.Capacity)
        {
            for (int i=0;i<3;i++)
            {
                float t = Mathf.PosMod(rail.ChargeFraction+i/3f,1);
                var center = foot+new Vector2((i-1)*21,-4-39*t);
                var color = Fade(tint,alpha*Mathf.Sin(t*Mathf.Pi));
                Beam(center-Vector2.Right*4,center+Vector2.Right*4,color,2);
                Beam(center-Vector2.Up*4,center+Vector2.Up*4,color,2);
            }
        }
    }

    private void MagneticBurst(Vector2 contact)
    {
        if (_settings.ReducedMotion || !_player.UseSparkFx) return;
        var at = RailPoint(contact);
        for (int i=0;i<10;i++)
        {
            var kick = Vector2.FromAngle(-.18f-.3f*i)*(105+31*(i%4));
            _trail.Add((at,kick,_time,.14f+.016f*(i%5),Chip.Arc,i%3==0 ? Hot : Magnet,0));
        }
    }

    private void DrawMagnetism(CombatLighting lights)
    {
        if (_player.IsDead || _player.IsRecovering || !_rider.Frame.Visible) return;
        var rail = _player.ActiveRail;
        bool still = _settings.ReducedMotion || _settings.ReducedFlash;
        float alpha = _settings.ReducedFlash ? .42f : .9f;
        if (rail is { IsSticky:true } && _player.UseSparkFx)
        {
            var foot = Plane(_rider.GrindContact);
            float progress = rail.GetProgressAtPoint(_player.RailPivot);
            for (int side=-1;side<=1;side+=2)
            {
                var end = Plane(BoardPose*new Vector3(15*side,1,0));
                var anchor = RailPoint(rail.GetPointAtProgress(progress+side*26/rail.Length));
                Lightning(end,anchor,.69f,Fade(Magnet,alpha),Fade(Hot,alpha));
            }
            if (!still)
            {
                // Walk the real chain so the current rounds banks in either direction.
                bool forward = _player.Velocity.Dot(rail.Tangent)>0;
                var span = rail;
                float ahead = Mathf.PosMod(_time*248,116) + (forward ? progress : 1-progress)*rail.Length;
                while (span!=null && ahead>span.Length)
                {
                    ahead -= span.Length;
                    span = forward ? span.NextRail : span.PrevRail;
                }
                if (span is { IsSticky:true })
                {
                    float t = forward ? ahead/span.Length : 1-ahead/span.Length;
                    var head = RailPoint(span.GetPointAtProgress(t));
                    var tail = RailPoint(span.GetPointAtProgress(t+(forward ? -23 : 23)/span.Length));
                    Filament(tail,head,2.8f,Magnet);
                    Glint(head,6,Hot,tail.AngleToPoint(head));
                }
                if (_player.GrindEntry<.85f) Stamp(Brush.Halo,foot,new(22,13),Fade(Magnet,.65f*(1-_player.GrindEntry)));
            }
        }
        if (!_settings.Hints) return;
        var target = _player.TransferAhead && _player.RailRemaining<=RailCourse.ChargeDistance
            ? rail.Target(_player.JumpCharge) : (_player.GetParent() as World)?.TransferTarget;
        if (target==null || target.IsCollapsed) return;
        var start = RailPoint(target.StartPoint);
        var finish = RailPoint(target.EndPoint);
        var tint = target.Upper ? GameUi.Amber : LandingCue;
        var axis = start.DirectionTo(finish);
        var normal = axis.Orthogonal();
        float lift = still ? 0 : Mathf.Sin(_time*7)*2;
        Glow(start,finish,normal*9,Fade(tint,.54f*alpha));
        Filament(start,finish,2.1f,Fade(tint,alpha));
        for (int i=0;i<2;i++)
        {
            var tip = start+axis*14+normal*(7+i*7+lift);
            Strip(tip-axis*7+normal*4,tip,normal*1.4f,normal*1.4f,Fade(tint,alpha),Fade(tint,alpha));
            Strip(tip,tip+axis*7+normal*4,normal*1.4f,normal*1.4f,Fade(tint,alpha),Fade(tint,alpha));
        }
        if (!_settings.ReducedFlash) lights.Offer(MissionView3D.Point(target.StartPoint,4),tint,75,3.8f);
    }
}
