using Godot;

internal static class GameUi
{
    public static StyleBoxFlat Box(string fill, string edge, int padding = 0)
    {
        var box = new StyleBoxFlat { BgColor = new(fill), BorderColor = new(edge) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.SetContentMarginAll(padding);
        return box;
    }

    public static Theme Create()
    {
        var theme = new Theme { DefaultFontSize = 13 };
        foreach (var type in new[] { "Panel", "PanelContainer", "PopupPanel", "PopupMenu", "ItemList" })
            theme.SetStylebox("panel", type, Box("0e1725", "273c53", 6));
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Box("192839", "304358", 6));
            theme.SetStylebox("hover", type, Box("203c50", "69dcee", 6));
            theme.SetStylebox("pressed", type, Box("174555", "51cddd", 6));
            theme.SetStylebox("disabled", type, Box("121c2b", "203147", 6));
            theme.SetStylebox("focus", type, Box("00000000", "ffd493", 0));
            theme.SetColor("font_disabled_color", type, new Color("8a9aad"));
            theme.SetColor("font_pressed_color", type, new Color("93f4ff"));
        }
        theme.SetConstant("separation","VBoxContainer",7);
        theme.SetConstant("separation","HBoxContainer",8);
        theme.SetConstant("v_separation","ItemList",8);
        theme.SetStylebox("selected","ItemList",Box("174555","51cddd"));
        theme.SetStylebox("selected_focus","ItemList",Box("174555","51cddd"));
        theme.SetStylebox("panel","AcceptDialog",Box("0e1725","304358",12));
        var window = Box("142133","304358",6);
        window.ExpandMarginTop = 30;
        theme.SetStylebox("embedded_border","Window",window);
        theme.SetStylebox("embedded_unfocused_border","Window",window);
        return theme;
    }

    // Procedural stand-in for destination and title art.
    public static Control Orbit(Color tint, int height)
    {
        var art = new Control { CustomMinimumSize = new(0,height), ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        art.Draw += () =>
        {
            var center = art.Size * new Vector2(.64f,.58f);
            float radius = Mathf.Min(art.Size.X * .32f, art.Size.Y * .43f);
            art.DrawRect(new Rect2(Vector2.Zero,art.Size),new Color("09111e"));
            var random = new System.Random(19);
            for (int i=0; i<150; i++)
                art.DrawCircle(new Vector2(random.NextSingle(), random.NextSingle()) * art.Size,
                    .4f + random.NextSingle()*.7f, new Color("68819d"));
            for (int i=1; i<=4; i++)
                art.DrawArc(center,radius*(1+i*.38f),0,Mathf.Tau,128,new Color(tint,.16f),1,true);
            art.DrawCircle(center,radius,tint,true,-1,true);
            art.DrawCircle(center + new Vector2(radius*.12f,radius*.07f),radius*.96f,tint.Darkened(.72f),true,-1,true);
            art.DrawSetTransform(center,-.42f,new Vector2(1,.21f));
            art.DrawArc(Vector2.Zero,radius*1.7f,-.52f,3.66f,100,new Color("ffd493"),2,true);
            art.DrawSetTransform(Vector2.Zero,0,Vector2.One);
        };
        return art;
    }
}
