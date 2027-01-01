using Godot;

public partial class PlayerController : CharacterBody2D
{
	public bool BoostersActive { get; private set; }
	public Vector2 BoosterThrust { get; private set; }
	private int _exitSteering;
	private bool _ridingCurrent;

	private void ResetBoosters()
	{
		BoostersActive = false;
		BoosterThrust = Vector2.Zero;
		_exitSteering = 0;
	}

	private void Fly(PassageTile passage, Vector2 velocity, float horizontal, float dt)
	{
		float height = passage.Position.Y + passage.LeftGroundY - Position.Y;
		if (!BoostersActive)
		{
			BreakLine();
			BoostersActive = true;
			if (_activeRail != null) ExitRail();
			CancelJumpCharge();
			_grindIntentTimeRemaining = _airRotationRamp = _airRotationRampDirection = 0;
			_sounds.Play(GameAudio.Cue.Boost,-3,1.25f);
		}
		// Steering controls the jets, while the trick clock, sockets and board
		// pivot keep running. The field levels the stance beneath a flip or grab.
		_airRotation = Mathf.RotateToward(_airRotation,0,8*dt);
		UpdateTravelIntent(horizontal,velocity.X);
		UpdateTrickState(dt,IsOnFloor());
		UpdateStrikes();
		velocity += _pendingBoostImpulse;
		_pendingBoostImpulse = Vector2.Zero;

		float drive = BoosterAcceleration * (1 + Stats["air_acceleration"] + Buff("jets"));
		if (Input.IsActionPressed(GrindAction))
		{
			BoosterThrust = -velocity.Normalized();
			velocity = velocity.MoveToward(Vector2.Zero,drive*1.7f*dt);
		}
		else
		{
			BoosterThrust = new Vector2(horizontal,Input.GetAxis("thrust_up","thrust_down")).LimitLength();
			// Only limit acceleration in the direction of thrust. A fast entry
			// retains its speed, and releasing either axis gives frictionless drift.
			float speed = GroundSpeed*1.45f*(1-Buff("shock_slow"));
			float limit = Mathf.Max(speed,Mathf.Abs(velocity.X));
			velocity.X = Mathf.Clamp(velocity.X + drive*BoosterThrust.X*dt,-limit,limit);
			velocity.Y = Mathf.Clamp(velocity.Y + drive*BoosterThrust.Y*dt,-BoosterClimbSpeed,BoosterClimbSpeed);
		}

		// Lift off automatically. Brake at the field edges without teleporting
		// a rider who entered from a high jump or changing mission gravity.
		const float clearance = 16;
		if (height < clearance) velocity.Y = Mathf.Min(velocity.Y,-52);
		else velocity.Y = Mathf.Min(velocity.Y,(height-clearance)/dt);
		float above = height-PassageTile.FlightHeight;
		velocity.Y = Mathf.Max(velocity.Y,above > 0 ? Mathf.Min(BoosterClimbSpeed,above*5) : above/dt);
		FinishRideStep(velocity,dt);
	}

