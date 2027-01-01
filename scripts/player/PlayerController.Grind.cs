using Godot;

public partial class PlayerController : CharacterBody2D
{
	internal event System.Action<float>? RailTravelled;
	internal event System.Action<GrindRail,bool> TransferLaunched;
	internal event System.Action<Vector2> MagneticExit;
	public bool StickyGrind => _activeRail?.IsSticky == true;
	public int CourseLine => _activeRail?.CourseLine ?? 0;
	public bool TransferAhead => _activeRail?.Landing != null && _railSpeed>0;
	public bool OnHighRoad => _activeRail?.Upper == true;
	private GrindRail? _lateRail;
	private bool _lateCompleted;
	internal GrindRail? LandingPreview => TransferAhead && RailRemaining<=RailCourse.ChargeDistance
		? _activeRail!.Target(JumpCharge) : _edgeGrace>0 ? _lateRail?.Target(JumpCharge) : null;
	public float RailRemaining
	{
		get
		{
			if (_activeRail is not { } rail) return 0;
			bool forward = _railSpeed >= 0;
			float distance = (forward ? 1-_railProgress : _railProgress)*rail.Length;
			for (var next = forward ? rail.NextRail : rail.PrevRail; next != null; next = forward ? next.NextRail : next.PrevRail)
				distance += next.Length;
			return distance;
		}
	}
	private bool TravellingRail => IsGrinding && Mathf.Abs(_railSpeed) >= MinimumRailEntrySpeed;

	private bool CanStartGrinding(bool wasOnFloor)
	{
		if (wasOnFloor)
		{
			return false;
		}

		var grindHeld = Input.IsActionPressed(GrindAction);
		var grindBuffered = _grindIntentTimeRemaining > 0.0f;

		if ((!grindHeld && !grindBuffered) || _railAttachCooldownRemaining > 0.0f)
		{
			return false;
		}

		if (HasActiveTrick())
		{
			return false;
		}

		if (_isChargingJump)
		{
			return false;
		}

		if (IsRigInvertedForGrindEntry())
		{
			return false;
		}

		return true;
	}

	// The entry tolerance is measured against the rail slope, which on steep
	// ramps (up to 60 degrees) could still leave the whole rig past vertical.
	// Block entry whenever the transition or body tilt points the head back down.
	private bool IsRigInvertedForGrindEntry()
	{
		var rigAngle = NormalizeAngle(Rotation + _visualContainer.Rotation);

		if (Mathf.Abs(rigAngle) > Mathf.DegToRad(MaxGrindEntryUprightDegrees))
		{
			return true;
		}

		return Mathf.Abs(NormalizeAngle(rigAngle + _visual.Rotation)) > Mathf.DegToRad(MaxGrindEntryUprightDegrees);
	}

