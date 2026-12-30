using Godot;

// Screen space keeps the needle legible against rail lighting, shields and scenery.
internal static class GrindMeter
{
    private static readonly Color Sticky = GrindRail.StickyTint.Lightened(.22f);

    internal static void Draw(CanvasItem canvas, Camera3D camera, PlayerController player, Vector2 rider, GameSettings settings)
    {
        if ((!player.IsGrinding && !player.IsManual) || player.IsDead) return;
        var view = canvas.GetViewportRect().Size;
        var p = camera.UnprojectPosition(new Vector3(rider.X,-rider.Y,6));
        p.X = Mathf.Clamp(p.X,87,view.X-87);
        p.Y = Mathf.Clamp(p.Y-82,90,view.Y-130);
        p = p.Round();
        var offset = Mathf.Clamp(player.GrindBalance,-1,1);
        var ink = GameUi.Ink;
        var warning = GameUi.Warning;
        if (player.StickyGrind || player.CourseLine>0)
        {
            if (player.TransferAhead && settings.Hints)
            {
                DrawTakeoff(canvas,p+Vector2.Up*14,player);
                return;
            }
            GameUi.Slab(canvas,new(p+new Vector2(-56,-11),112,22),ink,6);
            if (!player.StickyGrind)
            {
                canvas.DrawString(GameUi.Italic,p+new Vector2(-56,5),"BREAKAWAY",HorizontalAlignment.Center,112,13,warning);
                return;
            }
            // Draw a pair of linked loops even when the font lacks an infinity glyph.
            canvas.DrawCircle(p+Vector2.Left*37,5,Sticky,false,2,true);
            canvas.DrawCircle(p+Vector2.Left*27,5,Sticky,false,2,true);
            canvas.DrawString(GameUi.Italic,p+new Vector2(-20,5),"STICKY",HorizontalAlignment.Center,66,13,Sticky);
            return;
        }
        if (player.IsManual)
        {
            GameUi.Slab(canvas,new(p+new Vector2(-39,10),78,18),ink,4);
            canvas.DrawString(GameUi.Italic,p+new Vector2(-39,23),"MANUAL",HorizontalAlignment.Center,78,12,GameUi.Mint);
        }
        else if (player.ActiveRail is { Mineral: { } mineral } rail)
        {
            var tint = GrindRail.Inlay(mineral).Lightened(.22f);
            string label = mineral switch
            {
                MineralType.Cinder => "FIRE SPARKS",
                MineralType.Azure => "FROST WAVE",
                MineralType.Solar => "SPEED BOOST",
                MineralType.Verdant => rail.Spent ? "SPENT" : player.Life>=player.Capacity ? "FULL HULL" : "REPAIR",
                _ => player.PrismReady ? "SHIELDED" : rail.Spent ? "SPENT" : "CHARGING"
            };
            GameUi.Slab(canvas,new(p+new Vector2(-56,10),112,21),ink,5);
            canvas.DrawString(GameUi.Italic,p+new Vector2(-56,24),label,HorizontalAlignment.Center,112,12,tint);
            if (rail.ChargeFraction>0)
                canvas.DrawRect(new(p.X-48,p.Y+28,96*rail.ChargeFraction,2),tint);
        }
        Vector2[] rim = [p+new Vector2(-81,0),p+new Vector2(-72,-10),p+new Vector2(72,-10),
            p+new Vector2(81,0),p+new Vector2(72,10),p+new Vector2(-72,10),p+new Vector2(-81,0)];
        canvas.DrawColoredPolygon(rim,ink);
        canvas.DrawPolyline(rim,Mathf.Abs(offset) >= .8f ? warning : new Color("92abb2"),1.5f,true);

        // The middle half is also the Radiant Edge activation window.
        for (int i=-10;i<10;i++)
        {
            float d = Mathf.Abs(i+.5f);
            Color c = d < 5 ? GameUi.Mint : d < 8 ? GameUi.Amber : warning;
            int h = d < 5 ? 5 : d < 8 ? 7 : 10;
            canvas.DrawRect(new Rect2(p+new Vector2(i*7+.5f,-h*.5f),new(6,h)),c);
        }
        canvas.DrawLine(p+Vector2.Up*7,p+Vector2.Down*7,GameUi.Mint,2);
        for (int side=-1;side<=1;side+=2)
        {
            var mark = p+Vector2.Right*side*35;
            canvas.DrawPolyline([mark+new Vector2(-5*side,-7),mark+Vector2.Up*7,
                mark+Vector2.Down*7,mark+new Vector2(-5*side,7)],GameUi.Mint,1.5f);
        }
        var needle = p + Vector2.Right*(70*offset);
        canvas.DrawLine(needle+Vector2.Up*10,needle+Vector2.Down*10,ink,7);
        canvas.DrawLine(needle+Vector2.Up*10,needle+Vector2.Down*10,Colors.White,3);
        canvas.DrawColoredPolygon([needle+new Vector2(-6,-15),needle+new Vector2(6,-15),needle+Vector2.Up*7],Colors.White);
        if (Mathf.Abs(offset) < .25f) return;
        // Input adds to the signed drift, independent of travel direction.
        int direction = offset > 0 ? -1 : 1;
        string key = settings.NameOf(direction < 0 ? 0 : 1);
        var color = Mathf.Abs(offset) >= .8f ? warning : GameUi.Amber;
        float width = GameUi.Italic.GetStringSize(key,fontSize:13).X+14;
        var cue = p+new Vector2(Mathf.Min(46,70-width/2)*direction,-23);
        GameUi.Slab(canvas,new(cue-new Vector2(width/2+2,11),width+4,22),ink);
        GameUi.Slab(canvas,new(cue-new Vector2(width/2,9),width,18),color,4);
        canvas.DrawString(GameUi.Italic,cue+new Vector2(-width/2,5),key,HorizontalAlignment.Center,width,13,ink);
        var tip = cue + Vector2.Right*direction*(width/2+9);
        canvas.DrawPolyline([tip+new Vector2(-direction*5,-6),tip,tip+new Vector2(-direction*5,6)],ink,6,true);
        canvas.DrawPolyline([tip+new Vector2(-direction*5,-6),tip,tip+new Vector2(-direction*5,6)],color,3,true);
    }

