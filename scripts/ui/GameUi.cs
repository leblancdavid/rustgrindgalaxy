using Godot;

internal static class GameUi
{
    private static Font Face(string path, float slant = 0) => new FontVariation
    {
        BaseFont = GD.Load<FontFile>("res://assets/ui/fonts/" + path),
        VariationTransform = new Transform2D(1,slant,0,1,0,0),
        Fallbacks = [ThemeDB.FallbackFont]
    };
    internal static readonly Font Body = Face("barlowsemicondensed/BarlowSemiCondensed-Medium.ttf");
    internal static readonly Font Display = Face("chakrapetch/ChakraPetch-Bold.ttf");
    internal static readonly Font Italic = Face("chakrapetch/ChakraPetch-Bold.ttf",.17f);
    internal static readonly Color Ink = new("0a1121"), Muted = new("b4c6dc"), Amber = new("ffcc44"),
        Cyan = new("6cf9ee"), Mint = new("8aefbb"), Paper = new("f5f6ed"), Rust = new("ff5827"),
        Cream = new("fff3d8"), Warning = new("ff907d");

    // The same 4K art is reduced up to 4:1. Filter it once at load so fine
    // edges stay smooth at every window size, including non-integer scales.
    internal static Texture2D Artwork(string path)
    {
        var art = GD.Load<Texture2D>("res://assets/ui/" + path);
        if (DisplayServer.GetName() == "headless") return art;
        using var image = art.GetImage();
        if (image.IsCompressed()) image.Decompress();
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    // Overdrive's panel shapes are independent of the content margins and input bounds.
    internal static void Slab(CanvasItem c, Rect2 rect, Color color, float slope = 5)
    {
        // A nearly empty charge meter can round both edges to the same pixel coordinate.
        if (rect.Size.X < .01f || rect.Size.Y < .01f) return;
        var p = rect.Position;
        var q = rect.End;
        slope = Mathf.Min(slope,rect.Size.X*.48f);
        c.DrawColoredPolygon([new(p.X+slope,p.Y),new(q.X,p.Y),new(q.X-slope,q.Y),new(p.X,q.Y)],color);
    }

    internal static void Meter(CanvasItem c, Rect2 rect, int steps, float filled, Color tint, bool cursor = false)
    {
        if (steps < 1) return;
        float pitch = (rect.Size.X-2)/steps;
        for (int i=0;i<steps;i++)
        {
            var cell = new Rect2(rect.Position+Vector2.Right*(pitch*i),pitch+1,rect.Size.Y);
            float amount = Mathf.Clamp(filled-i,0,1);
            if (amount < 1) Slab(c,cell,cursor && i == (int)filled ? Amber : new("34425f"),3);
            if (amount > 0) Slab(c,new(cell.Position,new(cell.Size.X*amount,cell.Size.Y)),tint,3);
        }
    }

    internal static void Frame(Control panel)
    {
        panel.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        var border = new StyleBoxEmpty();
        border.SetContentMarginAll(6);
        panel.AddThemeStyleboxOverride("panel",border);
        panel.Draw += () =>
        {
            var size = panel.Size;
            float w = size.X, h = size.Y;
            if (w < 48 || h < 32) return;
            var dark = new Color("10192d");
            Vector2[] edges = [new(13,0),new(w,0),new(w,h-13),new(w-13,h),new(0,h),new(0,13),new(13,0)];
            panel.DrawPolygon(edges[..6],[new("1d2a46"),dark,Ink,Ink,dark,new("1b2841")]);
            panel.DrawPolyline(edges,new("415473"),1,true);
            panel.DrawLine(new(2,13),new(14,1),Rust,4,true);
            panel.DrawLine(new(14,1),new(Mathf.Min(w*.32f,118),1),Rust,3);
            Slab(panel,new(18,0,42,3),Amber,2);
            for (int i=0;i<3;i++) Slab(panel,new(w-47+i*9,h-5,9,5),i == 2 ? Rust : new("486188"),4);
        };
    }

    internal static Color Band(int index, bool heading = false) =>
        heading ? new("2b3c5a") : index%2 == 0 ? new("192641") : new("121e34");

    internal static void StripeRows(GridContainer table)
    {
        table.SortChildren += table.QueueRedraw;
        table.Draw += () =>
        {
            for (int i=0;i<table.GetChildCount();i+=table.Columns)
            {
                var cell = table.GetChild<Control>(i);
                table.DrawRect(new(-4,cell.Position.Y-2,table.Size.X+8,cell.Size.Y+4),Band(i/table.Columns,i==0));
            }
        };
    }

    private static StyleBoxFlat Cap(string fill, string edge, int stripe = 3)
    {
        var key = Box(fill,edge,5);
        key.Skew = new(.15f,0);
        key.ExpandMarginLeft = key.ExpandMarginRight = -2;
        key.ContentMarginLeft = key.ContentMarginRight = 9;
        key.SetBorderWidthAll(0);
        key.BorderWidthLeft = stripe;
        return key;
    }

    private static readonly StyleBoxFlat Key = Cap("23334f","647fa4"), Hover = Cap("284e69","6cf9ee"),
        Selected = Cap("164659","6cf9ee",4), Action = Cap("ffcc44","ff5827",5);

    internal static void Primary(Button button) => button.ThemeTypeVariation = "Primary";
    internal static void Tab(Button button) => button.ThemeTypeVariation = "Navigation";
    internal static void Danger(Button button) => button.ThemeTypeVariation = "Danger";

    // The settings live across scenes. Release each screen's callbacks when it closes.
    internal static void FollowInput(Node owner, GameSettings settings, System.Action refresh)
    {
        settings.PromptsChanged += refresh;
        owner.TreeExiting += () => settings.PromptsChanged -= refresh;
        refresh();
    }

    internal static void BackHint(Button button, GameSettings settings, string action) =>
        FollowInput(button,settings,() => button.Text = $"{action} [{settings.BackHint}]");

    internal static void Confirm(Node owner, string title, string message, string action, System.Action apply)
    {
        var dialog = new ConfirmationDialog { Title = title, DialogText = message, OkButtonText = action };
        owner.AddChild(dialog);
        Dialog(dialog);
        Danger(dialog.GetOkButton());
        dialog.Confirmed += apply;
        dialog.PopupCentered();
        dialog.GetCancelButton().GrabFocus();
    }

    internal static void Dialog(AcceptDialog dialog)
    {
        // Window children have their own theme context. Keep native modal input and focus.
        dialog.Theme = dialog.GetParent() is Window window ? window.Theme : dialog.GetParent<Control>().Theme;
        dialog.VisibilityChanged += () => { if (!dialog.Visible) dialog.QueueFree(); };
        if (dialog.GetParent() is not Control owner) return;
        var dim = new ColorRect { Color = new Color(Ink,.74f), Visible = dialog.Visible, MouseFilter = Control.MouseFilterEnum.Ignore };
        owner.AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        dialog.VisibilityChanged += () => dim.Visible = dialog.Visible;
        dialog.TreeExiting += dim.QueueFree;
    }

    internal static void Title(Label label, int size)
    {
        label.Uppercase = true;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AddThemeFontOverride("font",Italic);
        label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeColorOverride("font_color",Cream);
        label.AddThemeColorOverride("font_shadow_color",new("af3425"));
        label.AddThemeConstantOverride("shadow_offset_x",0);
        label.AddThemeConstantOverride("shadow_offset_y",2);
        label.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = 32 });
        label.Draw += () =>
        {
            Stripes(label,new(0,label.Size.Y*.5f+6),2,Rust);
            Stripes(label,new(16,label.Size.Y*.5f+6),1,Amber);
        };
    }

    internal static Label Title(string text, int size = 21)
    {
        var label = new Label { Text = text };
        Title(label,size);
        return label;
    }

    internal static Label Heading(string text, int size = 16)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontOverride("font", Italic);
        label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeColorOverride("font_color", Amber);
        return label;
    }

    internal static void Stripes(CanvasItem canvas, Vector2 start, int count, Color paint)
    {
        for (int i = 0; i < count; i++)
        {
            var p = start + new Vector2(i*8,0);
            canvas.DrawColoredPolygon([p, p+new Vector2(5,0), p+new Vector2(11,-12), p+new Vector2(6,-12)],paint);
        }
    }

    // Keep the center quiet behind the dense station and equipment panels.
    internal static void Deck(Control screen)
    {
        screen.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        var stars = Nebula;
        screen.Draw += () =>
        {
            var size = screen.Size;
            screen.DrawRect(new Rect2(Vector2.Zero,size), Ink);
            screen.DrawTextureRect(stars,new Rect2(Vector2.Zero,size),false,new Color(1,1,1,.42f));
            screen.DrawRect(new Rect2(0,0,size.X,52),new Color("0e162bea"));
            Slab(screen,new(-20,0,325,52),new("29223e"),23);
            screen.DrawLine(new(0,52),new(size.X,52),new("37486c"));
            Slab(screen,new(-8,51,293,3),Rust);
            Slab(screen,new(283,51,47,3),Amber);
            Slab(screen,new(size.X-315,size.Y-6,340,6),Rust);
            Stripes(screen,new(size.X-350,size.Y),4,Cyan);
        };
    }

    public static StyleBoxFlat Box(string fill, string edge, int padding = 0)
    {
        var box = new StyleBoxFlat { BgColor = new(fill), BorderColor = new(edge) };
        box.SetBorderWidthAll(1);
        box.CornerRadiusTopLeft = box.CornerRadiusBottomRight = 5;
        box.CornerDetail = 1;
        box.SetContentMarginAll(padding);
        return box;
    }

    public static Theme Create()
    {
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = 15 };
        theme.SetFont("bold_font","RichTextLabel",Italic);
        theme.SetFontSize("bold_font_size","RichTextLabel",14);
        theme.SetColor("default_color","RichTextLabel",Paper);
        theme.SetColor("font_color","Label",Paper);
        foreach (var type in new[] { "Panel", "PanelContainer", "PopupPanel", "PopupMenu", "ItemList" })
            theme.SetStylebox("panel", type, Box("0d162b", "3e5274", 7));
        var tip = Box("0b1328","65dedf",9);
        tip.BorderWidthLeft = 4;
        theme.SetStylebox("panel","TooltipPanel",tip);
        theme.SetColor("font_color","TooltipLabel",Cream);
        theme.SetFont("font","TooltipLabel",Body);
        theme.SetFontSize("font_size","TooltipLabel",15);
        theme.SetColor("font_hover_color","PopupMenu",Cyan);
        theme.SetStylebox("hover","PopupMenu",Selected);
        var outline = Box("00000000","ffcc44");
        outline.SetBorderWidthAll(2);
        theme.SetStylebox("normal","LineEdit",Box("0b1427","506787",5));
        foreach (var type in new[] { "LineEdit", "ItemList", "HSlider", "ScrollContainer", "RichTextLabel" })
            theme.SetStylebox("focus",type,outline);
        theme.SetColor("caret_color","LineEdit",Cyan);
        theme.SetColor("font_placeholder_color","LineEdit",Muted);
        theme.SetStylebox("scroll","VScrollBar",Box("0a1121","293751",5));
        theme.SetStylebox("grabber","VScrollBar",Box("427593","679ebb",5));
        theme.SetStylebox("grabber_highlight","VScrollBar",Box("4fa9bf","6cf9ee",5));
        theme.SetStylebox("grabber_pressed","VScrollBar",Box("ea832a","ffcc44",5));
        ButtonStyles(theme);
        theme.SetConstant("separation","VBoxContainer",7);
        theme.SetConstant("separation","HBoxContainer",8);
        theme.SetStylebox("slider","HSlider",Box("192641","445c73",4));
        theme.SetStylebox("grabber_area","HSlider",Box("4bc7d5","6cf9ee",4));
        theme.SetStylebox("grabber_area_highlight","HSlider",Box("ff9430","ffcc44",4));
        theme.SetConstant("v_separation","ItemList",8);
        var row = Box("164659","6cf9ee");
        row.SetBorderWidthAll(0);
        theme.SetStylebox("selected","ItemList",row);
        theme.SetStylebox("selected_focus","ItemList",row);
        theme.SetColor("font_selected_color","ItemList",Cyan);
        theme.SetConstant("buttons_min_width","AcceptDialog",110);
        theme.SetConstant("buttons_min_height","AcceptDialog",34);
        theme.SetStylebox("panel","AcceptDialog",Box("10192d","3a5277",14));
        var window = Box("223251","ff5827",6);
        window.BorderWidthTop = 3;
        window.ExpandMarginTop = 30;
        theme.SetFont("title_font","Window",Italic);
        theme.SetColor("title_color","Window",Cream);
        theme.SetStylebox("embedded_border","Window",window);
        theme.SetStylebox("embedded_unfocused_border","Window",window);
        return theme;
    }

    private static void ButtonStyles(Theme theme)
    {
        var focus = Cap("00000000","ffcc44");
        focus.SetContentMarginAll(0);
        focus.SetBorderWidthAll(2);
        focus.BorderWidthLeft = 5;
        foreach (var type in new[] { "Button", "OptionButton", "CheckBox" })
        {
            theme.SetStylebox("normal", type, Key);
            theme.SetStylebox("hover", type, Hover);
            theme.SetStylebox("pressed", type, Selected);
            theme.SetStylebox("hover_pressed", type, Selected);
            theme.SetStylebox("disabled", type, Cap("162037","394865"));
            theme.SetStylebox("focus", type, focus);
            theme.SetColor("font_color", type, Paper);
            theme.SetColor("font_disabled_color", type, new Color("9cacc4"));
            theme.SetColor("font_pressed_color", type, Cyan);
            theme.SetColor("font_hover_pressed_color",type,Colors.White);
            theme.SetColor("font_focus_color", type, Amber);
            theme.SetColor("font_hover_color",type,Colors.White);
        }
        foreach (string type in new[] { "Primary","Navigation","Danger" })
        {
            theme.SetTypeVariation(type,"Button");
            theme.SetFont("font",type,Italic);
            theme.SetFontSize("font_size",type,type == "Primary" ? 16 : 14);
        }
        theme.SetStylebox("normal","Danger",Cap("382338","ff7456"));
        theme.SetColor("font_color","Danger",Warning);
        theme.SetStylebox("hover","Danger",Cap("743042","ff907d"));
        var bright = Cap("ffe287","ff5827",5);
        var marker = Cap("00000000","fff3d8");
        marker.SetBorderWidthAll(2);
        marker.BorderWidthLeft = 5;
        foreach (string type in new[] { "Primary","Navigation" })
        {
            theme.SetStylebox("pressed",type,Action);
            theme.SetStylebox("hover_pressed",type,bright);
            theme.SetColor("font_pressed_color",type,Ink);
            theme.SetColor("font_hover_pressed_color",type,Ink);
        }
        theme.SetStylebox("normal","Primary",Action);
        theme.SetStylebox("hover","Primary",bright);
        theme.SetStylebox("focus","Primary",marker);
        theme.SetStylebox("focus","Navigation",marker);
        theme.SetColor("font_color","Primary",Ink);
        theme.SetColor("font_focus_color","Primary",Ink);
        theme.SetColor("font_hover_color","Primary",Ink);
    }

    // Render stills once, independently of the active scene's lights and camera.
    internal static SubViewport PortraitView(Node parent, Vector2I size)
    {
        var viewport = new SubViewport { Size = size, OwnWorld3D = true, TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X };
        parent.AddChild(viewport);
        return viewport;
    }

    internal static Texture2D PlanetTexture(Node parent, Color tint, int width, bool cratered = false)
    {
        var viewport = PortraitView(parent,new(width,width*3/4));
        var scene = new Node3D();
        viewport.AddChild(scene);
        PlaceholderModels.Planet(scene,Vector3.Zero,100,tint,new("291f46"),
            new Vector3(-.75f,.48f,.28f).Normalized(),cratered ? null : .33f,tint.Lerp(new Color("ffd08a"),.64f));
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal,
            Size = 270, Position = new(0,63,400), RotationDegrees = new(-9,0,0) });
        return viewport.GetTexture();
    }

    internal static Texture2D Craft(Node parent, Node3D model, float size, int width = 512)
    {
        var viewport = PortraitView(parent,new(width,width/2));
        viewport.AddChild(model);
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal,
            Size = size, Position = new(0,7,100), RotationDegrees = new(-4,0,0) });
        viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-39,-24,0), LightEnergy = 2 });
        return viewport.GetTexture();
    }

    internal static Node3D Wreck(PlaceholderModels models, ArrayMesh mesh)
    {
        var hull = new Node3D { Position = new(-3,-2,0) };
        models.Fit(hull,mesh);
        models.ApplyWear(hull,.65f);
        models.Box(hull,new(8,4,6),new(7,1.5f,1),new("d6814a"));
        return hull;
    }

    internal static Texture2D Nebula => GD.Load<Texture2D>("res://assets/materials/Nebula.png");
}