	private void ApplyHorizontalMovement(ref Vector2 velocity, float inputDirection, float deltaSeconds, bool onFloor,
		float gravity, PassageTile? passage)
	{
		if (_pendingBoostImpulse != Vector2.Zero)
		{
			velocity += _pendingBoostImpulse;
			_pendingBoostImpulse = Vector2.Zero;
		}

		if (onFloor && GetParent() is ShipDeck deck && deck.SteerToStation(ref velocity.X, inputDirection, deltaSeconds))
			return;

		float slopeAcceleration = 0.0f;
		float coast = CoastDeceleration * FrictionScale;
		bool current = false;
		if (onFloor && passage is { HasPool:true })
		{
			float x = Position.X-passage.Position.X;
			current = passage.Kind == Passage.Rapids && x is >= PassageTile.CurrentStart and < PassageTile.LakeStart
				&& velocity.X > 0 && inputDirection >= 0;
			if (passage.Surface == FlowSurface.Ice && x >= passage.PoolX && x < passage.PoolEnd
				&& Mathf.Abs(Position.Y-passage.Position.Y-passage.Basin.StartY) < 2)
				coast *= IceCoastMultiplier;
		}
		if (current && !_ridingCurrent)
		{
			_sounds.Play(GameAudio.Cue.Boost,-3,1.12f);
			Boosted?.Invoke();
		}
		_ridingCurrent = current;

		if (onFloor)
		{
			var floorNormal = GetFloorNormal();
			var floorTangent = GetSlopeTangent(floorNormal);
			slopeAcceleration = floorTangent.Dot(Vector2.Down) * gravity * (SlopeGravityStrength / gravity);

			// The current pushes only downhill, and leaves pad and trick impulses intact.
			if (current)
			{
				float drive = CurrentAcceleration + Mathf.Max(0,slopeAcceleration)*(1+Stats["downhill_acceleration"]);
				velocity.X += Mathf.Min(drive*deltaSeconds,Mathf.Max(0,GroundSpeed*CurrentSpeedMultiplier-velocity.X));
			}
			// Cancel slope gravity when inputting uphill so steep ramps are climbable
			else if (Mathf.IsZeroApprox(inputDirection) || slopeAcceleration * inputDirection >= 0.0f)
			{
				// Long runs of rolling terrain otherwise add speed indefinitely.
				// Preserve faster trick and rail exits, but stop adding gravity to them.
				float limit = GroundSpeed * 1.6f;
				if (velocity.X * slopeAcceleration < 0 || Mathf.Abs(velocity.X) < limit)
					velocity.X += slopeAcceleration * deltaSeconds * (1 + (velocity.X * slopeAcceleration >= 0 ? Stats["downhill_acceleration"] : 0));
			}

			// Ramp adhesion: pushes player toward floor surface to maintain contact
			// at high speeds on steep slopes. Only vertical component is used
			// to avoid altering horizontal speed (which would speed up/slow down
			// the player on slopes regardless of travel direction).
			var tangentSpeed = Mathf.Abs(velocity.Dot(floorTangent));
			var steepness = Mathf.Abs(floorTangent.Dot(Vector2.Down));
			velocity.Y += -floorNormal.Y * tangentSpeed * steepness * RampAdhesionFactor * deltaSeconds;
		}

		float windLine = passage?.WindHeight(Position.X) ?? 0;
		bool storm = windLine > 0;
		bool tailwind = storm && passage!.Position.Y + passage.LeftGroundY - Position.Y >= windLine;
		if (tailwind && velocity.X > 0 && inputDirection >= 0)
		{
			// Catch the high current even when the rider lets go to level out.
			float room = Mathf.Max(0, GroundSpeed * TailwindSpeedMultiplier - velocity.X);
			velocity.X += Mathf.Min(CurrentAcceleration * deltaSeconds, room);
		}
		if (Mathf.IsZeroApprox(inputDirection))
		{
			if (onFloor)
			{
				velocity.X = Mathf.MoveToward(velocity.X, 0.0f, coast * deltaSeconds);
			}

			return;
		}

		var effectiveSpeed = onFloor ? GroundSpeed : MoveSpeed * (1 + (velocity.Y > 0 ? Stats["descent_speed"] : 0));
		effectiveSpeed *= 1 + MomentumBonus;
		effectiveSpeed += MoveSpeed * Buff("afterburner");
		if (HasSpeedBoost) effectiveSpeed *= _boostMultiplier;
		effectiveSpeed *= 1 - Buff("shock_slow");
		if (storm && inputDirection > 0)
			effectiveSpeed *= tailwind ? TailwindSpeedMultiplier : HeadwindSpeedMultiplier;
		var targetSpeed = inputDirection * effectiveSpeed;
		var acceleration = onFloor ? GetBoostAcceleration(GroundAcceleration) : GetBoostAcceleration(AirAcceleration) * AirControl;
		acceleration *= 1 + (onFloor ? Stats["ground_acceleration"] : Stats["air_acceleration"] + Buff("jets"));
		if (inputDirection * velocity.X < 0) acceleration *= 1 + Buff("quickshift") + Stats["reversal_acceleration"];

		if (Mathf.Abs(velocity.X) > Mathf.Abs(targetSpeed) && Mathf.Sign(velocity.X) == Mathf.Sign(inputDirection))
		{
			if (onFloor && slopeAcceleration * inputDirection > 0.0f)
			{
				return;
			}

			acceleration = coast * 0.5f * (slopeAcceleration * inputDirection < 0 ? 1 - Stats["uphill_retention"] : 1);
			if (storm && !tailwind && inputDirection > 0) acceleration = Mathf.Max(acceleration, CurrentAcceleration*.55f);
		}

		velocity.X = Mathf.MoveToward(velocity.X, targetSpeed, acceleration * deltaSeconds);
	}

