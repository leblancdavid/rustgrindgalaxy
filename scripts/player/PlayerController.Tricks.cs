using Godot;

public partial class PlayerController : CharacterBody2D
{
	// Read-only animation inputs. The same clocks drive the sockets, landing
	// checks and the board, including faster gear and early grab releases.
	internal TrickModule.Form VisualForm(ModuleType type) =>
		Host(type)?.Trick?.Technique(type) ?? TrickModule.Technique(type,0);
	internal float FlipProgress => IsFlipping
		? Mathf.Clamp(_trickElapsed/GetTrickDefinition(_activeTrick).DurationSeconds,0,1) : 0;
	private (float Reach, float Grip, float Release) GrabTimes => TrickModule.GrabPhases(
		Host(ModuleType.Grab)?.Trick == null ? TrickModule.Technique(ModuleType.Grab,0).Seconds : TrickSeconds(ModuleType.Grab));
	// Releasing early commits to the shortest complete motion. A fresh press
	// can queue the next trick without extending or shortening this grip.
	private bool _grabReleased;
	private bool GrabReleaseDue => _grabReleased && _channelTime + .00001f >= GrabTimes.Grip;
	internal float Grip => !IsGrabbing ? 0 : _activeTrickPhase switch
	{
		TrickPhase.Startup => Mathf.SmoothStep(0,GrabTimes.Reach,_trickElapsed),
		TrickPhase.Active => 1,
		_ => 1-Mathf.SmoothStep(0,GrabTimes.Release,_trickElapsed)
	};
	internal float GrabTilt => GrabHoldAngleRadians;
	internal float TurnThrust => IsGrinding || IsOnFloor() || IsRecovering || IsDead ? 0
		: _airRotationRamp*_airRotationRampDirection;
	// The difficulty clock drops at each joint. The channel clock runs for the whole line.
	internal float GrindEntry => Mathf.SmoothStep(0,.17f,_normal.Time);
	internal float RailSlope => _activeRail?.Angle ?? 0;
	internal Vector2 RailPivot => _boardContact.GlobalPosition;
	internal float RailShake(float time, GrindRail? span = null) =>
		_activeRail == null || IsDead ? 0 : (span ?? _activeRail).Shake(time,_activeRail);
	// Keep the 3D stance when travel intent expires at a standstill.
	internal int RideFacing { get; private set; } = 1;

	private void UpdateTrickState(float deltaSeconds, bool wasOnFloor)
	{
		if (!IsGrinding && !_coastToDeck && _sequence.Expired(deltaSeconds, Buff("combo_keeper"))) ClearCurrentCombo();
		CaptureQueuedTrickInput(wasOnFloor);

		if (HasActiveTrick())
		{
			UpdateActiveTrick(deltaSeconds);

			if (HasActiveTrick() == false)
			{
				TryStartQueuedTrick(wasOnFloor);
			}

			ApplyTrickVisual();
			return;
		}

		if (wasOnFloor || _activeRail != null || _isChargingJump)
		{
			if (_isChargingJump == false)
			{
				ClearQueuedTrick();
			}

			_trickRotationOffset = 0.0f;
			ApplyTrickVisual();
			return;
		}

		if (TryStartQueuedTrick(wasOnFloor))
		{
			ApplyTrickVisual();
			return;
		}

		ApplyTrickVisual();
	}

