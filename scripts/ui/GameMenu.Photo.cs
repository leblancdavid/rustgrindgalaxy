using Godot;
using System;

public partial class GameMenu
{
    private Control _photo;
    private Action _restorePhoto;
    private bool _capturing;

    private void OpenPhoto(World world)
    {
        _shade.Hide();
        var camera = GetViewport().GetCamera3D();
        var view = camera.GetParent<MissionView3D>();
        var original = camera.Transform;
        float originalSize = camera.Size;
        bool hud = world.HudLayer.Visible;
        world.HudLayer.Hide();
        view.TraceRider(false);
        var pose = view.Rider.PhotoPose();
        var fill = new DirectionalLight3D { Name = "PhotoFill", RotationDegrees = new(-22,-40,0) };
        view.AddChild(fill);
        _restorePhoto = () =>
        {
            pose(0);
            camera.Transform = original;
            MissionView3D.FrameHeight(camera,originalSize);
            world.HudLayer.Visible = hud;
            fill.QueueFree();
        };
        _photo = new Panel { Name = "PhotoPanel", Theme = _shade.Theme };
        AddChild(_photo);
        _photo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _photo.OffsetTop = -95;
        GameUi.Frame(_photo);
        var status = GameUi.Heading("PHOTO MODE    /    Save a clean image without the controls.",15);
        status.Position = new(24,12);
        _photo.AddChild(status);
        var row = new HBoxContainer { Name = "Controls", Position = new(18,43), Size = new(924,37) };
        _photo.AddChild(row);
        int yaw = 0, pitch = -13, zoom = 1, light = 0, stance = 0;
        float[] sizes = [originalSize,236,139,84];
        string[] lights = ["Natural","Ice","Amber","Lilac"];
        string[] poses = ["Live","Salute","Reach","Guard"];
        void Refresh()
        {
            var basis = Basis.FromEuler(new(Mathf.DegToRad(pitch),Mathf.DegToRad(yaw),0));
            camera.Transform = new(basis,view.Rider.Position+basis.Z*MissionView3D.RideDistance);
            MissionView3D.FrameHeight(camera,sizes[zoom]);
            fill.LightEnergy = light==0 ? 0 : .87f;
            fill.LightColor = light switch { 1 => new("8cdcff"), 2=>new("ffb465"), _=>new("db9cff") };
            pose(stance);
        }
        Button Button(string id,string name,Action click)
        {
            var b = new Button { Name = id, Text = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddChild(b);
            b.Pressed += click;
            return b;
        }
        void Cycle(string id,Func<string> caption,Action next)
        {
            Button b = null;
            b = Button(id,caption(),() => { next(); b.Text = caption(); Refresh(); });
        }
        var left = Button("Left","Turn −",() => { yaw = Math.Max(-55,yaw-5); Refresh(); });
        Button("Right","Turn +",() => { yaw = Math.Min(55,yaw+5); Refresh(); });
        Cycle("Tilt",()=> $"Tilt {pitch}°",()=> pitch = pitch<=-33 ? -3 : pitch-10);
        Cycle("Zoom",()=> $"Zoom {zoom+1}",()=> zoom = (zoom+1)%sizes.Length);
        Cycle("Pose",()=> poses[stance],()=> stance = (stance+1)%poses.Length);
        Cycle("Light",()=> lights[light],()=> light = (light+1)%lights.Length);
        var save = Button("Save","Save PNG",()=>CapturePhoto(status));
        GameUi.Primary(save);
        Button("Back","Back",ClosePhoto);
        left.GrabFocus();
        Refresh();
    }

    private async void CapturePhoto(Label status)
    {
        if (_capturing) return;
        _capturing = true;
        _photo.Hide();
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        if (!IsInstanceValid(_photo)) return;
        string filename = $"user://{(GameState.Smoke ? "smoke-photo" : "Ren-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"))}.png";
        using var image = GetViewport().GetTexture().GetImage();
        status.Text = image?.SavePng(filename)==Error.Ok ? "Saved   /   "+ProjectSettings.GlobalizePath(filename) : "Could not save photo.";
        _photo.Show();
        _photo.GetNode<Button>("Controls/Save").GrabFocus();
        _capturing = false;
    }

    private void ClosePhoto()
    {
        _restorePhoto();
        _restorePhoto = null;
        _photo.QueueFree();
        _photo = null;
        _shade.Show();
        _page.GetNode<Button>("Photo").GrabFocus();
    }
}