	private float _edgeGrace, _jumpBuffer, _bufferedHold;

	private void UpdateJumpCharge(float deltaSeconds, bool onFloor, bool onRail)
	{
		bool supported = onFloor || onRail;
		// Preserve an existing charge over an edge. A fresh shared press in the air is a trick.
		bool pressed = Input.IsActionJustPressed("ride_jump") && (supported || !Input.IsActionJustPressed("shared_jump"));
		bool canCharge = !HasActiveTrick() && (supported || _edgeGrace > 0);
		if (supported) { _edgeGrace = 0; _lateRail = null; }
		if (!canCharge)
		{
			if (_isChargingJump) CancelJumpCharge();
			_edgeGrace = 0;
			if (pressed && !supported && Velocity.Y >= 0)
			{
				_jumpBuffer = JumpBufferSeconds;
				_bufferedHold = 0;
			}
			if (_jumpBuffer > 0 && Input.IsActionPressed("ride_jump")) _bufferedHold += deltaSeconds * (1 + Stats["ollie_charge"]);
			_jumpBuffer = Mathf.Max(0, _jumpBuffer - deltaSeconds);
			return;
		}

		if (pressed || (onFloor && _jumpBuffer > 0))
		{
			ClearQueuedTrick();
			if (_clock <= _bufferUntil) _queuedTrick = _bufferedKey;
			_bufferedKey = TrickKind.None;
			_grindIntentTimeRemaining = 0.0f;
			_isChargingJump = true;
			_jumpChargeTime = pressed ? 0 : Mathf.Min(_bufferedHold, MaxJumpHoldTime);
		}
		_jumpBuffer = _bufferedHold = 0;
		_edgeGrace = _edgeGrace > deltaSeconds + .00001f ? _edgeGrace - deltaSeconds : 0;
		if (_isChargingJump)
			_jumpChargeTime = Mathf.Min(_jumpChargeTime + deltaSeconds * (1 + Stats["ollie_charge"]), MaxJumpHoldTime);
	}

	private bool TryReleaseJump(ref Vector2 velocity, float inputDirection, bool onRail, float gravity)
	{
		// Space may have been released while the inventory paused physics.
		if (!_isChargingJump || Input.IsActionPressed("ride_jump"))
		{
			return false;
		}

		float charge = JumpCharge;
		bool fullyCharged = _jumpChargeTime >= MaxJumpHoldTime;
		_dodgeTime = Mathf.Abs(velocity.X) >= ManualMinimumSpeed ? DodgeWindowSeconds : 0;
		if (IsManual)
		{
			EndManual(linking:true);
			_exitSteering = Mathf.Sign(RideAxis());
		}
		var chargedJumpVelocity = GetChargedJumpVelocity() * Mathf.Sqrt(1 + Stats["launch_height"]);
		var late = _lateRail;
		CancelJumpCharge();

		if (onRail || late!=null)
		{
			var rail = _activeRail ?? late;
			var railSpeed = onRail ? _railSpeed : velocity.X;
			float remaining = rail?.Landing!=null ? RailRemaining : 0;
			bool transfer = rail?.Landing!=null && railSpeed>0 && charge>=RailCourse.MinCharge &&
				remaining<=RailCourse.JumpDistance+RailCourse.Early;
			var tangent = rail?.Tangent ?? new Vector2(_grindDirection, 0.0f);
			RegisterCompletedTrickName(GetInstalledTrickName(ModuleType.Ollie));
			BeginOllie();
			velocity.Y = chargedJumpVelocity - _resolvedEffects.LaunchHeightBonus;
			var launchVelocity = tangent * railSpeed;
			launchVelocity += tangent * (_grindDirection * _resolvedEffects.BurstTakeoffSpeedBonus);
			velocity.X = launchVelocity.X;
			velocity.Y += launchVelocity.Y;
			StartOllieTakeoffTilt(Mathf.Sign(launchVelocity.X));
			bool completedGrind = onRail ? ExitRail(true) : _lateCompleted;
			if (rail?.CourseLine > 0) _exitSteering = Mathf.Sign(inputDirection);
			_chain.Takeoff(Loadout?.Ollie, fullyCharged, completedGrind);
			velocity.Y *= 1 + Consume("launch");
			if (transfer)
			{
				// Account for a socket's takeoff impulse now. Applying it again
				// on the next airborne tick would overshoot the landing.
				float boost = Mathf.Clamp(velocity.X+_pendingBoostImpulse.X,rail!.BaseSpeed,rail.BaseSpeed+18);
				_pendingBoostImpulse = Vector2.Zero;
				var target = rail.Target(charge);
				var course = rail.GetParent<LevelTile>().Course;
				velocity = course.Launch(boost,gravity,charge,rail,target,GlobalPosition.X,late!=null);
				if (late?.IsSticky==true) MagneticExit?.Invoke(late.EndPoint);
				TransferLaunched?.Invoke(target,remaining is >=RailCourse.PerfectNear and <=RailCourse.PerfectFar);
			}
			return true;
		}

		RegisterCompletedTrickName(GetInstalledTrickName(ModuleType.Ollie));
		BeginOllie();
		_chain.Takeoff(Loadout?.Ollie, fullyCharged, false);
		velocity.Y = chargedJumpVelocity * (1 + Consume("launch")) - _resolvedEffects.LaunchHeightBonus;
		velocity.X = ApplyTakeoffBonus(velocity.X, inputDirection);
		StartOllieTakeoffTilt(GetRequestedDirection(inputDirection, velocity.X));
		// Ground takeoff only: rail ollies use the onRail branch above.
		EmitJumpPuff();
		return true;
	}