	private void UpdateActiveTrick(float deltaSeconds)
	{
		_trickElapsed += deltaSeconds;

		switch (_activeTrick)
		{
			case TrickKind.Slot1:
			case TrickKind.Slot2:
			case TrickKind.Slot3:
			{
				var def = GetTrickDefinition(_activeTrick);
				var progress = Mathf.Clamp(_trickElapsed / def.DurationSeconds, 0.0f, 1.0f);
				// All axes sweep in parallel; each completes its whole count as
				// one trick, landing together at progress 1.
				var sweep = progress * Mathf.Pi;
				_trickAngleX = def.HalfTurnsX * sweep;
				_trickAngleY = def.HalfTurnsY * sweep;
				_trickRotationOffset = def.HalfTurnsZ * sweep;

				if (progress >= 1.0f)
				{
					CompleteActiveTrick();
				}

				break;
			}

			case TrickKind.Grab:
			{
				switch (_activeTrickPhase)
				{
					case TrickPhase.Startup:
					{
						var progress = Mathf.Clamp(_trickElapsed / GrabTimes.Reach, 0.0f, 1.0f);
						_trickRotationOffset = Mathf.LerpAngle(0.0f, GrabHoldAngleRadians, progress);

						if (progress >= 1.0f)
						{
							_sounds?.Play(GameAudio.Cue.Grab);
							_activeTrickPhase = TrickPhase.Active;
							StartChannel(ModuleType.Grab);
							_trickElapsed = 0.0f;
						}

						break;
					}

					case TrickPhase.Active:
						_trickRotationOffset = GrabHoldAngleRadians;

						if (GrabReleaseDue)
						{
							StopChannel();
							_activeTrickPhase = TrickPhase.Recovery;
							_trickRecoveryStartRotation = _trickRotationOffset;
							_trickElapsed = 0.0f;
						}

						break;

					case TrickPhase.Recovery:
					{
						var progress = Mathf.Clamp(_trickElapsed / GrabTimes.Release, 0.0f, 1.0f);
						_trickRotationOffset = Mathf.LerpAngle(_trickRecoveryStartRotation, 0.0f, progress);

						if (progress >= 1.0f)
						{
							CompleteActiveTrick();
						}

						break;
					}
				}

				break;
			}
		}
	}

	private void StartFlipTrick(TrickKind trick)
	{
		Diagnostics?.StartTrick((int)trick);
		_struck.Clear();
		ClearQueuedTrick();
		_activeTrick = trick;
		_flipEffects = _trickEffects[(int)trick - 1] ?? new();
		_activeTrickPhase = TrickPhase.Active;
		_trickElapsed = 0.0f;
		_trickRotationOffset = 0.0f;
		_trickRecoveryStartRotation = 0.0f;
		_trickAngleX = 0.0f;
		_trickAngleY = 0.0f;
		PublishTrickStart(GetInstalledTrickName(ModuleType.Flip));
		FireSlot(ModuleType.Flip, TrickTrigger.OnStart);
		StartChannel(ModuleType.Flip);
	}

	private void StartGrabTrick()
	{
		Diagnostics?.StartTrick(_grabKey);
		_grabEntrySpeed = Velocity.X;
		_grabReleased = !IsGrabInputHeld();
		ClearQueuedTrick();
		_activeTrick = TrickKind.Grab;
		_grabEffects = _trickEffects[_grabKey - 1] ?? new();
		_activeTrickPhase = TrickPhase.Startup;
		_trickElapsed = 0.0f;
		_trickRotationOffset = 0.0f;
		_trickRecoveryStartRotation = 0.0f;
		_trickAngleX = 0.0f;
		_trickAngleY = 0.0f;
		PublishTrickStart(GetInstalledTrickName(ModuleType.Grab));
		FireSlot(ModuleType.Grab, TrickTrigger.OnStart);
	}

	private bool HasActiveTrick()
	{
		return _activeTrick != TrickKind.None;
	}

	private void CompleteActiveTrick()
	{
		Diagnostics?.CompleteTrick(ActiveTrickKey);
		StopChannel();
		FireSlot(IsGrabbing ? ModuleType.Grab : ModuleType.Flip, TrickTrigger.OnComplete);
		if (PracticeFeedback) RecordPracticeTrick(true);
		if (IsGrabbing)
			ReleaseGrab();
		else if (IsFlipping)
		{
			_flipPending = true;
			ControlFor(0.32f * Power(TrickEffect.DriftGuard));
			_pendingBoostImpulse.X += Mathf.Sign(Velocity.X) * _flipEffects.FlipSpeedBonus;
		}
		RegisterCompletedTrick(_activeTrick);
		_normal.Source = null;
		_activeTrick = TrickKind.None;
		_activeTrickPhase = TrickPhase.None;
		_trickElapsed = 0.0f;
		_trickRotationOffset = 0.0f;
		_trickRecoveryStartRotation = 0.0f;
		_trickAngleX = 0.0f;
		_trickAngleY = 0.0f;
		ApplyTrickVisual();
	}