    private static void DrawTakeoff(CanvasItem canvas, Vector2 p, PlayerController rider)
    {
        float charge = Mathf.Clamp(rider.JumpCharge,0,1);
        float left = rider.RailRemaining;
        bool ready = charge>=RailCourse.MinCharge;
        bool gold = left<=RailCourse.JumpDistance && ready;
        bool split = rider.ActiveRail.HighLanding!=null;
        var tint = gold ? GameUi.Amber : rider.StickyGrind ? Sticky : GameUi.Warning;
        string cue = gold ? "RELEASE" : charge<.01f && left>RailCourse.ChargeDistance ? "GET READY" :
            !ready || split && charge<RailCourse.HighCharge ? "CHARGE" : "HOLD";
        GameUi.Slab(canvas,new(p+new Vector2(-85,-25),170,49),GameUi.Ink,8);
        if (rider.StickyGrind)
        {
            canvas.DrawCircle(p+new Vector2(-66,-12),4,Sticky,false,2,true);
            canvas.DrawCircle(p+new Vector2(-58,-12),4,Sticky,false,2,true);
        }
        else canvas.DrawString(GameUi.Italic,p+new Vector2(-68,-7),"!",fontSize:17,modulate:tint);
        canvas.DrawString(GameUi.Italic,p+new Vector2(-46,-7),cue,HorizontalAlignment.Left,-1,14,tint);
        canvas.DrawString(GameUi.Italic,p+new Vector2(26,-7),split && charge>=RailCourse.HighCharge ? "HIGH" : $"{charge:0%}",
            HorizontalAlignment.Right,46,13,GameUi.Cream);
        // Independent gauges: the rider fills the top bar; the lower needle
        // follows distance to the lip, with a mint center inside the gold strip.
        float X(float distance) => p.X+72-144*Mathf.Clamp(distance/RailCourse.ChargeDistance,0,1);
        var track = new Color("374661");
        canvas.DrawRect(new(p.X-72,p.Y-2,144,5),track);
        if (charge>0) canvas.DrawRect(new(p.X-72,p.Y-2,144*charge,5),ready ? Sticky : GameUi.Muted);
        float mark = p.X-72+144*RailCourse.MinCharge;
        canvas.DrawLine(new(mark,p.Y-3),new(mark,p.Y+4),Colors.White,2);
        if (split)
        {
            float high = p.X-72+144*RailCourse.HighCharge;
            canvas.DrawLine(new(high,p.Y-3),new(high,p.Y+4),GameUi.Amber,2);
        }
        canvas.DrawRect(new(p.X-72,p.Y+10,144,6),track);
        float strip = X(RailCourse.JumpDistance), center = X(RailCourse.PerfectFar);
        canvas.DrawRect(new(strip,p.Y+10,X(0)-strip,6),GameUi.Amber);
        canvas.DrawRect(new(center,p.Y+8,X(RailCourse.PerfectNear)-center,10),GameUi.Mint);
        var needle = new Vector2(X(left),p.Y+13);
        canvas.DrawLine(needle+Vector2.Up*7,needle+Vector2.Down*7,GameUi.Ink,6);
        canvas.DrawLine(needle+Vector2.Up*7,needle+Vector2.Down*7,Colors.White,3);
    }
}
