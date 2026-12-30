using Godot;

public partial class PlayerController : CharacterBody2D
{
	private void UpdateRotationInput(float rotationInput, float deltaSeconds, bool wasOnFloor, ref float speed)
	{
		var rotationStep = Mathf.DegToRad(RotationSpeedDegrees) * rotationInput * deltaSeconds;
		if (HoldingGrab) rotationStep /= 1 + 0.45f * Power(TrickEffect.StableFloat);
		if (IsFlipping) rotationStep /= 1 + 0.35f * Power(TrickEffect.RotationControl);

		if (_activeRail != null)
		{
			return;
		}

		if (wasOnFloor)
		{
			_railRotationOffset = 0.0f;
			return;
		}

		// Ease out of the wall ride on the way down. Steering still
		// moves the rider horizontally; a new trick restores air rotation.
		if (_coastToDeck)
		{
			_airRotation = Mathf.RotateToward(_airRotation, 0, 8 * deltaSeconds);
			return;
		}

		float currentDirection = rotationInput > 0.0f ? 1.0f : (rotationInput < 0.0f ? -1.0f : 0.0f);
		if (currentDirection != 0.0f && currentDirection == _airRotationRampDirection)
		{
			_airRotationRamp = Mathf.Min(_airRotationRamp + deltaSeconds * (1 + Stats["rotation_acceleration"]) / AirRotationRampUpTime, 1.0f);
		}
		else
		{
			_airRotationRamp = 0.0f;
		}
		_airRotationRampDirection = currentDirection;

		float turn = rotationStep * _airRotationRamp;
		_airRotation = NormalizeAngle(_airRotation + turn);
		if (turn == 0) return;
		int facing = Mathf.Abs(speed) >= 5 ? Mathf.Sign(speed) : RideFacing;
		string flip = _sequence.Turn(turn, facing);
		if (flip.Length == 0) return;
		// Give the rider time to release near level. Continuing to hold
		// builds into the next turn, with any overshoot already counted.
		_airRotationRamp = 0;
		if (GetParent() is World) RewardAirFlip(flip, ref speed);
	}

	private void ApplyTrickVisual()
	{
		var boardFallRotation = Mathf.DegToRad(FailedLandingBoardTiltDegrees) * _failedLandingDirection * _failedLandingVisualBlend;
		_boardVisual.Rotation = _trickRotationOffset + boardFallRotation + _boardAnimationTilt;

		_trickSquash = _activeTrick switch
		{
			TrickKind.Slot1 or TrickKind.Slot2 or TrickKind.Slot3
				=> new Vector2(TrickEdgeScale(Mathf.Cos(_trickAngleY)), TrickEdgeScale(Mathf.Cos(_trickAngleX))),
			_ => Vector2.One,
		};
	}

	// Keeps the sign but clamps magnitude, so the sprite mirrors exactly at
	// the crossover yet never collapses to zero at the edge-on moment.
	private static float TrickEdgeScale(float value)
	{
		var sign = value < 0.0f ? -1.0f : 1.0f;
		return sign * Mathf.Max(Mathf.Abs(value), TrickEdgeMinScale);
	}

	private void UpdateBoardAnimationTilt(float deltaSeconds)
	{
		_boardVisual.Position = _boardVisualBasePosition;
		_ollieTakeoffTilt = Mathf.MoveToward(
			_ollieTakeoffTilt,
			0.0f,
			Mathf.DegToRad(OllieTakeoffTiltDegrees) * OllieTiltRecoverSpeed * deltaSeconds);

		var targetTilt = _ollieTakeoffTilt;
		var responseSpeed = OllieTiltRecoverSpeed;

		if (_activeRail != null)
		{
			var speedRatio = Mathf.Clamp(Mathf.Abs(_railSpeed) / Mathf.Max(MaxRailSpeed, 1.0f), 0.0f, 1.0f);
			var visualStrength = Mathf.Lerp(GrindVisualMinimumStrength, 1.0f, speedRatio);
			var tiltDirection = Mathf.Sign(Velocity.X);

			if (Mathf.IsZeroApprox(tiltDirection))
			{
				tiltDirection = Mathf.Sign(_grindDirection);
			}

			_grindBobTime += deltaSeconds * GrindBobSpeed;
			var grindBobWave = Mathf.Sin(_grindBobTime);
			var grindLean = Mathf.DegToRad(GrindBoardTiltDegrees) * tiltDirection * visualStrength;
			var grindBob = Mathf.DegToRad(GrindBobDegrees) * visualStrength * grindBobWave;
			targetTilt = grindLean + grindBob;
			_boardVisual.Position = _boardVisualBasePosition + new Vector2(0.0f, grindBobWave * GrindBobOffsetPixels * visualStrength);
			responseSpeed = GrindTiltResponseSpeed;
		}
		else
		{
			_grindBobTime = 0.0f;

			var hoverBob = Mathf.Sin(_hoverTime * HoverBobSpeed + 1.7f) * BoardHoverBobAmplitude;
			_boardVisual.Position = _boardVisualBasePosition + new Vector2(0.0f, hoverBob);

			if (IsManual)
			{
				targetTilt = -GetVisualTravelDirection() * .27f + GrindBalance * .105f;
				responseSpeed = 15;
			}
			else if (_isChargingJump)
			{
				var chargeRatio = MaxJumpHoldTime <= 0.0f
					? 1.0f
					: Mathf.Clamp(_jumpChargeTime / MaxJumpHoldTime, 0.0f, 1.0f);
				targetTilt += -GetVisualTravelDirection() * Mathf.DegToRad(JumpChargeBoardTiltDegrees) * chargeRatio;
			}

			// Nose follows vertical speed: up while rising, centered at the apex,
			// down while falling. Skipped while tricks own the rotation.
			var airPitch = IsOnFloor() == false && !IsWallRiding
				&& !HasActiveTrick()
				&& !_isFailedLandingFalling
				&& _airRotationRamp < FlipRotateRampThreshold;

			if (airPitch)
			{
				var rise = Mathf.Clamp(-Velocity.Y / Mathf.Max(AirTiltSpeedRef, 1.0f), -1.0f, 1.0f);
				targetTilt = -GetVisualTravelDirection() * Mathf.DegToRad(AirTiltMaxDegrees) * rise;
				responseSpeed = AirTiltResponseSpeed;
			}
		}

		_boardAnimationTilt = Mathf.LerpAngle(
			_boardAnimationTilt,
			targetTilt,
			Mathf.Clamp(responseSpeed * deltaSeconds, 0.0f, 1.0f));
	}