	private void EnterRail(GrindRail rail, float travelDirection, float railProgress)
	{
		var newGrind = _activeRail == null;
		if (IsManual) EndManual();
		// Captured before the _activeRail swap so junctions score against the rail being departed.
		var entryAngleDiff = GetAngleDifference(rail.Angle, GetBoardAngle());
		var entryRatio = Mathf.Clamp(Mathf.Abs(entryAngleDiff) / Mathf.Max(Mathf.DegToRad(GrindEntryToleranceDegrees), 0.0001f), 0.0f, 1.0f);
		var entryCurve = Mathf.Sign(entryAngleDiff) * Mathf.Pow(entryRatio, GrindEntryBalanceCurvePower);
		// Air entries seed the needle off-center toward the over-rotation side
		// (maxRatio keeps headroom so entry itself can't insta-fail); junctions
		// keep the live balance and just get a small jerk in the turn direction.
		if (_activeRail != null)
		{
			_sounds?.RailJoint(rail.RenderedFinish, _railSpeed);
			_balanceValue = Mathf.Clamp(
				_balanceValue + entryCurve * BalanceMaxOffset * JunctionBalanceJerkRatio * (1 + Stats["joint_shift"]),
				-BalanceMaxOffset,
				BalanceMaxOffset);
		}
		else
		{
			_balanceValue = entryCurve * BalanceMaxOffset * GrindEntryBalanceMaxRatio;
		}

		_activeRail = rail;
		if (rail.HasTraction) _balanceValue = 0;
		ClearQueuedTrick();
		if (newGrind)
		{
			_airLiftUsed = false;
			_sequence.ResetTurn();
			_airRotationRamp = _airRotationRampDirection = 0;
			_coastToDeck = false;
			WallLaunch = null;
			_dodgeTime = 0;
			// Keep a held press from the final moments of a descending transfer.
			// A released tap must never kick the board off a fresh catch.
			float held = rail.Landing!=null && _jumpBuffer>0 && Input.IsActionPressed("ride_jump")
				? _bufferedHold : 0;
			CancelJumpCharge();
			if (held>0)
			{
				_isChargingJump = true;
				_jumpChargeTime = Mathf.Min(held,MaxJumpHoldTime);
			}
			_struck.Clear();
			_olliePending = false;
			PublishTrickStart(GetInstalledTrickName(ModuleType.Grind));
			_grabPending = _flipPending = false;
		}
		_railRotationOffset = 0.0f;
		_grindIntentTimeRemaining = 0.0f;
		_balanceDriftWobble = 1.0f;
		_balanceDriftWobbleTimer = 0.1f;
		_balanceNoiseTimer = 0.0f;
		if (_balanceIndicator != null)
		{
			_balanceIndicator.Visible = true;
			_balanceArrow.Position = new Vector2(_balanceValue / Mathf.Max(BalanceMaxOffset, 0.01f) * BalanceIndicatorWidth * 0.5f, 0.0f);
		}
		_grindDirection = Mathf.Sign(travelDirection);

		if (Mathf.IsZeroApprox(_grindDirection))
		{
			_grindDirection = 1.0f;
		}

		_railProgress = Mathf.Clamp(railProgress, 0.0f, 1.0f);
		var tangentSpeed = Velocity.Dot(rail.Tangent);
		var playerSpeed = Velocity.Length();

		if (rail.HasTraction && Mathf.Abs(Velocity.X)>15)
			_grindDirection = Mathf.Sign(Velocity.X);
		else if (!Mathf.IsZeroApprox(tangentSpeed))
		{
			_grindDirection = Mathf.Sign(tangentSpeed);
		}

		_railSpeed = Mathf.Max(Mathf.Abs(tangentSpeed), playerSpeed * MinGrindEntrySpeedTransfer);

		if (_railSpeed < MinimumRailEntrySpeed)
		{
			_railSpeed = MinimumRailEntrySpeed;
		}

		if (newGrind && _railSpeed < MaxRailSpeed)
			_railSpeed = Mathf.Min(MaxRailSpeed, _railSpeed + _resolvedEffects.RailSpeedBonus +
				Mathf.Max(0, playerSpeed - _railSpeed) * Stats["rail_retention"]);
		_railSpeed *= _grindDirection;
		_railSpeed = RestoreMomentum(_railSpeed);
		var boardRotation = GetRailBoardAngle(rail);
		var boardOffset = _boardContact.Position.Rotated(boardRotation);
		GlobalPosition = rail.GetPointAtProgress(_railProgress) - boardOffset;
		// Total visual rotation lives on Rotation while grinding and on
		// _visualContainer while airborne; sum them so air entries keep the
		// player's actual pose instead of snapping upright for a beat.
		_railTransitionVisualRotation = NormalizeAngle(Rotation + _visualContainer.Rotation - boardRotation);
		_railTransitionTimer = RailTransitionSmoothDuration;
		Rotation = boardRotation;
		_visualContainer.Rotation = _railTransitionVisualRotation;
		Velocity = rail.Tangent * _railSpeed;
		if (newGrind)
		{
			RailStarted?.Invoke();
			_railSpeed *= 1 + Stats["grind_speed"];
			if (rail.CourseLine > 0)
			{
				// Boost on capture, once per separate line, never at a joint.
				ApplyGrindBoost(1.2f,.65f,Mathf.Max(0,rail.BaseSpeed-Mathf.Abs(_railSpeed)),1.3f);
			}
			_balanceValue *= 1 - Mathf.Min(.9f, Consume("center"));
			StartRailEffects();
			FireSlot(ModuleType.Grind, TrickTrigger.OnStart);
			StartChannel(ModuleType.Grind);
		}
	}

