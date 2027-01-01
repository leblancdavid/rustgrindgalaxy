using Godot;

public partial class World
{
    internal RideStyle CurrentStyle => _mission.Style;
    private float _grindPulse, _edgeCheck;
    private float _stop, _slow;
    private double _speed = 1;
    private bool _slowing, _hitPending, _rodeSurface;
    internal bool RodeSurface => _rodeSurface;
    internal bool FirstRailBoost { get; private set; }
    private void WireStyle()
    {
        var settings = _gameState.Settings;
        var style = _mission.Style;
        Player.TravelReset += style.ResetTravel;
        Player.TravelReset += EndCrossing;
        Player.HullImpact += hit => { if (hit.Through>0) _cleanCrossing = false; };
        Player.MagneticExit += _ => settings.BoardPulse(.48f,.09f,.085f);
        Player.TransferLaunched += (target,perfect) =>
        {
            TransferTarget = target;
            _perfectTransfer = perfect;
            _transferTrick = false;
        };
        Player.ManualBroken += style.BreakManual;
        Player.Dodged += () =>
        {
            HudLayer.Style("PERFECT DODGE   /   Speed boost",GameUi.Mint);
            Sounds.Play(GameAudio.Cue.Perfect,-3,1.22f);
            settings.BoardPulse(.27f,.19f,.1f);
        };
        Player.WallCaught += () =>
        {
            HudLayer.Style("WALL RIDE",GameUi.Cyan);
            settings.BoardPulse(.16f,.21f,.12f);
            if (settings.Hints && !InMine) HudLayer.Notify($"Jump again [{settings.NameOf(2)}]   ·   Finish a high trick for the sky rail",1.7f);
        };
        Player.WallKicked += () => settings.BoardPulse(.54f,.13f,.13f);
        Player.Boosted += () => settings.BoardPulse(.68f,.16f,.18f);
        Player.TouchedDown += weight =>
        {
            EndCrossing();
            // The automatic drop into a mission has a physical touchdown,
            // but no jump to grade. Trick receipts have their own event.
            if (_rodeSurface && style.Chain==0 && Player.Landing!=PlayerController.LandingQuality.None)
                HudLayer.Landing(Player);
            float heavy = Mathf.SmoothStep(.58f,1,weight);
            settings.BoardPulse(.09f+.14f*heavy,.11f+.37f*weight+.17f*heavy,.055f+.045f*weight+.045f*heavy,
                weight>.58f ? GameSettings.Pulse.Landing : GameSettings.Pulse.Ride);
            if (weight>.58f) _view?.Kick(weight*2.5f);
        };
        Player.MissedLanding += text => HudLayer.Landing(Player,settings.Hints ? text : "");
        Player.AirFlipped += name =>
        {
            HudLayer.Style($"{name}   /   ×{Player.AirFlips+1} active power",GameUi.Amber,airFlip:true);
            Sounds.Play(GameAudio.Cue.Catch,-3,1.2f);
            settings.BoardPulse(.16f,.24f,.08f);
        };
        Player.AirCompleted += id =>
        {
            if (TransferTarget!=null) _transferTrick = true;
            var text = style.Complete(id);
            HudLayer.Style(text,style.Chain>1 ? GameUi.Amber : GameUi.Cyan);
            Sounds.Chain(style.Chain);
            if (Player.WallLaunch?.Reveal(Player.GlobalPosition) == true)
            {
                _view?.RevealSkyRail(Player.WallLaunch.Rail);
                Sounds.Play(GameAudio.Cue.Ready,-2,1.27f);
                HudLayer.Notify(settings.Hints ? $"Sky rail open   /   Hold [{settings.NameOf(3)}] to grind" : "Sky rail open");
            }
        };
        Player.ComboCleared += style.Clear;
        Player.RailStarted += () =>
        {
            style.StartRail();
            _grindPulse = 0;
            if (Player.StickyGrind)
            {
                _grindPulse = .19f;
                Sounds.Play(GameAudio.Cue.Catch,4,.76f);
                Sounds.Play(GameAudio.Cue.Shock,-7,1.42f);
                settings.BoardPulse(.26f,.57f,.12f);
            }
            CatchTransfer(Player.ActiveRail);
        };
        Player.RailTravelled += distance =>
        {
            bool longGrind = style.Grind(distance);
            if (Player.ActiveRail is { } rail && rail.GetParent() is LevelTile tile &&
                tile.Wall?.Claim(rail,style.RailDistance) == true)
            {
                Player.ApplyGrindBoost(1.3f,1.2f,55);
                CollectMineral(_mission.PrimaryMineral,3);
                string reward = _mission.Practice ? "" : $"   ·   +3 {_mission.PrimaryMineral}";
                HudLayer.Notify($"Sky rail   /   Speed boost{reward}");
            }
            if (!longGrind) return;
            if (_mission.Opening && !FirstRailBoost && !_mission.Practice)
            {
                FirstRailBoost = true;
                Player.ApplyGrindBoost(1.3f,1.2f,55);
                HudLayer.Notify("First long grind   /   Speed boost!",1.5f);
            }
            HudLayer.Style($"LONG GRIND   /   {RideUnits.Distance(RideStyle.LongGrind)}",GameUi.Amber);
            Sounds.Landed(2,true);
            Sounds.Play(GameAudio.Cue.Combo,pitch:1.2f);
        };
        Player.RailCompleted += id =>
        {
            int distance = style.FinishRail(id);
            if (distance>0) HudLayer.Style($"{(id<0 ? "Grind" : StyleRecords.Name(id))}   /   {RideUnits.Distance(distance)}",
                distance>=RideStyle.LongGrind ? GameUi.Amber : GameUi.Cyan);
        };
        Player.DamageDealt += (enemy,_,amount,left,max,_,critical,periodic,_) =>
        {
            if (periodic || _mission.Practice || Player.IsDead || _missionComplete || TimedOut) return;
            if (!Player.IsOnFloor() || Player.IsGrinding) style.Hit();
            if (critical || amount>=25)
            {
                _view?.Kick(1.6f);
                settings.BoardPulse(critical ? .4f : .24f,critical ? .22f : .14f,.07f,GameSettings.Pulse.Strike);
            }
            if (left<=0 && (critical || amount>=25 && amount*2>=max) && enemy!=ActiveLevel.Boss)
                FinishBlow(false);
        };
    }

