using Godot;

// Screen space keeps the needle legible against rail lighting, shields and scenery.
internal static class GrindMeter
{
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
        if (player.StickyGrind)
        {
            var pink = new Color("ff8ade");
            float remaining = player.RailRemaining;
            string label = settings.Hints && player.CourseLine is 1 or 2 && player.Velocity.X>0
                ? remaining <= RailCourse.JumpDistance ? "RELEASE" :
                    remaining < RailCourse.ChargeDistance ? "CHARGE" : "STICKY"
                : "STICKY";
            GameUi.Slab(canvas,new(p+new Vector2(-56,-11),112,22),ink,6);
            // Draw a pair of linked loops even when the font lacks an infinity glyph.
            canvas.DrawCircle(p+Vector2.Left*37,5,pink,false,2,true);
            canvas.DrawCircle(p+Vector2.Left*27,5,pink,false,2,true);
            canvas.DrawString(GameUi.Italic,p+new Vector2(-20,5),label,HorizontalAlignment.Center,66,13,
                label=="RELEASE" ? GameUi.Amber : pink);
            return;
        }
        if (player.IsManual)
        {
            GameUi.Slab(canvas,new(p+new Vector2(-39,10),78,18),ink,4);
            canvas.DrawString(GameUi.Italic,p+new Vector2(-39,23),"MANUAL",HorizontalAlignment.Center,78,12,GameUi.Mint);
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
}