	private bool ExitRail(bool jumping = false, bool failed = false)
	{
		_onPrismLine = false;
		bool completed = !failed && _channelTime >= TrickSeconds(ModuleType.Grind);
		if (jumping && StickyGrind) MagneticExit?.Invoke(RailPivot);
		if (_activeRail is { CourseLine:>0, IsWorn:true, IsCollapsed:false } brittle)
		{
			brittle.Collapse();
			_sounds?.Play(GameAudio.Cue.Snap);
		}
		if (!failed) _sounds?.Play(GameAudio.Cue.Leave);
		if (failed)
		{
			_grindIntentTimeRemaining = 0;
			_chain.Clear();
			BreakLine();
		}
		StopChannel();
		BreakNearby(Power(TrickEffect.FurnaceExit));
		ControlFor(0.55f * Power(TrickEffect.GlideTransfer));
		if (!jumping)
		{
			ControlFor(0.45f * Power(TrickEffect.CoolflowRecovery));
			Guard(0.35f * Power(TrickEffect.CoolflowRecovery));
		}
		_airRotation = GetBoardAngle();
		_activeRail = null;
		if (completed)
		{
			// The board can ride bare rails without a technique installed.
			RailCompleted?.Invoke(Host(ModuleType.Grind)?.Trick==null ? -1 : StyleId(ModuleType.Grind));
			RegisterCompletedTrickName(GetInstalledTrickName(ModuleType.Grind));
			FireSlot(ModuleType.Grind, TrickTrigger.OnComplete);
		}
		_normal.Source = null;
		_railSpeed = 0.0f;
		_railAttachCooldownRemaining = RailAttachCooldownSeconds;
		_railRotationOffset = 0.0f;
		_grindElapsedTime = 0.0f;
		_balanceValue = 0.0f;
		_balanceDriftWobble = 1.0f;
		_balanceDriftWobbleTimer = 0.0f;
		_railTransitionTimer = 0.0f;
		if (_balanceIndicator != null)
		{
			_balanceIndicator.Visible = false;
		}
		Rotation = 0.0f;
		return completed;
	}

	internal bool NearRailEnd()
	{
		if (_activeRail is not { } rail || Mathf.Abs(_railSpeed)<30) return false;
		bool forward = _railSpeed>0;
		float distance = (forward ? 1-_railProgress : _railProgress)*rail.Length;
		return distance<Mathf.Abs(_railSpeed)*.34f && !TryFindConnectingRail(rail,forward ? 1 : -1,out _,out _);
	}

	private void FinishRideStep(Vector2 velocity, float deltaSeconds, bool alreadyMoved = false)
	{
		Velocity = velocity;
		if (!alreadyMoved) MoveAndSlide();
		// A low rail or fast wall descent can reach the deck in this same
		// step. The next physics tick would already consider us grounded.
		if (!IsGrinding && IsOnFloor())
		{
			if (_coastToDeck)
			{
				_landingSpeed = velocity.Y;
				var landed = Velocity;
				if (!RejectInvalidLanding(false, velocity, ref landed)) UpdateGroundRotationState();
			}
			else
			{
				_airLiftUsed = false;
				_sequence.ResetRepeat();
				if (AirFlips > 0) FinalizeSuccessfulLandingCombo();
			}
		}
		_previousBoardContactPoint = GetRailContactPoint();
		UpdateVisualRotation(deltaSeconds, GetTargetRotation());
		UpdateBoardAnimationTilt(deltaSeconds);
	}