	private void CancelActiveTrick()
	{
		if (PracticeFeedback && HasActiveTrick()) RecordPracticeTrick(false);
		if (HasActiveTrick())
		{
			StopChannel();
			_normal.Source = null;
		}
		_activeTrick = TrickKind.None;
		_activeTrickPhase = TrickPhase.None;
		_trickElapsed = 0.0f;
		_trickRotationOffset = 0.0f;
		_trickRecoveryStartRotation = 0.0f;
		_trickAngleX = 0.0f;
		_trickAngleY = 0.0f;
		ApplyTrickVisual();
	}

	public override void _Notification(int what)
	{
		if (what != NotificationUnpaused && what != NotificationEnabled) return;
		// A menu can close before this physics tick. Consume the button that closed it.
		for (int i = 0; i < TrickActions.Length; i++)
			_queueReady[i] = !Input.IsActionPressed(TrickActions[i]);
	}

	private void CaptureQueuedTrickInput(bool wasOnFloor)
	{
		for (int i = 0; i < TrickActions.Length; i++)
		{
			var action = TrickActions[i];
			if (!_queueReady[i])
			{
				_queueReady[i] = !Input.IsActionPressed(action);
				continue;
			}
			// A takeoff press belongs to the jump. Only a fresh press in the air is a trick.
			if (action == GameSettings.SharedJumpTrick && (wasOnFloor || IsGrinding || IsWallRiding || _wallGrace>0 || _isChargingJump) &&
				(Input.IsActionPressed("shared_jump") || Input.IsActionJustPressed("shared_jump"))) continue;
			if (!_isChargingJump && (wasOnFloor || _activeRail != null))
			{
				if (Input.IsActionJustPressed(action))
				{
					_bufferedKey = (TrickKind)(i + 1);
					_bufferUntil = _clock + Stats.BufferSeconds;
				}
				continue;
			}
			if (!Input.IsActionJustPressed(action) && !(_isChargingJump && Input.IsActionPressed(action))) continue;
			_queuedTrick = (TrickKind)(i + 1);
			_queueReady[i] = false;
		}
	}

	private bool TryStartQueuedTrick(bool wasOnFloor)
	{
		if (_queuedTrick == TrickKind.None || wasOnFloor || _activeRail != null || _isChargingJump)
		{
			return false;
		}

		int key = (int)_queuedTrick;
		if (Loadout != null && Loadout.TrickFor(key) == null) { ClearQueuedTrick(); return false; }
		_coastToDeck = false;
		if (Loadout?.TrickFor(key)?.ModuleType == ModuleType.Grab)
		{
			_grabKey = key;
			StartGrabTrick();
		}
		else StartFlipTrick(_queuedTrick);
		return true;
	}

	private bool IsGrabInputHeld()
	{
		return Input.IsActionPressed(TrickActions[_grabKey - 1]);
	}

	private void ClearQueuedTrick()
	{
		_queuedTrick = TrickKind.None;
	}

	private TrickKind _bufferedKey;
	private float _bufferUntil;

	private void PublishTrickStart(string trickName)
	{
		LastStartedTrickName = trickName;
		TrickStartSequence++;
	}

	private string GetInstalledTrickName(ModuleType moduleType)
	{
		return Host(moduleType)?.DisplayName ?? moduleType.ToString();
	}

	private void RegisterCompletedTrick(TrickKind trick)
	{
		_sequence.Complete(GetCompletedTrickName(trick), Stats.ComboSeconds, true);
		AirCompleted?.Invoke(StyleId(IsGrabbing ? ModuleType.Grab : ModuleType.Flip));
	}

