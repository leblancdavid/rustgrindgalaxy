using Godot;

internal static class GameUi
{
    private static Font Face(string path) => new FontVariation
    {
        BaseFont = GD.Load<FontFile>("res://assets/ui/fonts/" + path),
        Fallbacks = [ThemeDB.FallbackFont]
    };
    internal static readonly Font Body = Face("barlowsemicondensed/BarlowSemiCondensed-Medium.ttf");
    internal static readonly Font Display = Face("chakrapetch/ChakraPetch-Bold.ttf");
    internal static readonly Color Ink = new("081016"), Muted = new("b1c4cd"), Amber = new("ffbe68"),
        Cyan = new("79eff4"), Mint = new("8aefbb"), Paper = new("f5f6ed"), Rust = new("e87540");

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

    private const int Density = 4;
    private static readonly StyleBoxTexture Casing = new()
    {
        Texture = Artwork("Console.png"),
        TextureMarginLeft = 76*Density, TextureMarginRight = 76*Density,
        TextureMarginTop = 17*Density, TextureMarginBottom = 17*Density
    };

    internal static void Frame(Control panel)
    {
        panel.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        var border = new StyleBoxEmpty();
        border.SetContentMarginAll(6);
        panel.AddThemeStyleboxOverride("panel",border);
        panel.Draw += () => DrawFrame(panel);
    }

    internal static void DrawFrame(Control panel)
    {
        panel.DrawSetTransform(Vector2.Zero,0,Vector2.One/Density);
        panel.DrawStyleBox(Casing,new Rect2(Vector2.Zero,panel.Size*Density));
        panel.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }

    private static StyleBoxFlat Cap(string fill, string edge)
    {
        var key = Box(fill,edge,5);
        key.ContentMarginLeft = key.ContentMarginRight = 8;
        key.CornerRadiusTopLeft = key.CornerRadiusBottomRight = 6;
        key.CornerDetail = 1;
        key.BorderWidthBottom = 2;
        return key;
    }

    private static readonly StyleBoxFlat Key = Cap("253842","516a73"), Hover = Cap("25505a","7beaea"),
        Selected = Cap("14545a","62e3ea"), Action = Cap("ffae5f","ffcf8a");

    internal static void Primary(Button button)
    {
        button.AddThemeStyleboxOverride("normal",Action);
        button.AddThemeColorOverride("font_color",Ink);
        button.AddThemeColorOverride("font_focus_color",Ink);
        button.AddThemeColorOverride("font_hover_color",Colors.White);
    }

    internal static Label Heading(string text, int size = 16)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontOverride("font", Display);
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

    // Bolt the controls to a dark metal deck. Leave text and item art untextured.
    internal static void Deck(Control screen)
    {
        screen.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        var stars = Nebula;
        screen.Draw += () =>
        {
            var size = screen.Size;
            screen.DrawRect(new Rect2(Vector2.Zero,size), Ink);
            screen.DrawTextureRect(stars,new Rect2(Vector2.Zero,size),false,new Color(1,1,1,.25f));
            for (int x=0;x<size.X;x+=36)
                screen.DrawLine(new(x,0),new(x,size.Y),new Color("8cdce910"));
            for (int y=0;y<size.Y;y+=36)
                screen.DrawLine(new(0,y),new(size.X,y),new Color("8cdce910"));
            screen.DrawRect(new Rect2(0,0,size.X,53),new Color("15232c"));
            screen.DrawRect(new Rect2(0,0,6,53),Rust);
            screen.DrawLine(new(0,53),new(size.X,53),new("415662"));
            screen.DrawRect(new Rect2(0,size.Y-7,size.X,7),new Color("233540"));
            Stripes(screen,new(size.X-90,size.Y),8,Rust);
        };
    }

    public static StyleBoxFlat Box(string fill, string edge, int padding = 0)
    {
        var box = new StyleBoxFlat { BgColor = new(fill), BorderColor = new(edge) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        box.SetContentMarginAll(padding);
        return box;
    }

    public static Theme Create()
    {
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = 15 };
        theme.SetFont("bold_font","RichTextLabel",Display);
        theme.SetFontSize("bold_font_size","RichTextLabel",14);
        theme.SetColor("default_color","RichTextLabel",Paper);
        theme.SetColor("font_color","Label",Paper);
        foreach (var type in new[] { "Panel", "PanelContainer", "PopupPanel", "PopupMenu", "ItemList", "TooltipPanel" })
            theme.SetStylebox("panel", type, Box("0e1a21", "415661", 7));
        theme.SetStylebox("hover","PopupMenu",Selected);
        theme.SetStylebox("normal","LineEdit",Box("091319","49616a",5));
        theme.SetStylebox("focus","LineEdit",Box("00000000","ffbd66"));
        theme.SetColor("font_placeholder_color","LineEdit",Muted);
        theme.SetStylebox("scroll","VScrollBar",Box("0a1015","28393f",5));
        theme.SetStylebox("grabber","VScrollBar",Box("547684","7698a1",5));
        theme.SetStylebox("grabber_highlight","VScrollBar",Box("57979d","7cf3fc",5));
        theme.SetStylebox("grabber_pressed","VScrollBar",Box("a95b31","ffbd66",5));
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Key);
            theme.SetStylebox("hover", type, Hover);
            theme.SetStylebox("pressed", type, Selected);
            theme.SetStylebox("hover_pressed", type, Selected);
            theme.SetStylebox("disabled", type, Box("121d24", "33444c", 5));
            var focus = Cap("00000000", "ffd493");
            focus.SetContentMarginAll(0);
            focus.SetBorderWidthAll(2);
            theme.SetStylebox("focus", type, focus);
            theme.SetColor("font_color", type, Paper);
            theme.SetColor("font_disabled_color", type, new Color("98aab0"));
            theme.SetColor("font_pressed_color", type, new Color("afffff"));
            theme.SetColor("font_focus_color", type, Colors.White);
        }
        theme.SetConstant("separation","VBoxContainer",7);
        theme.SetConstant("separation","HBoxContainer",8);
        theme.SetStylebox("slider","HSlider",Box("111e30","445c73",3));
        theme.SetStylebox("grabber_area","HSlider",Box("328899","5ed3de",3));
        theme.SetStylebox("grabber_area_highlight","HSlider",Box("d68840","ffd493",3));
        theme.SetStylebox("focus","HSlider",Box("00000000","ffd493"));
        theme.SetConstant("v_separation","ItemList",8);
        theme.SetStylebox("selected","ItemList",Selected);
        theme.SetStylebox("selected_focus","ItemList",Selected);
        theme.SetStylebox("panel","AcceptDialog",Box("0e1725","304358",12));
        var window = Box("142133","304358",6);
        window.ExpandMarginTop = 30;
        theme.SetStylebox("embedded_border","Window",window);
        theme.SetStylebox("embedded_unfocused_border","Window",window);
        return theme;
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