	private void HandleGrinding(ref Vector2 velocity, float inputDirection, float deltaSeconds, float gravity)
	{
		var maxTransitions = 16;

		for (var transitionCount = 0; transitionCount < maxTransitions; transitionCount++)
		{
			var rail = _activeRail!;

			if (TryReleaseJump(ref velocity, inputDirection, true, gravity))
			{
				return;
			}

			float strain = rail.Strain;
			if (transitionCount == 0 && !rail.GrindThrough(deltaSeconds / (1 + Stats["rail_durability"])))
			{
				_sounds?.Play(GameAudio.Cue.Snap);
				velocity = rail.Tangent * _railSpeed;
				velocity.Y = Mathf.Max(velocity.Y, 50f);
				ExitRail(failed: true);
				return;
			}
			if (strain < .61f && rail.Strain >= .61f) _sounds?.Play(GameAudio.Cue.Creak);

			_grindElapsedTime += deltaSeconds;
			if (rail.HasTraction) _balanceValue = 0;
			else UpdateGrindBalance(deltaSeconds, inputDirection);

			if (Mathf.Abs(_balanceValue) >= BalanceMaxOffset - 0.001f)
			{
				DismountRail(ref velocity, rail, inputDirection);
				return;
			}

			if (Mathf.IsZeroApprox(_grindDirection))
			{
				_grindDirection = 1.0f;
			}

			if (Mathf.Abs(_railRotationOffset) > GetLandingToleranceRadians())
			{
				velocity = rail.Tangent * _railSpeed;
				ExitRail(failed: true);
				return;
			}

			var downhillAcceleration = rail.Tangent.Dot(Vector2.Down) * gravity * (RailGravityStrength / gravity);
			_railSpeed += downhillAcceleration * deltaSeconds;
			var friction = HasGrindBoost ? RailFriction / _boostAccelMultiplier : RailFriction;
			_railSpeed = Mathf.MoveToward(_railSpeed, 0.0f, friction * deltaSeconds * FrictionScale);
			_railSpeed += _balanceValue * BalancePhysicsForce * deltaSeconds;
			var maxRailSpeed = RailSpeedLimit * (1 + MomentumBonus) + MaxRailSpeed * Buff("afterburner");
			if (HasGrindBoost) maxRailSpeed *= _boostMultiplier;
			if (rail.Mineral==MineralType.Solar)
			{
				// Accelerate along the grind. The existing exit and ollie paths
				// inherit that velocity, without a second impulse or a pad timer.
				maxRailSpeed = Mathf.Max(maxRailSpeed,1.2f*RailSpeedLimit*(1+MomentumBonus));
				_railSpeed += _grindDirection*SolarAcceleration*deltaSeconds;
			}
			_railSpeed = Mathf.Clamp(_railSpeed, -maxRailSpeed, maxRailSpeed);
			if (rail.HasTraction)
			{
				// Keep traction through climbs. Powered transfers govern downhill
				// speed too, leaving time to charge the next jump even after a dive.
				float limit = rail.CourseLine > 0 ? rail.BaseSpeed+30 : maxRailSpeed;
				_railSpeed = _grindDirection*Mathf.Clamp(_railSpeed*_grindDirection,rail.BaseSpeed,limit);
			}
			float from = _railProgress;
			_railProgress += (_railSpeed * deltaSeconds) / Mathf.Max(rail.Length, 0.001f);
			TravelRail(Mathf.Abs(Mathf.Clamp(_railProgress, 0, 1) - from) * rail.Length);

			if (_railProgress <= 0.0f || _railProgress >= 1.0f)
			{
				float overshoot = (_railProgress - Mathf.Clamp(_railProgress, 0, 1)) * rail.Length;
				_railProgress = Mathf.Clamp(_railProgress, 0.0f, 1.0f);

				float transitionDir = Mathf.Sign(_railSpeed);
				if (Mathf.IsZeroApprox(transitionDir))
					transitionDir = _grindDirection;
				if (TryFindConnectingRail(rail, transitionDir, out var nextRail, out var nextProgress))
				{
					_grindElapsedTime *= BalanceComboRecovery;
					if (nextRail == rail.NextRail || nextRail == rail.PrevRail)
					{
						// The frame's movement is already integrated. Carry only the distance past the joint.
						float speed = _railSpeed;
						EnterRail(nextRail, transitionDir, nextProgress + overshoot / nextRail.Length);
						_railSpeed = speed;
						TravelRail(Mathf.Abs(_railProgress - nextProgress) * nextRail.Length);
						Velocity = velocity = nextRail.Tangent * _railSpeed;
						return;
					}
					EnterRail(nextRail, transitionDir, nextProgress);
					continue;
				}

				var boardRotation = GetRailBoardAngle(rail);
				var boardOffset = _boardContact.Position.Rotated(boardRotation);
				GlobalPosition = rail.GetPointAtProgress(_railProgress) - boardOffset;
				velocity = rail.Tangent * _railSpeed;
				if (rail.CourseLine>0) _exitSteering = Mathf.Sign(inputDirection);
				bool charged = TransferAhead && _isChargingJump && JumpCharge>=RailCourse.MinCharge;
				bool completed = ExitRail();
				if (charged)
				{
					_lateRail = rail;
					_lateCompleted = completed;
					_edgeGrace = RailCourse.LateSeconds;
				}
				return;
			}

			var currentBoardRotation = GetRailBoardAngle(rail);
			var currentBoardOffset = _boardContact.Position.Rotated(currentBoardRotation);
			GlobalPosition = rail.GetPointAtProgress(_railProgress) - currentBoardOffset;
			velocity = rail.Tangent * _railSpeed;
			break;
		}
	}

