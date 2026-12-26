using Godot;

// Comparison only. Keep the active page and its buttons intact when changing layouts.
public partial class GameMenu
{
    partial void UsePreviewDisplay() => _display = new MenuPreview();

    // Preserve the previous console casing and buttons for the Original comparison only.
    partial void OriginalFrame(PanelContainer frame)
    {
        var casing = new StyleBoxTexture { Texture = GameUi.Artwork("Console.png"),
            TextureMarginLeft = 304, TextureMarginRight = 304, TextureMarginTop = 68, TextureMarginBottom = 68 };
        frame.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        var blank = new StyleBoxEmpty();
        blank.SetContentMarginAll(6);
        frame.AddThemeStyleboxOverride("panel",blank);
        frame.Draw += () =>
        {
            frame.DrawSetTransform(Vector2.Zero,0,Vector2.One/4);
            frame.DrawStyleBox(casing,new Rect2(Vector2.Zero,frame.Size*4));
        };
        var theme = new Theme { DefaultFont = GameUi.Body, DefaultFontSize = 15 };
        void Style(string state, string fill, string edge, int width)
        {
            var box = new StyleBoxFlat { BgColor = new(fill), BorderColor = new(edge), CornerDetail = 1,
                CornerRadiusTopLeft = 6, CornerRadiusBottomRight = 6 };
            box.SetBorderWidthAll(width);
            box.BorderWidthBottom = 2;
            box.ContentMarginLeft = box.ContentMarginRight = 8;
            theme.SetStylebox(state,"Button",box);
        }
        Style("normal","253842","516a73",1);
        Style("hover","25505a","7beaea",1);
        Style("pressed","14545a","62e3ea",1);
        Style("disabled","121d24","33444c",1);
        Style("focus","00000000","ffd493",2);
        theme.SetFontSize("font_size","Button",16);
        theme.SetColor("font_focus_color","Button",Colors.White);
        frame.Theme = theme;
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (!_simple || e is not InputEventKey { Keycode: Key.F6, Pressed: true, Echo: false }) return;
        GetViewport().SetInputAsHandled();
        var focus = GetViewport().GuiGetFocusOwner();
        MenuPreview.Next();
        LayoutPage();
        if (focus != null && _page.IsAncestorOf(focus)) focus.GrabFocus();
    }
}