	private void StartOllieTakeoffTilt(float direction)
	{
		if (Mathf.IsZeroApprox(direction))
		{
			direction = GetVisualTravelDirection();
		}

		_boardAnimationTilt = -direction * Mathf.DegToRad(OllieTakeoffTiltDegrees);
		_ollieTakeoffTilt = _boardAnimationTilt;
	}

	private void UpdateFailedLandingVisual(float deltaSeconds)
	{
		var targetBlend = _isFailedLandingFalling ? 1.0f : 0.0f;
		var recoverySpeed = FailedLandingVisualRecoverSpeed * (_touchdownRecovery > 0 && !_isFailedLandingFalling ? 2 : 1);
		_failedLandingVisualBlend = Mathf.MoveToward(_failedLandingVisualBlend, targetBlend, recoverySpeed * deltaSeconds);

		if (_isFailedLandingFalling == false && _failedLandingVisualBlend <= 0.0f)
		{
			_failedLandingDirection = 0.0f;
		}

		var balanceTilt = _activeRail != null
			? Mathf.DegToRad(BalanceVisualTiltDegrees * GrindBalance + (Host(ModuleType.Grind)?.Trick?.Technique(ModuleType.Grind).Tilt ?? 0))
			: 0.0f;
		_visual.Rotation = Mathf.DegToRad(FailedLandingBodyTiltDegrees) * _failedLandingDirection * _failedLandingVisualBlend + balanceTilt;
		ApplyTrickVisual();
	}

	private float GetVisualTravelDirection(float fallback = 1.0f)
	{
		if (_activeRail != null && !Mathf.IsZeroApprox(_grindDirection))
		{
			return Mathf.Sign(_grindDirection);
		}

		if (Mathf.Abs(Velocity.X) >= 5.0f)
		{
			return Mathf.Sign(Velocity.X);
		}

		if (_travelIntentTimeRemaining > 0.0f && !Mathf.IsZeroApprox(_lastTravelDirection))
		{
			return _lastTravelDirection;
		}

		return fallback;
	}

	internal float GetBoardAngle()
	{
		if (_activeRail != null)
		{
			return GetRailBoardAngle(_activeRail);
		}

		if (IsOnFloor())
		{
			return _groundTilt;
		}

		return _airRotation;
	}

	private float GetRailBoardAngle(GrindRail rail)
	{
		return NormalizeAngle(rail.Angle + _railRotationOffset);
	}

	private float GetTargetRotation()
	{
		return GetBoardAngle();
	}

	private void UpdateVisualRotation(float deltaSeconds, float targetRotation)
	{
		if (_activeRail != null)
		{
			if (_railTransitionTimer > 0.0f)
			{
				var t = 1.0f - (_railTransitionTimer / Mathf.Max(RailTransitionSmoothDuration, 0.001f));
				_visualContainer.Rotation = Mathf.LerpAngle(_railTransitionVisualRotation, 0.0f, t);
				_railTransitionTimer -= deltaSeconds;
			}
			else
			{
				_visualContainer.Rotation = 0.0f;
			}
			return;
		}

		if (IsOnFloor() == false)
		{
			_visualContainer.Rotation = targetRotation;
			return;
		}

		_visualContainer.Rotation = Mathf.LerpAngle(_visualContainer.Rotation, targetRotation, Mathf.Clamp(RotationLerpSpeed * deltaSeconds, 0.0f, 1.0f));
	}
}