	private void TravelRail(float distance)
	{
		if (_activeRail is { Mineral: { } mineral } rail && distance>0 &&
			(mineral!=MineralType.Verdant || Life<Capacity) && rail.AdvanceMineral(distance))
			PulseMineral(rail,mineral);
		// The final fraction of a span can trigger a shot just before ExitRail.
		if (TravellingRail && _normal.Item?.Active.Mode == DuringMode.Distance)
			RunChannel(0, distance);
		if (distance > 0 && GetParent() is World)
			ChangeMomentum(distance*.01f*RailMomentumPer100*VisualForm(ModuleType.Grind).Difficulty,ref _railSpeed);
		RailTravelled?.Invoke(distance);
	}

	private void UpdateGrindIntent()
	{
		if (Input.IsActionJustReleased(GrindAction))
		{
			_grindIntentTimeRemaining = GrindIntentSeconds * (1 + Stats["trick_buffer"]);
		}
	}

	private void UpdateTravelIntent(float inputDirection, float currentVelocityX)
	{
		if (!Mathf.IsZeroApprox(inputDirection))
		{
			_lastTravelDirection = Mathf.Sign(inputDirection);
			_travelIntentTimeRemaining = TravelIntentMemorySeconds;
			return;
		}

		if (Mathf.Abs(currentVelocityX) >= 20.0f)
		{
			_lastTravelDirection = Mathf.Sign(currentVelocityX);
			_travelIntentTimeRemaining = TravelIntentMemorySeconds;
		}
	}

	private bool TryStartBufferedGrinding(Vector2 fromBoardContactPoint, Vector2 toBoardContactPoint, ref Vector2 velocity, float inputDirection, float deltaSeconds, float gravity, bool wasOnFloor)
	{
		// Only the flat lead-in to a powered crossing offers a ground mount.
		// All other spans require an air catch.
		if (wasOnFloor && Input.IsActionPressed(GrindAction) && !_isChargingJump && !IsRecovering &&
			GetParent() is World ride && ride.ActiveLevel.TileGenerator.ActiveTiles[ride.SegmentIndex].CourseEntry is { } start &&
			!start.IsCollapsed && GlobalPosition.X >= start.StartPoint.X && GlobalPosition.X < start.EndPoint.X && velocity.X>0 &&
			CanStartGrinding(false))
		{
			EnterRail(start,1,start.GetProgressAtPoint(GlobalPosition));
			HandleGrinding(ref velocity,inputDirection,deltaSeconds,gravity);
			return true;
		}
		if (CanStartGrinding(wasOnFloor) == false)
		{
			return false;
		}

		if (TryFindGrindRail(fromBoardContactPoint, toBoardContactPoint, out var rail, out var railProgress) == false)
		{
			return false;
		}

		if (IsWithinGrindEntryTolerance(rail!.Angle) == false)
		{
			return false;
		}

		EnterRail(rail!, ResolveGrindDirection(rail!, inputDirection, velocity), railProgress);
		HandleGrinding(ref velocity, inputDirection, deltaSeconds, gravity);
		return true;
	}