	private float GetChargedJumpVelocity()
	{
		if (MaxJumpHoldTime <= 0.0f)
		{
			return JumpVelocity;
		}

		var ratio = Mathf.Clamp(_jumpChargeTime / MaxJumpHoldTime, 0.0f, 1.0f);
		return Mathf.Lerp(MinimumJumpVelocity, JumpVelocity, ratio);
	}

	private float ApplyTakeoffBonus(float currentVelocityX, float inputDirection)
	{
		var direction = GetRequestedDirection(inputDirection, currentVelocityX);
		if (Mathf.IsZeroApprox(direction))
		{
			return currentVelocityX;
		}

		return currentVelocityX + (direction * _resolvedEffects.BurstTakeoffSpeedBonus);
	}

	private float GetRequestedDirection(float inputDirection, float currentVelocityX)
	{
		if (!Mathf.IsZeroApprox(inputDirection))
		{
			return Mathf.Sign(inputDirection);
		}

		if (!Mathf.IsZeroApprox(currentVelocityX))
		{
			return Mathf.Sign(currentVelocityX);
		}

		if (_travelIntentTimeRemaining > 0.0f && !Mathf.IsZeroApprox(_lastTravelDirection))
		{
			return _lastTravelDirection;
		}

		return 0.0f;
	}

	private void CancelJumpCharge()
	{
		_lateRail = null;
		_edgeGrace = _jumpBuffer = _bufferedHold = 0;
		_isChargingJump = false;
		_jumpChargeTime = 0.0f;
	}

	internal enum LandingQuality { None, Perfect, Good, OK, Bad, Fall }
	internal LandingQuality Landing { get; private set; }
	public string LastLandingGrade => Landing.ToString();
	public float LandingErrorDegrees { get; private set; }
	internal float LandingReadout { get; private set; }