    private void RideFeedback(float dt)
    {
        if (_inventoryOpen || _missionComplete || TimedOut || !Player.CanProcess()) return;
        _mission.Style.Tick(Player,dt);
        if (Player.IsDead) return;
        if (!_rodeSurface) _rodeSurface = Player.IsOnFloor() || Player.IsGrinding || Player.IsWallRiding;
        var settings = _gameState.Settings;
        if (Player.IsGrinding && (_grindPulse-=dt)<=0)
        {
            _grindPulse = .14f;
            if (Player.StickyGrind) settings.BoardPulse(.07f,.11f,.075f,GameSettings.Pulse.Grind);
            else settings.BoardPulse(.18f,.025f,.055f,GameSettings.Pulse.Grind);
        }
        if (!settings.Hints) { HudLayer.Edge(""); return; }
        if ((_edgeCheck-=dt)>0) return;
        _edgeCheck = .075f;
        string edge = "";
        if (Player.IsGrinding)
        {
            if (Player.NearRailEnd() && !Player.TransferAhead) edge = "RAIL END";
        }
        else if (Player.IsOnFloor() && Mathf.Abs(Player.Velocity.X)>45 &&
            ActiveLevel.TileGenerator.ActiveTiles[SegmentIndex] is { } tile &&
            (tile.CrossingHint.Length>0 || tile is PassageTile { NaturalGround:false }))
        {
            // Probe actual support at gaps and moving passages. The steepest
            // runout changes 131 px over 100 px; the smallest drop is 200 px.
            var p = Player.GlobalPosition + Vector2.Right*Mathf.Clamp(Player.Velocity.X*.32f,-100,100);
            using var ray = PhysicsRayQueryParameters2D.Create(p+Vector2.Up*144,p+Vector2.Down*144,1,[Player.GetRid()]);
            if (GetWorld2D().DirectSpaceState.IntersectRay(ray).Count==0) edge = "DROP AHEAD";
        }
        HudLayer.Edge(edge);
    }

    // Count unscaled seconds. An interruption or scene change always returns
    // ownership of the engine clock before a menu or another scene starts.
    private void FinishBlow(bool guardian)
    {
        if (_gameState.Settings.ReducedMotion || _missionComplete || _inventoryOpen || TimedOut ||
            _slowing && !guardian) return;
        if (!_slowing) _speed = Engine.TimeScale;
        _slowing = true;
        _stop = guardian ? .055f : .033f;
        _slow = guardian ? .32f : 0;
        _view?.Kick(guardian ? 3 : 1.9f);
        _hitPending = true;
    }
    private void FinishImpact(float dt)
    {
        if (!_slowing) return;
        // This frame's delta still uses the previous time scale.
        if (_hitPending) { _hitPending = false; Engine.TimeScale = _speed*.08; return; }
        float real = dt/(float)Mathf.Max(Engine.TimeScale,.001);
        if (_gameState.Settings.ReducedMotion || Player.IsDead) { RestoreSpeed(); return; }
        if ((_stop-=real)>0) return;
        if ((_slow-=real)<=0) { RestoreSpeed(); return; }
        Engine.TimeScale = _speed*Mathf.Lerp(.32f,1,1-Mathf.SmoothStep(0,.32f,_slow));
    }
    private void RestoreSpeed()
    {
        if (_slowing) Engine.TimeScale = _speed;
        _slowing = false;
    }
}
