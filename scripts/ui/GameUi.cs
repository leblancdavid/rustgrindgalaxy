using Godot;
using System.Linq;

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

    internal static void Faceplate(CanvasItem c, Rect2 rect, float slope, Color fill, Color? stripe = null)
    {
        var a = rect.Position;
        var b = rect.End;
        if (rect.Size.X < slope+8 || rect.Size.Y < 1) return;
        Vector2 top = new(a.X+slope,a.Y), bottom = new(a.X,b.Y);
        var shade = fill.Darkened(.16f);
        c.DrawPolygon([top,new(b.X,a.Y),new(b.X-slope,b.Y),bottom],
            [fill.Lightened(.06f),fill,shade,fill]);
        c.DrawLine(top,new(b.X,a.Y),new Color(Colors.White,.18f));
        if (stripe is Color edge)
            c.DrawColoredPolygon([top,top+Vector2.Right*5,bottom+Vector2.Right*5,bottom],edge);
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
            var dark = new Color("101a30");
            Vector2[] edges = [new(13,0),new(w,0),new(w,h-13),new(w-13,h),new(0,h),new(0,13),new(13,0)];
            panel.DrawPolygon(edges[..6],[new("263656"),dark,Ink,Ink,dark,new("263656")]);
            panel.DrawPolyline(edges,new("384e70"),1,true);
            panel.DrawLine(new(14,1),new(w-1,1),new("597599"),1);
            panel.DrawLine(new(2,13),new(14,1),Rust,4,true);
            float length = Mathf.Min(w*.25f,110);
            Slab(panel,new(12,0,length,3),Rust,3);
            Slab(panel,new(12,0,length*.42f,3),Amber,3);
            for (int i=0;i<3;i++) Slab(panel,new(w-47+i*9,h-5,9,5),new Color("6793bd",.4f+i*.23f),4);
        };
    }

    internal static Color Band(int index, bool heading = false) =>
        heading ? new("2b4162") : index%2 == 0 ? new("1a2a46") : new("111e35");

    internal static void StripeRows(GridContainer table)
    {
        table.SortChildren += table.QueueRedraw;
        table.ChildEnteredTree += node =>
        {
            if (node is not Button action) return;
            action.FocusEntered += table.QueueRedraw;
            action.FocusExited += table.QueueRedraw;
        };
        table.Draw += () =>
        {
            var focus = table.GetViewport().GuiGetFocusOwner();
            int active = focus?.GetParent() == table ? focus.GetIndex()/table.Columns : -1;
            for (int i=0;i<table.GetChildCount();i+=table.Columns)
            {
                var cell = table.GetChild<Control>(i);
                var last = table.GetChild<Control>(Mathf.Min(i+table.Columns,table.GetChildCount())-1);
                if (last.Size.Y > cell.Size.Y) cell = last;
                var row = new Rect2(-4,cell.Position.Y-2,table.Size.X+8,cell.Size.Y+4);
                if (i/table.Columns == active)
                {
                    table.DrawRect(row,new("393345"));
                    table.DrawRect(new(row.Position,3,row.Size.Y),Amber);
                }
                else table.DrawRect(row,Band(i/table.Columns,i==0));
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

    private static readonly StyleBoxFlat Key = Cap("223451","5f7fa4",2), Hover = Cap("93cadd","6cf9ee",4),
        Selected = Cap("174559","6cf9ee",4);

    internal static void Primary(Button button) => button.ThemeTypeVariation = "Primary";
    internal static void Tab(Button button) => button.ThemeTypeVariation = "Navigation";
    internal static void Danger(Button button) => button.ThemeTypeVariation = "Danger";

    internal static void SetEnabled(BaseButton button, bool enabled)
    {
        button.Disabled = !enabled;
        button.FocusMode = enabled ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
    }

    // Give lists and rows a predictable order even when the controls have
    // different sizes. Reconnect after changing which actions are available.
    internal static void FocusLine(bool vertical, bool wrap, params Control[] controls)
    {
        var line = controls.Where(c => c != null && c.IsVisibleInTree() &&
            c.GetFocusModeWithOverride() == Control.FocusModeEnum.All && c is not BaseButton { Disabled:true }).ToArray();
        for (int i=0;i<line.Length;i++)
        {
            var cell = line[i];
            NodePath prev = i > 0 || wrap ? cell.GetPathTo(line[(i+line.Length-1)%line.Length]) : "";
            NodePath next = i+1 < line.Length || wrap ? cell.GetPathTo(line[(i+1)%line.Length]) : "";
            if (vertical) { cell.FocusNeighborTop = prev; cell.FocusNeighborBottom = next; }
            else { cell.FocusNeighborLeft = prev; cell.FocusNeighborRight = next; }
        }
    }

    // Reading a long panel shouldn't move the selection or leave placement mode.
    internal static void StickScroll(VScrollBar bar, GameSettings settings)
    {
        var tree = bar.GetTree();
        var window = bar.GetWindow();
        void Scroll()
        {
            // A modal keeps the parent's last focused control, even while it owns input.
            if (settings.Pad < 0 || !bar.IsVisibleInTree() || Window.GetFocusedWindow() != window) return;
            float axis = Input.GetJoyAxis(settings.Pad,JoyAxis.RightY);
            if (Mathf.Abs(axis) > .35f) bar.Value += axis * 480 * bar.GetProcessDeltaTime();
        }
        tree.ProcessFrame += Scroll;
        bar.TreeExiting += () => tree.ProcessFrame -= Scroll;
    }

    // Left/right edits in place. A click on the value still opens the full list for direct selection.
    internal static void InlineChoice(OptionButton field, System.Action? accept = null)
    {
        field.FitToLongestItem = false;
        field.ClipText = true;
        field.Alignment = HorizontalAlignment.Center;
        field.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        field.AccessibilityDescription = "Left or right to change.";
        field.Draw += () =>
        {
            if (field.Disabled || field.ItemCount < 2) return;
            var tint = field.HasFocus() ? Amber : field.IsHovered() ? Cyan : Muted;
            float y = Mathf.Floor(field.Size.Y/2);
            field.DrawPolyline([new(16,y-4),new(12,y),new(16,y+4)],tint,2,true);
            float x = field.Size.X-15;
            field.DrawPolyline([new(x,y-4),new(x+4,y),new(x,y+4)],tint,2,true);
        };
        void Step(int direction)
        {
            int count = field.ItemCount;
            for (int i=1;i<count;i++)
            {
                int index = (field.Selected + i*direction + count)%count;
                if (field.IsItemDisabled(index) || field.IsItemSeparator(index)) continue;
                field.Select(index);
                field.EmitSignal(OptionButton.SignalName.ItemSelected,index);
                // Rebuilding the bag can move focus into the grid.
                if (field.IsVisibleInTree() && !field.Disabled) field.GrabFocus();
                break;
            }
        }

        // Repeat long lists at a bounded rate, independent of the stick's event frequency.
        var repeat = new Timer { OneShot = true };
        field.AddChild(repeat);
        int held = 0;
        field.FocusExited += repeat.Stop;
        repeat.Timeout += () =>
        {
            if (!field.HasFocus() || field.Disabled || Window.GetFocusedWindow() != field.GetWindow() ||
                !Input.IsActionPressed(held < 0 ? "ui_left" : "ui_right")) return;
            Step(held);
            repeat.Start(.11);
        };
        field.GuiInput += input =>
        {
            if (field.Disabled) return;
            if (input is InputEventMouseButton { ButtonIndex:MouseButton.Left, Pressed:true } click)
            {
                if (click.Position.X > 23 && click.Position.X < field.Size.X-23) return;
                field.AcceptEvent();
                Step(click.Position.X < 23 ? -1 : 1);
                return;
            }
            if (input.IsActionPressed("ui_accept"))
            {
                field.AcceptEvent();
                if (accept == null) Step(1);
                else accept();
                return;
            }
            int direction = input.IsActionPressed("ui_left",true) ? -1 : input.IsActionPressed("ui_right",true) ? 1 : 0;
            if (direction == 0) return;
            field.AcceptEvent();
            if (input is InputEventJoypadMotion && !Input.IsActionJustPressedByEvent(direction < 0 ? "ui_left" : "ui_right",input)) return;
            Step(direction);
            held = direction;
            if (field.ItemCount > 5 && input is InputEventJoypadButton or InputEventJoypadMotion) repeat.Start(.42);
        };
    }

    // The settings live across scenes. Release each screen's callbacks when it closes.
    internal static void FollowInput(Node owner, GameSettings settings, System.Action refresh)
    {
        settings.PromptsChanged += refresh;
        owner.TreeExiting += () => settings.PromptsChanged -= refresh;
        refresh();
    }

    internal static void BackHint(Button button, GameSettings settings, string action) =>
        FollowInput(button,settings,() => button.Text = $"{action} [{settings.BackHint}]");

    internal static float Prompt(CanvasItem canvas, Vector2 p, string key, string action, Color text, bool accept)
    {
        float w = Mathf.Max(26,Display.GetStringSize(key,fontSize:12).X+16);
        Slab(canvas,new(p+Vector2.Down*2,w,17),accept ? new("349aa8") : new("536f95"),3);
        Slab(canvas,new(p,w,17),accept ? Cyan : new("2a4265"),3);
        canvas.DrawString(Display,p+Vector2.Down*13,key,HorizontalAlignment.Center,w,12,accept ? Ink : Paper);
        canvas.DrawString(Body,p+new Vector2(w+6,14),action,fontSize:14,modulate:text);
        return w+Body.GetStringSize(action,fontSize:14).X+25;
    }

    // Draw keycaps in one line without adding focus stops or changing the layout on device switches.
    internal static Control Shortcuts(Control parent, GameSettings settings,
        System.Func<Control,(string Key, string Action)[]> prompts)
    {
        var bar = new Control { Name = "Shortcuts", MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new(0,20) };
        parent.AddChild(bar);
        var viewport = bar.GetViewport();
        void Refresh(Control _) => bar.QueueRedraw();
        viewport.GuiFocusChanged += Refresh;
        bar.TreeExiting += () => viewport.GuiFocusChanged -= Refresh;
        FollowInput(bar,settings,bar.QueueRedraw);
        bar.Draw += () =>
        {
            float x = 0;
            foreach (var (key,action) in prompts(viewport.GuiGetFocusOwner()))
            {
                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(action)) continue;
                x += Prompt(bar,new(x,1),key,action,Paper,key == settings.AcceptHint);
            }
        };
        return bar;
    }

    internal static void Confirm(Node owner, string title, string message, string action, System.Action apply)
    {
        var dialog = new ConfirmationDialog { Title = title, DialogText = message };
        owner.AddChild(dialog);
        Dialog(dialog);
        var yes = dialog.GetOkButton();
        var no = dialog.GetCancelButton();
        var settings = owner.GetNode<GameState>("/root/GameState").Settings;
        Danger(yes);
        FollowInput(dialog,settings,() =>
        {
            yes.Text = $"{action} [{settings.QuickHint}]";
            no.Text = $"Cancel [{settings.BackHint}]";
        });
        // A/Enter activates the focused button (initially Cancel). X/F is a
        // separate, direct confirmation so the opening press cannot confirm.
        dialog.WindowInput += input =>
        {
            if (!GameSettings.QuickAction(input) || !dialog.Visible) return;
            dialog.SetInputAsHandled();
            yes.EmitSignal(BaseButton.SignalName.Pressed);
        };
        dialog.Confirmed += apply;
        dialog.PopupCentered();
        FocusLine(false,true,no,yes);
        no.GrabFocus();
    }

    internal static void Dialog(AcceptDialog dialog)
    {
        // Embedded dialogs receive controller Back in their own viewport.
        dialog.Theme = dialog.GetParent() is Window window ? window.Theme : dialog.GetParent<Control>().Theme;
        var settings = dialog.GetNode<GameState>("/root/GameState").Settings;
        if (dialog is not ConfirmationDialog) BackHint(dialog.GetOkButton(),settings,"Back");
        dialog.WindowInput += input =>
        {
            settings.Device(input);
            if (!input.IsActionPressed("ui_cancel")) return;
            dialog.SetInputAsHandled();
            dialog.Hide();
        };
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
            screen.DrawPolygon([Vector2.Zero,new(305,0),new(282,52),new(0,52)],
                [new("40253e"),new("172943"),new("172943"),new("291e37")]);
            for (int i=0;i<3;i++) screen.DrawLine(new(305+7*i,0),new(282+7*i,52),new Color(Cyan,.24f-i*.07f),3,true);
            screen.DrawLine(new(0,52),new(size.X,52),new("37486c"));
            Slab(screen,new(-8,51,293,3),Rust);
            Slab(screen,new(283,51,47,3),Amber);
            Slab(screen,new(size.X-74,size.Y-4,90,4),Rust);
            Stripes(screen,new(size.X-103,size.Y),3,Cyan);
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
        theme.SetColor("font_hover_color","PopupMenu",Ink);
        theme.SetStylebox("hover","PopupMenu",Cap("ffcc44","ff5827",5));
        using var blank = Image.CreateEmpty(1,1,false,Image.Format.Rgba8);
        theme.SetIcon("arrow","OptionButton",ImageTexture.CreateFromImage(blank));
        theme.SetConstant("h_separation","OptionButton",0);
        var outline = Box("00000000","ffcc44");
        outline.SetBorderWidthAll(3);
        outline.SetExpandMarginAll(2);
        theme.SetStylebox("normal","LineEdit",Box("0b1427","506787",5));
        theme.SetColor("font_color","LineEdit",Paper);
        theme.SetColor("font_color","ItemList",Muted);
        theme.SetColor("guide_color","ItemList",new Color("344760"));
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
        var current = Box("373043","ffcc44");
        current.BorderWidthLeft = 6;
        theme.SetStylebox("selected_focus","ItemList",current);
        theme.SetColor("font_selected_color","ItemList",Cream);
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
        // Match the title menu. Godot uses hover/pressed text colors even when drawing the focus face.
        var focus = Cap("ffcc44","ff5827",5);
        focus.ShadowColor = new("ffab2938");
        focus.ShadowSize = 3;
        var field = Cap("333047","ffcc44");
        field.SetBorderWidthAll(2);
        field.BorderWidthLeft = 6;
        foreach (var type in new[] { "Button", "OptionButton", "CheckBox" })
        {
            bool input = type != "Button";
            theme.SetStylebox("normal", type, Key);
            theme.SetStylebox("hover", type, input ? Cap("284e69","6cf9ee") : Hover);
            var pressed = input ? Selected : Cap("63cace","6cf9ee",4);
            theme.SetStylebox("pressed", type, pressed);
            theme.SetStylebox("hover_pressed", type, pressed);
            theme.SetStylebox("disabled", type, Cap("162037","394865",2));
            theme.SetStylebox("focus", type, input ? field : focus);
            theme.SetColor("font_color", type, Paper);
            theme.SetColor("font_disabled_color", type, new Color("9cacc4"));
            theme.SetColor("font_pressed_color", type, input ? Cyan : Ink);
            theme.SetColor("font_hover_pressed_color",type,input ? Paper : Ink);
            theme.SetColor("font_focus_color", type, input ? Cream : Ink);
            theme.SetColor("font_hover_color",type,input ? Colors.White : Ink);
        }
        foreach (string state in new[] { "normal","hover","pressed","hover_pressed","focus","disabled" })
        {
            var choice = (StyleBoxFlat)theme.GetStylebox(state,"OptionButton").Duplicate();
            choice.ContentMarginLeft = choice.ContentMarginRight = 21;
            theme.SetStylebox(state,"OptionButton",choice);
        }
        foreach (string type in new[] { "Primary","Navigation","Danger" })
        {
            theme.SetTypeVariation(type,"Button");
            theme.SetFont("font",type,Italic);
            theme.SetFontSize("font_size",type,type == "Primary" ? 16 : 14);
        }
        theme.SetStylebox("normal","Danger",Cap("382338","ff7456"));
        theme.SetColor("font_color","Danger",Warning);
        theme.SetStylebox("hover","Danger",Cap("f6998d","ff7456",4));
        theme.SetStylebox("focus","Danger",Cap("ff907d","ffcc44",6));
        theme.SetStylebox("normal","Primary",Cap("184c60","6cf9ee",5));
        theme.SetStylebox("hover","Primary",Cap("90ecdf","b2ffec",5));
        theme.SetColor("font_color","Primary",Cream);
        var tab = Cap("50b7c0","6cf9ee",0);
        tab.BorderWidthBottom = 3;
        theme.SetStylebox("pressed","Navigation",tab);
        theme.SetStylebox("hover_pressed","Navigation",tab);
        // Equipment draws inside the grid bounds, including the focus rim.
        theme.SetTypeVariation("Equipment","Button");
        var empty = new StyleBoxEmpty();
        foreach (var state in new[] { "normal","hover","pressed","hover_pressed","focus" })
            theme.SetStylebox(state,"Equipment",empty);
    }

    // Render stills once, independently of the active scene's lights and camera.
    internal static SubViewport PortraitView(Node parent, Vector2I size)
    {
        var viewport = new SubViewport { Size = size, OwnWorld3D = true, TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X };
        parent.AddChild(viewport);
        return viewport;
    }

    internal static Texture2D PlanetTexture(Node parent, Color tint, int width) =>
        PlanetView(parent,tint,width,false).GetTexture();

    internal static SubViewport PlanetView(Node parent, Color tint, int width, bool cratered)
    {
        var viewport = PortraitView(parent,new(width,width*3/4));
        var scene = new Node3D { Name = "Orbit" };
        viewport.AddChild(scene);
        PlaceholderModels.Planet(scene,Vector3.Zero,100,tint,new("291f46"),
            new Vector3(-.75f,.48f,.28f).Normalized(),cratered ? null : .33f,tint.Lerp(new Color("ffd08a"),.64f));
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal,
            Size = 270, Position = new(0,63,400), RotationDegrees = new(-9,0,0) });
        return viewport;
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