	private int StyleId(ModuleType type) => StyleRecords.Id(type,Host(type)?.Trick?.Variant ?? 0);
	internal event System.Action<int> AirCompleted, RailCompleted;
	internal event System.Action ComboCleared, RailStarted, Boosted, TravelReset;
	internal event System.Action<float> TouchedDown;
	internal event System.Action<string> MissedLanding;

	private void RegisterCompletedTrickName(string trickName)
	{
		_sequence.Complete(trickName, Stats.ComboSeconds, false);
	}

	private void FinalizeSuccessfulLandingCombo()
	{
		if (_sequence.Names.Count == 0)
		{
			return;
		}

		LandingEffects();
		if (_sequence.AirTricks > 0)
		{
			ChargeUltimate(_sequence.LandingCharge);
			LandedTricks?.Invoke(_sequence.AirTricks);
		}
		LastLandedComboSummary = CurrentComboSummary;
		LandedComboDisplayTimeRemaining = LandedComboDisplaySeconds;
		ClearCurrentCombo();
	}

	private void FailCurrentCombo()
	{
		BreakLine();
		ClearCurrentCombo();
		LastLandedComboSummary = string.Empty;
		LandedComboDisplayTimeRemaining = 0.0f;
	}

	public event System.Action<int> LandedTricks;
	public bool LastLandingPerfect { get; private set; }
	internal float LandingBias { get; private set; }

	private void ClearCurrentCombo()
	{
		ComboCleared?.Invoke();
		_sequence.ClearCombo();
		_chain.Clear();
		_olliePending = false;
		_flipPending = _grabPending = false;
	}

	private void ResetComboAndFallState()
	{
		BreakLine();
		_waitForStyleRelease = false;
		ResetRecovery();
		ClearCurrentCombo();
		LastLandedComboSummary = string.Empty;
		LandedComboDisplayTimeRemaining = 0.0f;
		_boardAnimationTilt = 0.0f;
		_ollieTakeoffTilt = 0.0f;
		_grindBobTime = 0.0f;
		_balanceValue = 0.0f;
		_balanceDriftWobble = 1.0f;
		_balanceDriftWobbleTimer = 0.0f;
		_railTransitionTimer = 0.0f;
		_airRotationRamp = 0.0f;
		_airRotationRampDirection = 0.0f;
		_boardVisual.Position = _boardVisualBasePosition;
		_visual.Rotation = 0.0f;
		if (_balanceIndicator != null)
		{
			_balanceIndicator.Visible = false;
		}
		ApplyTrickVisual();
	}

	public void ResetTransientState()
	{
		TravelReset?.Invoke();
		ResetBoosters();
		_ridingCurrent = false;
		LastLandingPerfect = false;
		Landing = LandingQuality.None;
		LandingReadout = LandingErrorDegrees = 0;
		LandingBias = 0;
		Rotation = _airRotation = _groundTilt = _visualContainer.Rotation = 0;
		_bufferedKey = TrickKind.None;
		ClearSockets();
		_guard = _control = _threat = _salvage = _railCharge = _touchdownRecovery = 0;
		_wake.Clear();
		_frostWaves.Clear();
		_onPrismLine = false;
		_prismSeconds = 0;
		_pendingBoostImpulse = Vector2.Zero;
		_activeRail = null;
		_grindIntentTimeRemaining = 0;
		_landingArmor = _railArmorTimeRemaining = 0;
		_struck.Clear();
		CancelActiveTrick();
		PracticeResult = _lastPracticeTrick = "";
		ClearQueuedTrick();
		CancelJumpCharge();
		ResetComboAndFallState();
	}

	private string GetCompletedTrickName(TrickKind trick)
	{
		return trick switch
		{
			TrickKind.Slot1 or TrickKind.Slot2 or TrickKind.Slot3 => GetInstalledTrickName(ModuleType.Flip),
			TrickKind.Grab => GetInstalledTrickName(ModuleType.Grab),
			_ => string.Empty,
		};
	}

}
