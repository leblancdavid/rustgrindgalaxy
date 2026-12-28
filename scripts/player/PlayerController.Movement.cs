using Godot;

public partial class PlayerController : CharacterBody2D
{
	private void ApplyHorizontalMovement(ref Vector2 velocity, float inputDirection, float deltaSeconds, bool onFloor, float gravity)
	{
		if (_pendingBoostImpulse != Vector2.Zero)
		{
			velocity += _pendingBoostImpulse;
			_pendingBoostImpulse = Vector2.Zero;
		}

		float slopeAcceleration = 0.0f;

		if (onFloor)
		{
			var floorNormal = GetFloorNormal();
			var floorTangent = GetSlopeTangent(floorNormal);
			slopeAcceleration = floorTangent.Dot(Vector2.Down) * gravity * (SlopeGravityStrength / gravity);

			// Cancel slope gravity when inputting uphill so steep ramps are climbable
			if (Mathf.IsZeroApprox(inputDirection) || slopeAcceleration * inputDirection >= 0.0f)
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

		if (Mathf.IsZeroApprox(inputDirection))
		{
			if (onFloor)
			{
				velocity.X = Mathf.MoveToward(velocity.X, 0.0f, CoastDeceleration * deltaSeconds * FrictionScale);
			}

			return;
		}

		var effectiveSpeed = onFloor ? GroundSpeed : MoveSpeed * (1 + (velocity.Y > 0 ? Stats["descent_speed"] : 0));
		effectiveSpeed += MoveSpeed * Buff("afterburner");
		if (HasSpeedBoost) effectiveSpeed *= _boostMultiplier;
		effectiveSpeed *= 1 - Buff("shock_slow");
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

			acceleration = CoastDeceleration * 0.5f * FrictionScale * (slopeAcceleration * inputDirection < 0 ? 1 - Stats["uphill_retention"] : 1);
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
		if (supported) _edgeGrace = 0;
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

	private bool TryReleaseJump(ref Vector2 velocity, float inputDirection, bool onRail)
	{
		// Space may have been released while the inventory paused physics.
		if (!_isChargingJump || Input.IsActionPressed("ride_jump"))
		{
			return false;
		}

		bool fullyCharged = _jumpChargeTime >= MaxJumpHoldTime;
		var chargedJumpVelocity = GetChargedJumpVelocity() * Mathf.Sqrt(1 + Stats["launch_height"]);
		CancelJumpCharge();

		if (onRail)
		{
			var rail = _activeRail;
			var railSpeed = _railSpeed;
			var tangent = rail?.Tangent ?? new Vector2(_grindDirection, 0.0f);
			RegisterCompletedTrickName(GetInstalledTrickName(ModuleType.Ollie));
			BeginOllie();
			velocity.Y = chargedJumpVelocity - _resolvedEffects.LaunchHeightBonus;
			var launchVelocity = tangent * railSpeed;
			launchVelocity += tangent * (_grindDirection * _resolvedEffects.BurstTakeoffSpeedBonus);
			velocity.X = launchVelocity.X;
			velocity.Y += launchVelocity.Y;
			StartOllieTakeoffTilt(Mathf.Sign(launchVelocity.X));
			bool completedGrind = ExitRail(true);
			_chain.Takeoff(Loadout?.Ollie, fullyCharged, completedGrind);
			velocity.Y *= 1 + Consume("launch");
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
		_edgeGrace = _jumpBuffer = _bufferedHold = 0;
		_isChargingJump = false;
		_jumpChargeTime = 0.0f;
	}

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
		_sequence.ResetRepeat();
		// MoveAndSlide has already switched GetBoardAngle to the previous ground tilt.
		var floorAngle = GetSlopeTangent(GetFloorNormal()).Angle();
		var error = GetAngleDifference(floorAngle, _airRotation);
		bool clean = !HasActiveTrick() && Mathf.Abs(error) <= GetLandingToleranceRadians();
		LastLandingPerfect = clean && _sequence.AirTricks > 0 &&
			Mathf.Abs(error) <= Mathf.DegToRad(PerfectLandingDegrees * (1 + Stats["perfect_angle"]));
		Diagnostics?.Landing(error, clean);
		if (clean)
		{
			if (incoming.Y > 100)
			{
				float impact = Mathf.Clamp((incoming.Y - 100) / 480, 0, 1);
				_sounds.Touchdown(this, impact);
			}
			bool linked = _sequence.AirTricks >= 2;
			FinalizeSuccessfulLandingCombo();
			ClearFailedLandingState();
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

		BeginRecovery(incoming, floorAngle, error);
		return true;
	}

	private void UpdateGroundRotationState()
	{
		var floorTangent = GetSlopeTangent(GetFloorNormal());
		_groundTilt = floorTangent.Angle();
		_airRotation = _groundTilt;
		_railRotationOffset = 0.0f;
		ClearFailedLandingState();
	}
}
