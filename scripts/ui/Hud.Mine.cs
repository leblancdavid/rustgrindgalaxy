using Godot;

public partial class Hud
{
    private Label _mineRadio;
    private int _heardStretch = -1;
    private enum Move { Kickflip, Grind, Manual, WallRide, WallGrind, Grab }
    private static readonly string[] Moves = ["KICKFLIP","GRIND","MANUAL","WALL RIDE","WALL GRIND","GRAB"];
    private readonly bool[] _tried = new bool[Moves.Length];

    private void StartMineGuide(PlayerController rider)
    {
        _mineRadio = new Label { Name = "MineRadio", Position = new(14,12), Size = new(532,0),
            MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _mineRadio.AddThemeFontOverride("font",GameUi.Body);
        _mineRadio.AddThemeFontSizeOverride("font_size",16);
        _mineRadio.AddThemeColorOverride("font_color",GameUi.Paper);
        Lettering(_mineRadio);
        var plate = Readout();
        plate.ContentMarginTop = 6;
        plate.ContentMarginBottom = _controls.Hints ? 27 : 6;
        _mineRadio.AddThemeStyleboxOverride("normal",plate);
        _mineRadio.Resized += () => _effects.Position = new(16,_mineRadio.Size.Y+18);
        AddChild(_mineRadio);
        _mineRadio.Draw += () =>
        {
            if (!_controls.Hints) return;
            float x = 16, y = _mineRadio.Size.Y-9;
            for (int i=0;i<Moves.Length;i++)
            {
                var ink = _tried[i] ? GameUi.Mint : GameUi.Muted;
                if (_tried[i])
                    _mineRadio.DrawPolyline([new(x,y-5),new(x+4,y-1),new(x+11,y-10)],ink,2,true);
                else _mineRadio.DrawRect(new(x+1,y-9,8,8),ink,false,1);
                _mineRadio.DrawString(GameUi.Italic,new(x+16,y),Moves[i],fontSize:13,modulate:ink);
                x += 30+GameUi.Italic.GetStringSize(Moves[i],fontSize:13).X;
            }
        };
        void RefreshHints()
        {
            plate.ContentMarginBottom = _controls.Hints ? 27 : 6;
            _mineRadio.OffsetBottom = _mineRadio.OffsetTop;
            _mineRadio.QueueRedraw();
        }
        _guide.VisibilityChanged += RefreshHints;
        rider.AirCompleted += _ => MarkMove(rider.IsGrabbing ? Move.Grab : Move.Kickflip);
        rider.RailStarted += () => MarkMove(rider.ActiveRail?.Finish == GrindRail.Surface.Wall ? Move.WallGrind : Move.Grind);
        rider.WallCaught += () => MarkMove(Move.WallRide);
    }

    private void MarkMove(Move move)
    {
        if (_tried[(int)move]) return;
        _tried[(int)move] = true;
        _mineRadio.QueueRedraw();
    }

    internal void MineDeparture()
    {
        _guide.Hide();
        _objective.Text = "Signal locked   /   Beaming aboard";
        _notice.Hide();
        _remaining = 0;
    }

    private void MineTransmission(World world)
    {
        // Backtracking lets the player retry a move without replaying the story.
        if (_lastSegment <= _heardStretch) return;
        _heardStretch = _lastSegment;
        _mineRadio.Text = CampaignStory.MineRadio[_lastSegment];
        if (_lastSegment is 2 or 5) world.Sounds.Signal(world,false);
        if (_lastSegment != 2) world.Sounds.Transmission(world,_mineRadio.Text,0,0);
    }

    private string MineLesson(World world, PlayerController rider)
    {
        string Key(int i) => $"[{_controls.NameOf(i)}]";
        string jump = Key(2), grind = Key(3), flip = Key(4);
        int stretch = world.SegmentIndex;
        float x = rider.Position.X - stretch*MissionRoute.Width;
        if (rider.IsManual) MarkMove(Move.Manual);
        if (rider.IsWallRiding) return $"Wall ride   /   Press {jump} to kick off, then tap {flip} to reveal a sky rail.";
        if (rider.ActiveRail?.Finish == GrindRail.Surface.Wall)
            return $"Wall grind   /   Charge {jump}, release at the edge and hold {grind} for the next ledge.";
        if (rider.IsGrinding) return $"Grind   /   Tap {Key(0)} or {Key(1)} to center the needle. Charge {jump} to jump off.";
        if (rider.IsGrabbing) return "Nose grab   /   A tap plays the full grab. Land after Ren lets go of the board.";
        if (stretch == 4 && rider.WallLaunch != null)
            return $"Sky rail   /   Finish a high {flip} Kickflip, then hold {grind} to catch the rail.";
        if (rider.IsFlipping) return "Kickflip   /   Let go of direction to coast. Finish the flip and land level.";
        if (stretch == 3 && x > 800 || stretch == 4 && x <= RideWall.Right)
            return rider.StyleEnabled ? $"Wall ride   /   Jump at the violet arrows. Press {jump} again to kick off." :
                $"Wall ride   /   Jump toward the violet arrows. {_controls.StylePrompt} in the air to ride the wall.";
        if (stretch == 7) return $"Green pads boost speed. Ride {Key(1)} through the gate to beam up to your ship.";
        if (rider.IsManual) return $"Manual   /   Balance with {Key(0)} / {Key(1)}. Ollie to jump out. " +
            $"{(_controls.ToggleStyle ? "Tap" : "Release")} [{_controls.StyleHint}] to stop.";
        if (stretch == 1 && x > 1020 || stretch == 2 && x < 1110)
            return $"Rail grind   /   Jump, then hold {grind} on the way down to catch the rail and gain a shield.";
        if (stretch == 2 || stretch == 3)
            return $"Manual   /   {_controls.StylePrompt} while moving, then release direction and balance.";
        if (stretch == 4 || stretch == 5)
            return $"Wall grind   /   Jump toward the glowing ledges and hold {grind}. Blue marks a checkpoint.";
        if (stretch == 6)
            return x < 670 ? $"Gold pads launch you. Let go of direction and tap {Key(5)} in the air for a Nose grab." :
                $"Try {flip} then {Key(5)} in one jump. Extract on your first mission to keep a Nose grab.";
        if (rider.JumpCharge > 0)
            return rider.JumpCharge < .98f ? $"Hold {jump} to charge your ollie   {rider.JumpCharge:0%}" :
                $"Release {jump} to jump. Let go of direction to coast, then tap {flip} in the air.";
        if (!rider.IsOnFloor() && rider.Velocity.Y < 0)
            return $"Tap {flip} for a Kickflip. Finishing it fires Ice Lance.";
        if (stretch == 0 && x < 450)
            return $"Ride {Key(1)} toward the crystals. They pull in as you pass. Try the moves in any order.";
        if (stretch == 0)
            return $"Ollie   /   Hold {jump} to charge. Release to jump. Let go of direction to coast or steer to rotate.";
        return $"Kickflip   /   Charge {jump}, release, then tap {flip} in the air to fire Ice Lance.";
    }
}
