using System.Collections.Generic;
using System.Text;
using Godot;

public partial class PlayerController : CharacterBody2D
{
	private void UpdateTrickState(float deltaSeconds, bool wasOnFloor)
	{
		if (_comboWindow > 0 && !IsGrinding)
		{
			_comboWindow -= deltaSeconds * Mathf.Max(.1f, 1 - Buff("combo_keeper"));
			if (_comboWindow <= 0) ClearCurrentCombo();
		}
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
			case TrickKind.Slot4:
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
						var progress = Mathf.Clamp(_trickElapsed / GrabPhaseTime(GrabSetupDurationSeconds), 0.0f, 1.0f);
						_trickRotationOffset = Mathf.LerpAngle(0.0f, GrabHoldAngleRadians, progress);

						if (progress >= 1.0f)
						{
							_activeTrickPhase = IsGrabInputHeld() ? TrickPhase.Active : TrickPhase.Recovery;
							if (HoldingGrab) StartChannel(ModuleType.Grab);
							_trickRecoveryStartRotation = _trickRotationOffset;
							_trickElapsed = 0.0f;
						}

						break;
					}

					case TrickPhase.Active:
						_trickRotationOffset = GrabHoldAngleRadians;

						if (IsGrabInputHeld() == false)
						{
							StopChannel();
							_activeTrickPhase = TrickPhase.Recovery;
							_trickRecoveryStartRotation = _trickRotationOffset;
							_trickElapsed = 0.0f;
						}

						break;

					case TrickPhase.Recovery:
					{
						var progress = Mathf.Clamp(_trickElapsed / GrabPhaseTime(GrabReleaseDurationSeconds), 0.0f, 1.0f);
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
		_grabEntrySpeed = Velocity.X;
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
		StopChannel();
		FireSlot(IsGrabbing ? ModuleType.Grab : ModuleType.Flip, TrickTrigger.OnComplete);
		if (IsGrabbing)
			ReleaseGrab();
		else if (IsFlipping)
		{
			_flipPending = true;
			ControlFor(0.32f * Power(TrickEffect.DriftGuard));
			_pendingBoostImpulse.X += Mathf.Sign(Velocity.X) * _flipEffects.FlipSpeedBonus;
		}
		RegisterCompletedTrick(_activeTrick);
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
		if (HasActiveTrick()) StopChannel();
		_activeTrick = TrickKind.None;
		_activeTrickPhase = TrickPhase.None;
		_trickElapsed = 0.0f;
		_trickRotationOffset = 0.0f;
		_trickRecoveryStartRotation = 0.0f;
		_trickAngleX = 0.0f;
		_trickAngleY = 0.0f;
		ApplyTrickVisual();
	}

	private void CaptureQueuedTrickInput(bool wasOnFloor)
	{
		for (int i = 0; i < TrickActions.Length; i++)
		{
			var action = TrickActions[i];
			if (!Input.IsActionPressed(action)) _queueReady[i] = true;
			if (!_isChargingJump && (wasOnFloor || _activeRail != null))
			{
				if (Input.IsActionJustPressed(action))
				{
					_bufferedKey = (TrickKind)(i + 1);
					_bufferUntil = _clock + Stats.BufferSeconds;
				}
				continue;
			}
			if (!_queueReady[i] || (!Input.IsActionJustPressed(action) &&
				!(_isChargingJump && Input.IsActionPressed(action)))) continue;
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
		_completedAirTricks++;
		var trickName = GetCompletedTrickName(trick);
		RegisterCompletedTrickName(trickName);
	}

	private void RegisterCompletedTrickName(string trickName)
	{

		if (string.IsNullOrWhiteSpace(trickName))
		{
			return;
		}

		_comboTrickSequence.Add(trickName);
		_comboWindow = Mathf.Max(_comboWindow, Stats.ComboSeconds);
		CurrentComboSummary = BuildComboSummary(_comboTrickSequence);
	}

	private void FinalizeSuccessfulLandingCombo()
	{
		if (_comboTrickSequence.Count == 0)
		{
			return;
		}

		LandingEffects();
		if (_completedAirTricks > 0)
		{
			ChargeUltimate(0.15f * _completedAirTricks + 0.025f * _completedAirTricks * (_completedAirTricks - 1));
			LandedTricks?.Invoke(_completedAirTricks);
		}
		LastLandedComboSummary = CurrentComboSummary;
		LandedComboDisplayTimeRemaining = LandedComboDisplaySeconds;
		ClearCurrentCombo();
	}

	private void FailCurrentCombo()
	{
		ClearCurrentCombo();
		LastLandedComboSummary = string.Empty;
		LandedComboDisplayTimeRemaining = 0.0f;
	}

	private int _completedAirTricks;
	private float _comboWindow;
	public event System.Action<int> LandedTricks;

	private void ClearCurrentCombo()
	{
		_completedAirTricks = 0;
		_comboExtended = false;
		_comboWindow = 0;
		_olliePending = false;
		_flipPending = _grabPending = false;
		_comboTrickSequence.Clear();
		CurrentComboSummary = string.Empty;
	}

	private void ClearFailedLandingState()
	{
		_isFailedLandingFalling = false;
	}

	private void ResetComboAndFallState()
	{
		ClearCurrentCombo();
		LastLandedComboSummary = string.Empty;
		LandedComboDisplayTimeRemaining = 0.0f;
		_isFailedLandingFalling = false;
		_failedLandingVisualBlend = 0.0f;
		_failedLandingDirection = 0.0f;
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
		_bufferedKey = TrickKind.None;
		ClearSockets();
		_guard = _evade = _control = _threat = _salvage = _railCharge = _touchdownRecovery = 0;
		_wake.Clear();
		_pendingBoostImpulse = Vector2.Zero;
		_activeRail = null;
		_landingArmor = _railArmorTimeRemaining = 0;
		_struck.Clear();
		CancelActiveTrick();
		ClearQueuedTrick();
		CancelJumpCharge();
		ResetComboAndFallState();
	}

	private string GetCompletedTrickName(TrickKind trick)
	{
		return trick switch
		{
			TrickKind.Slot1 or TrickKind.Slot2 or TrickKind.Slot3 or TrickKind.Slot4 => GetInstalledTrickName(ModuleType.Flip),
			TrickKind.Grab => GetInstalledTrickName(ModuleType.Grab),
			_ => string.Empty,
		};
	}

	private static string BuildComboSummary(IReadOnlyList<string> trickSequence)
	{
		if (trickSequence.Count == 0)
		{
			return string.Empty;
		}

		var orderedNames = new List<string>();
		var counts = new Dictionary<string, int>();
		foreach (var trickName in trickSequence)
		{
			if (counts.TryGetValue(trickName, out var count))
			{
				counts[trickName] = count + 1;
				continue;
			}

			counts[trickName] = 1;
			orderedNames.Add(trickName);
		}

		var summary = new StringBuilder();
		for (var i = 0; i < orderedNames.Count; i++)
		{
			var trickName = orderedNames[i];
			if (i > 0)
			{
				summary.Append(", ");
			}

			summary.Append(trickName);
			var count = counts[trickName];
			if (count > 1)
			{
				summary.Append(" x");
				summary.Append(count);
			}
		}

		return summary.ToString();
	}
}