	private bool TryFindGrindRail(Vector2 fromBoardContactPoint, Vector2 toBoardContactPoint, out GrindRail? rail, out float railProgress)
	{
		rail = null;
		railProgress = 0.0f;

		float snap = 1 + Stats["rail_snap"] + Buff("rail_magnet");
		float extra = Velocity.Y > 0 && Input.IsActionPressed(GrindAction) ? RailCatchExtraPixels : 0;
		// Don't catch the underside of High Road on the way out of its lower lane.
		bool CanCatch(GrindRail span) => !span.Upper || GetParent() is not World { TransferTarget: { Upper:false } };
		if (_nearbyRail != null && CanCatch(_nearbyRail) && _nearbyRail.TryGetSweepSnap(fromBoardContactPoint, toBoardContactPoint, out railProgress, snap, extra))
		{
			rail = _nearbyRail;
			return true;
		}

		foreach (var node in GetTree().GetNodesInGroup(GrindRail.RailGroupName))
		{
			if (node is not GrindRail candidate || candidate == _nearbyRail || !CanCatch(candidate))
			{
				continue;
			}

			if (candidate.TryGetSweepSnap(fromBoardContactPoint, toBoardContactPoint, out railProgress, snap, extra))
			{
				rail = candidate;
				return true;
			}
		}

		return false;
	}

	private float ResolveGrindDirection(GrindRail rail, float inputDirection, Vector2 currentVelocity)
	{
		var requestedDirection = GetRequestedDirection(inputDirection, currentVelocity.X);

		if (!Mathf.IsZeroApprox(requestedDirection))
		{
			return requestedDirection;
		}

		var tangentVelocity = currentVelocity.Dot(rail.Tangent);
		if (!Mathf.IsZeroApprox(tangentVelocity))
		{
			return Mathf.Sign(tangentVelocity);
		}

		var downhillDirection = rail.GetDownhillSign();
		if (!Mathf.IsZeroApprox(downhillDirection))
		{
			return downhillDirection;
		}

		return 1.0f;
	}

	private bool TryFindConnectingRail(GrindRail current, float direction, out GrindRail? nextRail, out float nextProgress)
	{
		nextRail = null;
		nextProgress = 0.0f;

		var searchPoint = direction > 0 ? current.EndPoint : current.StartPoint;

		var linked = direction >= 0 ? current.NextRail : current.PrevRail;
		if (linked != null && !linked.IsCollapsed)
		{
			var angleDiff = Mathf.Abs(current.Tangent.AngleTo(linked.Tangent));
			if (angleDiff <= Mathf.DegToRad(90.0f))
			{
				nextProgress = direction >= 0 ? 0.0f : 1.0f;
				nextRail = linked;
				return true;
			}
		}

		foreach (var node in GetTree().GetNodesInGroup(GrindRail.RailGroupName))
		{
			if (node is not GrindRail candidate || candidate == current)
				continue;

			if (candidate.TryGetSnapProgress(searchPoint, out nextProgress))
			{
				var angleDiff = Mathf.Abs(current.Tangent.AngleTo(candidate.Tangent));
				if (angleDiff > Mathf.DegToRad(90.0f))
					continue;

				nextRail = candidate;
				return true;
			}
		}

		return false;
	}

	private Vector2 GetRailContactPoint()
	{
		return _boardContact.GlobalPosition;
	}
}