	private bool RejectInvalidLanding(bool wasOnFloor, Vector2 incoming, ref Vector2 velocity)
	{
		if (wasOnFloor || IsOnFloor() == false)
		{
			return false;
		}

		if (IsFlipping && Power(TrickEffect.QuickReset) > 0 &&
			GetTrickDefinition(_activeTrick).DurationSeconds - _trickElapsed <= 0.075f * Power(TrickEffect.QuickReset))
			CompleteActiveTrick();
		// Resolve any last-frame hit at its original strength, then reset even on a failed landing.
		_airLiftUsed = false;
		_sequence.ResetRepeat();
		_sequence.ResetTurn();
		_airRotationRamp = _airRotationRampDirection = 0;
		bool finished = !HasActiveTrick();
		bool dismount = _coastToDeck && finished;
		_coastToDeck = false;
		_wall = WallLaunch = _lastWall = null;
		_wallGrace = 0;
		_dodgeTime = 0;
		// MoveAndSlide has already switched GetBoardAngle to the previous ground tilt.
		var floorAngle = GetSlopeTangent(GetFloorNormal()).Angle();
		var error = GetAngleDifference(floorAngle, _airRotation);
		float tolerance = GetLandingToleranceRadians();
		// Allow for the radian wrap at the exact grade boundaries.
		LandingErrorDegrees = Mathf.Abs(Mathf.RadToDeg(error));
		float degrees = LandingErrorDegrees-.0001f;
		// An unassisted return finishes the combo without an angle grade.
		// A wall jump, fresh trick or rail catch has already ended the coast.
		bool clean = finished && (dismount || degrees <= Mathf.RadToDeg(tolerance));
		Landing = !clean ? LandingQuality.Fall : dismount ? LandingQuality.None :
			degrees <= PerfectLandingDegrees * (1 + Stats["perfect_angle"]) ? LandingQuality.Perfect :
			degrees <= GoodLandingDegrees ? LandingQuality.Good :
			degrees <= OkLandingDegrees ? LandingQuality.OK : LandingQuality.Bad;
		bool touchdown = _sequence.Names.Count > 0 || incoming.Y > 100;
		if (dismount) LandingReadout = 0;
		else if (!clean || touchdown) LandingReadout = 1.15f;
		// Preserve the signed approach angle for the rider's follow-through.
		// The controller levels the board in UpdateGroundRotationState.
		LandingBias = clean && !dismount ? error / Mathf.Max(.001f, tolerance) : 0;
		LastLandingPerfect = Landing == LandingQuality.Perfect && _sequence.AirTricks > 0;
		Diagnostics?.Landing(error, clean);
		if (clean)
		{
			if (incoming.Y > 100)
			{
				float impact = Mathf.Clamp((incoming.Y - 100) / 480, 0, 1);
				_sounds.Touchdown(this, impact);
				TouchedDown?.Invoke(impact);
			}
			bool linked = _sequence.AirTricks >= 2;
			if (_sequence.AirTricks == 0) ManualBroken?.Invoke();
			if (dismount) StopStyle();
			else StartManual(velocity.X);
			if (GetParent() is World && touchdown && !dismount)
			{
				// A moving manual pays extra on the precise side of neutral.
				// Stationary jumps can still earn mastery, never free speed.
				float precision = Mathf.Clamp(1-LandingErrorDegrees/Mathf.Max(1,NeutralLandingDegrees),-1,1);
				if (precision < 0 || Mathf.Abs(velocity.X) >= ManualMinimumSpeed)
					ChangeMomentum(precision*LandingMomentum*(IsManual && precision>0 ? 1.5f : 1),ref velocity.X);
			}
			FinalizeSuccessfulLandingCombo();
			if (Mathf.Abs(_approachSpeed) > Mathf.Abs(velocity.X) && _approachSpeed * velocity.X >= 0)
				velocity.X += (_approachSpeed - velocity.X) * Stats["landing_retention"];
			velocity.X = RestoreMomentum(velocity.X);
			if (LastLandingPerfect)
			{
				_sounds.Play(linked ? GameAudio.Cue.Combo : GameAudio.Cue.Perfect);
				float headroom = Mathf.Max(0, GroundSpeed * 1.6f - Mathf.Abs(velocity.X));
				velocity.X += Mathf.Sign(velocity.X) * Mathf.Min(PerfectSpeedBonus * (1 + Stats["perfect_speed"]), headroom);
				ChargeUltimate(PerfectChargeBonus + Stats["perfect_charge"]);
				if (Diagnostics != null) Diagnostics.Stats.PerfectLandings++;
			}
			float bounce = Consume("bounce");
			if (bounce > 0 && Input.IsActionPressed("ride_jump"))
			{
				CancelJumpCharge();
				velocity.Y = JumpVelocity * Mathf.Min(1.3f, bounce * (1 + Stats["rebound_height"]));
			}
			Velocity = velocity;
			return false;
		}

		MissedLanding?.Invoke(IsGrabbing ? "Late grab   /   Start sooner or release earlier" :
			IsFlipping ? "Unfinished flip   /   Start earlier" :
			$"Board {Mathf.RoundToInt(Mathf.Abs(Mathf.RadToDeg(error)))}° off   /   Tilt {(error>0 ? "left" : "right")}");
		BeginRecovery(incoming, floorAngle, error);
		return true;
	}

	private void UpdateGroundRotationState()
	{
		var floorTangent = GetSlopeTangent(GetFloorNormal());
		_groundTilt = floorTangent.Angle();
		_airRotation = _groundTilt;
		_railRotationOffset = 0.0f;
	}
}
