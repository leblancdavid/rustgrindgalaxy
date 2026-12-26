using Godot;

// Shared backdrop, sunset and framed settings cover.
internal static class MenuArt
{
    internal static void Sunset(CanvasItem canvas, Vector2 sun, float radius, Color edge)
    {
        var disk = new Vector2[144];
        var sunset = new Color[disk.Length];
        for (int i=0;i<disk.Length;i++)
        {
            var normal = Vector2.FromAngle(i*Mathf.Tau/disk.Length);
            disk[i] = sun+normal*radius;
            sunset[i] = new Color("ffab35").Lerp(new("ff214e"),.5f+.5f*normal.Y);
        }
        canvas.DrawPolygon(disk,sunset);
        canvas.DrawArc(sun,radius*1.056f,0,Mathf.Tau,144,new Color(GameUi.Rust,.7f),1,true);
        for (int i=1;i<14;i++)
        {
            float offset = radius*15*i/196;
            var span = Vector2.Right*Mathf.Sqrt(radius*radius-offset*offset);
            canvas.DrawLine(sun+Vector2.Down*offset-span,sun+Vector2.Down*offset+span,edge,i*.94f*radius/196,true);
        }
    }

    internal static void Backdrop(Control screen)
    {
        var sky = GameUi.Nebula;
        screen.Draw += () =>
        {
            var size = screen.Size;
            screen.DrawTextureRect(sky,new Rect2(0,0,size.Y*3,size.Y),false,new Color(1,1,1,.86f));
            var dark = new Color("060d1b");
            screen.DrawPolygon([Vector2.Zero,new(size.X,0),size,new(0,size.Y)],
                [new(dark,.06f),new(dark,.92f),dark,new(dark,.32f)]);
            var stars = new System.Random(732);
            for (int i=0;i<185;i++)
            {
                var p = size*new Vector2(stars.NextSingle(),stars.NextSingle());
                float opacity = .28f+.6f*stars.NextSingle();
                if (p.X > size.X*.38f && p.Y > 48 && p.Y < size.Y-48) opacity *= .16f;
                var light = new Color("bdedff",opacity);
                screen.DrawCircle(p,.46f+i%4*.15f,light,true,-1,true);
                if (i%15 != 0) continue;
                screen.DrawLine(p+Vector2.Up*4,p+Vector2.Down*4,light,.74f,true);
                screen.DrawLine(p+Vector2.Left*3,p+Vector2.Right*3,light,.74f,true);
            }
        };
    }

    internal static Control Cover(Texture2D rider, bool original)
    {
        var art = new Control { CustomMinimumSize = new(300,442), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        var planet = original ? GameUi.PlanetTexture(art,new("74d7ff"),768) : null;
        art.Draw += () =>
        {
            if (planet != null) art.DrawTextureRect(planet,new Rect2(-101,66,424,318),false,new Color(.83f,.9f,1,.91f));
            else Sunset(art,new(148,249),139,new("191830"));
            var tail = new Vector2(-74,467);
            var tip = new Vector2(314,379);
            var amber = GameUi.Amber;
            var teal = GameUi.Cyan;
            // Rail, lit lip and trails follow the tilt of the board.
            void Line(float y, Color color, float width) =>
                art.DrawLine(tail+Vector2.Down*y,tip+Vector2.Down*y,color,width,true);
            Line(10,new("071121"),22);
            Line(11,new("435577"),10);
            Line(12,new("16283b"),6);
            for (int i=0;i<8;i++)
            {
                var p = tail.Lerp(tip,(i+.5f)/8);
                art.DrawLine(p+new Vector2(4,4),p+new Vector2(-4,20),new("0c182b"),9,true);
                art.DrawCircle(p+Vector2.Down*11,1.8f,amber);
            }
            Line(0,new Color(amber,.16f),16);
            Line(1,amber,5);
            Line(0,new("fff3cd"),2);
            art.DrawLine(tip+new Vector2(0,-1),tip+new Vector2(5,19),new("90a9bd"),6,true);
            art.DrawCircle(tip+new Vector2(2,8),2,amber);
            var rng = new System.Random(19);
            for (int i=0;i<32;i++)
            {
                var p = new Vector2(rng.Next(-65,142),rng.Next(332,391));
                var tint = i%4==0 ? amber : teal;
                art.DrawLine(p,p+new Vector2(1,-.25f)*rng.Next(4,65),new Color(tint,rng.NextSingle()*.75f),1.6f,true);
            }
            for (int i=0;i<19;i++)
            {
                float x = rng.Next(45,152);
                var p = new Vector2(x,445-.22f*x+rng.Next(-17,16));
                art.DrawLine(p,p+new Vector2(rng.Next(-26,-4),rng.Next(-3,12)),amber,1.55f,true);
            }
            art.DrawTextureRect(rider,new Rect2(-27,107,360,360),false);

            art.DrawSetTransformMatrix(new Transform2D(new(1,-.05f),new(-.18f,1),new(-4,61)));
            void Word(string text, int size, float y, Color ink)
            {
                var origin = new Vector2(0,y);
                art.DrawStringOutline(GameUi.Display,origin,text,HorizontalAlignment.Center,300,size,6,new("081325"));
                art.DrawString(GameUi.Display,origin+Vector2.Down*3,text,HorizontalAlignment.Center,300,size,new("a23d25"));
                art.DrawString(GameUi.Display,origin,text,HorizontalAlignment.Center,300,size,ink);
            }
            Word("RUST GRIND",47,0,new("fff4d9"));
            Word("G A L A X Y",31,37,amber);
            foreach (int side in new[] {-1,1})
            for (int j=0;j<3;j++)
            {
                float x = 150+side*(104+j*11);
                art.DrawLine(new(x-5,33),new(x+5,18),new Color(teal,1-j*.24f),6,true);
            }
        };
        return art;
    }
}
