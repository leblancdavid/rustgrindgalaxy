using System.Collections.Generic;
using System.Text;
using Godot;

public partial class PlayerController : CharacterBody2D
{
	// The ship, stat preview and mission all instantiate the same scene. Keep
	// its managed wrapper alive across rapid ship/mission transitions.
	private static PackedScene _scene;
	internal static PlayerController Create()
	{
		_scene ??= GD.Load<PackedScene>("res://scenes/player/Player.tscn");
		return _scene.Instantiate<PlayerController>();
	}

	[Export] public float MoveSpeed = 225.0f;
	[Export] public float GroundAcceleration = 720.0f;
	[Export] public float CoastDeceleration = 80.0f;
	[Export] public float AirAcceleration = 320.0f;
	[Export] public float BoosterAcceleration = 410f;
	[Export] public float BoosterClimbSpeed = 170f;
	[Export] public float MinimumJumpVelocity = -100.0f;
	[Export] public float JumpVelocity = -500.0f;
	[Export] public float MaxJumpHoldTime = 0.5f;
	[Export] public float CoyoteSeconds = .10f;
	[Export] public float JumpBufferSeconds = .12f;
	[Export] public float RailCatchExtraPixels = 3;
	[Export] public float PerfectLandingDegrees = 5;
	[Export] public float PerfectSpeedBonus = 18;
	[Export] public float PerfectChargeBonus = .05f;
	[Export] public float GravityScale = 1.0f;
	[Export] public float SlopeGravityStrength = 900.0f;
	[Export] public float CurrentAcceleration = 330f;
	[Export] public float CurrentSpeedMultiplier = 2.15f;
	[Export] public float IceCoastMultiplier = .15f;
	[Export] public float PocketGravity = .38f;
	[Export] public float PocketFallSpeed = 180f;
	[Export] public float ReefLaunchHeight = 140f;
	[Export] public float GeyserLaunchHeight = 240f;
	[Export] public float HeadwindSpeedMultiplier = .66f;
	[Export] public float TailwindSpeedMultiplier = 1.55f;
	[Export] public float RotationLerpSpeed = 20.0f;
	[Export] public float RotationSpeedDegrees = 550.0f;
	[Export] public float GoodLandingDegrees = 15;
	[Export] public float OkLandingDegrees = 30;
	[Export] public float LandingToleranceDegrees = 40;
	[Export] public float GrindEntryToleranceDegrees = 60.0f;
	[Export] public float GrindEntryBalanceCurvePower = 2.2f;
	[Export] public float GrindEntryBalanceMaxRatio = 0.85f;
	[Export] public float BalanceDriftSeverityScale = 0.8f;
	[Export] public float JunctionBalanceJerkRatio = 0.25f;
	[Export] public float RailFriction = 12.0f;
	[Export] public float RailGravityStrength = 900.0f;
	[Export] public float MinimumRailEntrySpeed = 20.0f;
	[Export] public float GrindIntentSeconds = 1.0f;
	[Export] public float TravelIntentMemorySeconds = 0.15f;
	[Export] public float RailAttachCooldownSeconds = 0.18f;
	[Export] public float MaxRailSpeed = 420.0f;
	[Export] public float JumpChargeBoardTiltDegrees = 7.0f;
	[Export] public float OllieTakeoffTiltDegrees = 12.0f;
	[Export] public float OllieTiltRecoverSpeed = 10.0f;
	[Export] public float AirTiltMaxDegrees = 14.0f;
	[Export] public float AirTiltSpeedRef = 420.0f;
	[Export] public float AirTiltResponseSpeed = 7.0f;
	[Export] public float GrindBoardTiltDegrees = 5.0f;
	[Export] public float GrindTiltResponseSpeed = 8.0f;
	[Export] public float GrindBobDegrees = 1.5f;
	[Export] public float GrindBobSpeed = 7.0f;
	[Export] public float GrindVisualMinimumStrength = 0.45f;
	[Export] public float GrindBobOffsetPixels = 0.75f;
	[Export] public float BalanceMaxOffset = 1.0f;
	[Export] public float BalanceDriftRate = 0.35f;
	[Export] public float BalanceCorrectionSpeed = 2.5f;
	[Export] public float BalanceNoiseMagnitude = 0.15f;
	[Export] public float BalanceNoiseMinFrames = 15f;
	[Export] public float BalanceNoiseMaxFrames = 60f;
	[Export] public float BalancePhysicsForce = 35.0f;
	[Export] public float BalanceVisualTiltDegrees = 10.0f;
	[Export] public float BalanceIndicatorWidth = 24.0f;
	[Export] public float BalanceIndicatorHeight = 5.0f;
	[Export] public float BalanceIndicatorY = -36.0f;
	[Export] public float GrindTimeToMaxDifficulty = 10.0f;
	[Export] public float BalanceMaxDriftRate = 3.5f;
	[Export] public float BalanceDriftWobbleRange = 0.3f;
	[Export] public float BalanceDriftWobbleInterval = 1.8f;
	[Export] public float BalanceMinDriftWobbleInterval = 0.4f;
	[Export] public float BalanceComboRecovery = 0.45f;
	[Export] public float RailTransitionSmoothDuration = 0.12f;
	[Export] public float MinGrindEntrySpeedTransfer = 0.4f;
	[Export] public float AirRotationRampUpTime = 0.5f;
	[Export] public int MaxHealth = 5;
	[Export] public float InvulnerabilityDuration = 0.75f;
	[Export] public float FloorSnapDistance = 20.0f;
	[Export] public float FloorMaxAngleDegrees = 65.0f;
	[Export] public float RampAdhesionFactor = 3.0f;

	private const string GrindAction = "grind";
	private const string TrickFlipAction = "trick_flip";
	private const string TrickGrabAction = "trick_grab";
	private const string TrickAltFlipAction = "trick_alt_flip";
	private static readonly string[] TrickActions = new string[PlayerLoadout.TrickCount] { TrickFlipAction, TrickGrabAction, TrickAltFlipAction };
	// Hard upright limit for air grind entry, independent of rail slope.
	private const float MaxGrindEntryUprightDegrees = 90.0f;
	// Spin speed (half-turns per second) used when a definition leaves it at 0.
	private const float TrickDefaultSpinSpeed = 4.0f;
	// Floor for |cos(theta)| while an axis flip is edge-on, so the board shows
	// a thin edge sliver instead of vanishing for a frame.
	private const float TrickEdgeMinScale = 0.06f;
	private const float LandedComboDisplaySeconds = 2.0f;
	private float GrabHoldAngleRadians => Mathf.DegToRad(Host(ModuleType.Grab)?.Trick?.Technique(ModuleType.Grab).Tilt ?? 15);

	private enum TrickKind
	{
		None,
		Slot1,
		Slot2,
		Slot3,
		Grab,
	}

	// Rotations around each screen axis in 180-degree increments. The board is
	// drawn from the side, so Z turns become in-plane rotation while X/Y turns
	// are faked by squashing the sprite through the edge-on moment (negative
	// scale = the mirrored far side), see ApplyTrickVisual.
	private struct TrickDefinition
	{
		public readonly int HalfTurnsX;
		public readonly int HalfTurnsY;
		public readonly int HalfTurnsZ;
		// Half-turns (180 deg) completed per second; 0 falls back to TrickDefaultSpinSpeed.
		public readonly float SpinSpeed;

		public TrickDefinition(int halfTurnsX, int halfTurnsY, int halfTurnsZ, float spinSpeed = 0f)
		{
			HalfTurnsX = halfTurnsX;
			HalfTurnsY = halfTurnsY;
			HalfTurnsZ = halfTurnsZ;
			SpinSpeed = spinSpeed;
		}

		public readonly int MaxHalfTurns => Mathf.Max(Mathf.Abs(HalfTurnsX), Mathf.Max(Mathf.Abs(HalfTurnsY), Mathf.Abs(HalfTurnsZ)));

		public readonly float DurationSeconds
		{
			get
			{
				var speed = SpinSpeed > 0.0f ? SpinSpeed : TrickDefaultSpinSpeed;
				return Mathf.Max(1, MaxHalfTurns) / speed ;
			}
		}
	}

	private TrickDefinition GetTrickDefinition(TrickKind trick)
	{
		if (Host(ModuleType.Flip)?.Trick is { } host)
		{
			var f = host.Technique(ModuleType.Flip);
			int turns = new TrickDefinition(f.X, f.Y, f.Z).MaxHalfTurns;
			return new TrickDefinition(f.X, f.Y, f.Z, turns / TrickSeconds(ModuleType.Flip));
		}
		return trick switch
		{
			TrickKind.Slot1 => new TrickDefinition(6, 0, 0, 12f),
			TrickKind.Slot2 => new TrickDefinition(0, 6, 0, 10f),
			TrickKind.Slot3 => new TrickDefinition(0, 0, 6, 8f),
			_ => default,
		};
	}

	private enum TrickPhase
	{
		None,
		Startup,
		Active,
		Recovery,
	}

	private ResolvedModuleEffects _resolvedEffects = new();
	private readonly ResolvedModuleEffects[] _trickEffects = new ResolvedModuleEffects[PlayerLoadout.TrickCount];
	private ResolvedModuleEffects _flipEffects = new(), _grabEffects = new();
	private GrindRail? _nearbyRail;
	private GrindRail? _activeRail;
	private float _grindDirection;
	private float _railArmorTimeRemaining;
	private float _invulnerabilityTimeRemaining;
	private float _railAttachCooldownRemaining;
	private float _jumpChargeTime;
	private float _groundTilt;
	private float _airRotation;
	private float _railRotationOffset;
	private float _grindIntentTimeRemaining;
	private float _railProgress;
	private float _railSpeed;
	private float _lastTravelDirection;
	private float _travelIntentTimeRemaining;
	private float _boardAnimationTilt;
	private float _ollieTakeoffTilt;
	private float _grindBobTime;
	private float _balanceValue;
	private float _balanceDriftWobble = 1.0f;
	private float _balanceDriftWobbleTimer;
	private float _balanceNoiseTimer;
	private float _railTransitionTimer;
	private float _railTransitionVisualRotation;
	private float _grindElapsedTime;
	private float _airRotationRamp;
	private float _airRotationRampDirection;
	private Node2D _balanceIndicator = null!;
	private Polygon2D _balanceArrow = null!;
	private bool _isChargingJump;
	private Marker2D _boardContact = null!;
	private CollisionShape2D _hull = null!;
	internal Vector2 HullCenter => _hull.GlobalPosition;
	private Node2D _visualContainer = null!;
	private Sprite2D _boardVisual = null!;
	private Sprite2D _visual = null!;
	private Color _baseColor;
	private Vector2 _boardVisualBasePosition;
	private Vector2 _boardVisualBaseScale;
	private Vector2 _previousBoardContactPoint;
	private TrickKind _activeTrick;
	private TrickPhase _activeTrickPhase;
	private TrickKind _queuedTrick;
	private readonly bool[] _queueReady = new bool[PlayerLoadout.TrickCount] { true, true, true };
	private int _grabKey;
	private float _trickElapsed;
	private float _trickRotationOffset;
	private float _trickAngleX;
	private float _trickAngleY;
	private Vector2 _trickSquash = Vector2.One;
	private float _trickRecoveryStartRotation;
	private readonly TrickSequence _sequence = new();

	public PlayerLoadout? Loadout { get; private set; }

	public bool IsNearRail => _nearbyRail != null;

	public bool IsGrinding => _activeRail != null;
	internal GrindRail.Surface GrindFinish => _activeRail?.RenderedFinish ?? GrindRail.Surface.Auto;
	public bool CanStrike => !IsDead && StrikeRadius > 0;
	public bool IsFlipping => HasActiveTrick() && _activeTrick != TrickKind.Grab;
	public int ActiveTrickKey => IsGrabbing ? _grabKey : (int)_activeTrick;
	public bool IsGrabbing => _activeTrick == TrickKind.Grab;
	public float UltimateCharge { get; private set; }
	internal void RefillPracticeUltimate()
	{
		if (!OverclockActive && Loadout?.Ultimate != null) UltimateCharge = 1;
	}
	public bool OverclockActive => _overclockRemaining > 0;
	public float OverclockFraction => _overclockRemaining / _ultimateDuration;
	private float _ultimateDuration = 4f, _nextFlare;
	public event System.Action<Vector2, MineralType, SubmoduleRole, bool> UltimateFlare;
	private bool GrantsImmunity => (Host(ModuleType.Ultimate)?.Trick?.Variant ?? 0) == 0;
	public bool OverclockImmune => OverclockActive && GrantsImmunity;
	// Flash Step on Complete can cover the first part of recovery. Leave its
	// usual gap before the next activation, even after a full combo lands.
	internal const float OverclockRecoverySeconds = MaxEvadeSeconds + EvadeRecovery;
	public float UltimateRecovery { get; private set; }
	private bool UltimateReady => UltimateCharge >= 1 && UltimateRecovery <= 0;
	private float _overclockRemaining;

	private void ChargeUltimate(float amount)
	{
		if (!OverclockActive && !IsDead && Loadout?.Ultimate != null)
		{
			bool ready = UltimateReady;
			UltimateCharge = Mathf.Min(1f, UltimateCharge + amount * (1 + Stats["ultimate_charge"] + Buff("overcharger")));
			if (!ready && UltimateReady) _sounds?.Play(GameAudio.Cue.Ready);
		}
	}

	private void UpdateUltimate(float delta)
	{
		if (UltimateRecovery > 0)
		{
			UltimateRecovery -= delta;
			if (UltimateRecovery < .00001f)
			{
				UltimateRecovery = 0;
				if (UltimateReady && Loadout?.Ultimate != null) _sounds?.Play(GameAudio.Cue.Ready);
			}
		}
		// A live cast keeps its original source even if the slot is emptied while paused.
		if (Loadout?.Ultimate == null && !OverclockActive) return;
		if (!OverclockActive && !(UltimateReady && Input.IsActionJustPressed("ultimate")))
		{
			if (TravellingRail) ChargeUltimate(delta * 0.12f);
			return;
		}
		_castingUltimate = true;
		try
		{
			if (!OverclockActive)
			{
				UltimateCharge = 0;
				_struck.Clear();
				_nextFlare = 0;
				_ultimateDuration = Loadout?.Ultimate?.Trick?.Duration(ModuleType.Ultimate) ?? 4f;
				_overclockRemaining = _ultimateDuration;
				PublishTrickStart(Loadout?.Ultimate?.DisplayName ?? "Overclock");
				FireSlot(ModuleType.Ultimate, TrickTrigger.OnStart);
				StartChannel(ModuleType.Ultimate);
			}
			else
			{
				_overclockRemaining = Mathf.Max(0, _overclockRemaining - delta);
				_ultimate.Time += delta;
				if (OverclockActive) RunChannel(delta);
				else
				{
					if (GrantsImmunity) UltimateRecovery = OverclockRecoverySeconds;
					StopChannel();
					FireSlot(ModuleType.Ultimate, TrickTrigger.OnComplete);
					_ultimate.Source = null;
				}
			}
		}
		finally { _castingUltimate = false; }
	}
	public Vector2 BoardFlipAngles => new(_trickAngleX, _trickAngleY);
	public float GrindBalance => _balanceValue / Mathf.Max(BalanceMaxOffset, 0.01f);
	public float JumpCharge => _jumpChargeTime / Mathf.Max(MaxJumpHoldTime, 0.01f);

	private int _baseHealth, _hullLevel, _ollieLevel;
	internal float DriveTuning { get; private set; }
	internal bool OnSuspension => _activeRail?.Suspended == true;
	public float Life => _life;
	public float Capacity => _capacity;
	public float Barrier => _shield + _normal.Shield + _ultimate.Shield;
	public float GroundSpeed => MoveSpeed * (1 + Stats["ground_speed"]);
	public float RailSpeedLimit => MaxRailSpeed * (1 + Stats["grind_speed"]);
	public float LaunchSpeed => -JumpVelocity * Mathf.Sqrt(1 + Stats["launch_height"]) + _resolvedEffects.LaunchHeightBonus;
	public float LandingDegrees => LandingToleranceDegrees * (1 + Stats["landing_tolerance"]);
	public float RecoveryProtection => InvulnerabilityDuration * (1 + Stats["invulnerability_duration"]);
	private float _attackScale = 1, _hitScale = 1;
	internal void ConfigureRider(PlayerLoadout loadout, GameData data, int power = 100)
	{
		DriveTuning = Mathf.Clamp((data.OllieLevel + data.HullLevel + data.Reactor) / (2f * GameState.MaxLevel), 0, 1);
		_hullLevel = data.HullLevel;
		if (data.CampaignVersion > 0)
		{
			_baseHealth = Campaign.Hull(data);
			_hullLevel = 0;
			_attackScale = Campaign.AttackScale(data);
			_hitScale = 10 * Mathf.Pow(power / 100f, .75f);
		}
		_ollieLevel = data.OllieLevel;
		SetLoadout(loadout);
	}

	public bool IsDead => _life <= 0;

	public void ReviveAt(Vector2 position)
	{
		ResetTransientState();
		_nearbyRail = null;
		Velocity = Vector2.Zero;
		GlobalPosition = position;
		_previousBoardContactPoint = GetRailContactPoint();
		_life = _capacity;
		_invulnerabilityTimeRemaining = RecoveryProtection;
		_visual.SelfModulate = _baseColor;
	}

	public ResolvedModuleEffects ResolvedEffects => _resolvedEffects;

	public float RailArmorTimeRemaining => _railArmorTimeRemaining;

	public float InvulnerabilityTimeRemaining => _invulnerabilityTimeRemaining;

	private float _life, _capacity;
	public int CurrentHealth => Mathf.CeilToInt(_life);
	public bool HullDamaged { get; private set; }

	public uint TrickStartSequence { get; private set; }

	public string LastStartedTrickName { get; private set; } = string.Empty;

	public IReadOnlyList<string> CurrentComboTrickSequence => _sequence.Names;

	public string CurrentComboSummary => _sequence.Summary;

	public string LastLandedComboSummary { get; private set; } = string.Empty;

	public float LandedComboDisplayTimeRemaining { get; private set; }

	private GameAudio _sounds;
	internal RideDiagnostics? Diagnostics;
	internal float BoardDegrees => Mathf.RadToDeg(GetBoardAngle());
	internal float GroundDegrees => Mathf.RadToDeg(_groundTilt);
	public override void _Ready()
	{
		var state = GetNode<GameState>("/root/GameState");
		_sounds = state.Sounds;
		_controls = state.Settings;
		// A continuous socket refreshes its visual several times. Only the
		// first activation gets the accent; attack pulses still feed the mix.
		AttackShown += cue =>
		{
			if (!cue.Activation || !cue.Held || !Running.Ran) _sounds.Cast(cue);
		};
		HullImpact += _sounds.Impact;
		Intercepted += (_, _) => _sounds.Play(GameAudio.Cue.Block, -3, 1.18f);
		DamageDealt += (enemy, point, dealt, _, _, _, critical, periodic, _) =>
			_sounds.EnemyHit(enemy, point.X - GlobalPosition.X, dealt, critical, periodic);
		AddToGroup("player");
		_boardContact = GetNode<Marker2D>("BoardContact");
		_hull = GetNode<CollisionShape2D>("CollisionShape2D");
		_visualContainer = GetNode<Node2D>("VisualContainer");
		_boardVisual = GetNode<Sprite2D>("VisualContainer/BoardSprite");
		_visual = GetNode<Sprite2D>("VisualContainer/PlayerSprite");
		_baseColor = _visual.SelfModulate;
		_boardVisualBasePosition = _boardVisual.Position;
		_boardVisualBaseScale = _boardVisual.Scale;
		_airRotation = Rotation;
		_previousBoardContactPoint = GetRailContactPoint();
		if (_baseHealth == 0) _life = _capacity = MaxHealth;
		CreateBalanceIndicator();
		FloorSnapLength = FloorSnapDistance;
		FloorMaxAngle = Mathf.DegToRad(FloorMaxAngleDegrees);
	}

	public void SetLoadout(PlayerLoadout loadout) => ApplyLoadout(loadout, false);

	// Swapping in the pause menu must not restart an action, heal a damaged
	// rider, or clear the combo's once-only bonuses.
	internal void SwapLoadout(PlayerLoadout loadout) => ApplyLoadout(loadout, true);

	private void ApplyLoadout(PlayerLoadout loadout, bool riding)
	{
		if (_baseHealth == 0) _baseHealth = MaxHealth;
		float missing = _capacity - _life;
		float integrity = _capacity > 0 ? _life / _capacity : 1;
		bool dead = _capacity > 0 && IsDead;
		if (riding)
		{
			if ((HasActiveTrick() || IsGrinding) && _normal.Source == null)
			{
				var type = IsGrinding ? ModuleType.Grind : IsGrabbing ? ModuleType.Grab : ModuleType.Flip;
				_normal.Duration = TrickSeconds(type);
				_normal.Source = Host(type);
			}
			if (OverclockActive) _ultimate.Source ??= Loadout?.Ultimate;
		}
		else
		{
			ResetSynergies();
			_flipEffects = _grabEffects = new();
		}
		float driveBefore = 1 + MomentumBonus;
		Loadout = loadout;
		Stats.Resolve(loadout);
		Momentum = Mathf.Min(Momentum,MaxMomentum);
		// Apply a board swap once to the speed we already carry. Removing
		// capacity or a speed bonus must also remove its contribution to a coast.
		if (riding && driveBefore != 1 + MomentumBonus)
		{
			float ratio = (1 + MomentumBonus) / driveBefore;
			if (IsGrinding) _railSpeed *= ratio;
			Velocity = new Vector2(Velocity.X * ratio, IsGrinding ? Velocity.Y * ratio : Velocity.Y);
		}
		_resolvedEffects = ModuleEffectResolver.Resolve(loadout);
		for (int key = 1; key <= PlayerLoadout.TrickCount; key++)
			_trickEffects[key - 1] = loadout.TrickFor(key) is { } item ? ModuleEffectResolver.ResolveModule(item) : new();
		_resolvedEffects.LaunchHeightBonus += 16f * _ollieLevel;
		_capacity = (_baseHealth + _hullLevel) * (1 + Stats["max_life"]);
		MaxHealth = Mathf.CeilToInt(_capacity);
		_life = riding ? _capacity * integrity : dead ? 0 : Mathf.Max(0, _capacity - missing);
	}

	public void SetNearbyRail(GrindRail rail)
	{
		_nearbyRail = rail;
	}

	public void ClearNearbyRail(GrindRail rail)
	{
		if (_nearbyRail == rail)
		{
			_nearbyRail = null;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		var deltaSeconds = (float)delta;
		LandedComboDisplayTimeRemaining = Mathf.Max(0.0f, LandedComboDisplayTimeRemaining - deltaSeconds);
		LandingReadout = Mathf.Max(0,LandingReadout-deltaSeconds);

		if (IsDead)
		{
			ResetBoosters();
			CancelActiveTrick();
			ClearQueuedTrick();
			CancelJumpCharge();
			ResetComboAndFallState();
			Velocity = Vector2.Zero;
			UpdateBoardAnimationTilt(deltaSeconds);
			return;
		}

		UpdateUltimate(deltaSeconds);
		TickEffects(deltaSeconds);
		TickSockets(deltaSeconds);
		var velocity = Velocity;
		var inputDirection = RideAxis();
		var wasOnFloor = IsOnFloor();
		var gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity") * GravityScale;
		_landingArmor = Mathf.Max(0, _landingArmor - deltaSeconds);
		_railArmorTimeRemaining = Mathf.Max(0.0f, _railArmorTimeRemaining - deltaSeconds);
		_invulnerabilityTimeRemaining = Mathf.Max(0.0f, _invulnerabilityTimeRemaining - deltaSeconds);
		_railAttachCooldownRemaining = Mathf.Max(0.0f, _railAttachCooldownRemaining - deltaSeconds);
		_grindIntentTimeRemaining = Mathf.Max(0.0f, _grindIntentTimeRemaining - deltaSeconds);
		_travelIntentTimeRemaining = Mathf.Max(0.0f, _travelIntentTimeRemaining - deltaSeconds);
		UpdateBoostTimers(deltaSeconds);

		UpdateDamageFlash();
		UpdateLooseBoards(deltaSeconds);
		if (IsRecovering)
		{
			StepRecovery(deltaSeconds, gravity);
			return;
		}
		PassageTile? passage = null;
		bool drifting = false;
		if (GetParent() is World ride)
		{
			UpdateRideStyle(ref velocity,deltaSeconds);
			var tile = ride.ActiveLevel.TileGenerator.ActiveTiles[ride.SegmentIndex];
			if (RideWallStep(tile.Wall, velocity, inputDirection, deltaSeconds,gravity)) return;
			passage = tile as PassageTile;
			if (passage is { Kind:Passage.LowGravity } && passage.InsideField(Position.X))
			{
				// Ease back to normal gravity above the suspended rock line.
				float height = passage.Position.Y + passage.LeftGroundY - Position.Y;
				gravity *= Mathf.Lerp(PocketGravity, 1, Mathf.SmoothStep(150, 245, height));
				drifting = passage.BigDrop && Position.X-passage.Position.X >= passage.Lip.EndX;
			}
			if (passage?.InsideOutage(Position.X) == true)
			{
				Fly(passage,velocity,inputDirection,deltaSeconds);
				return;
			}
			if (BoostersActive)
			{
				ResetBoosters();
				// A held thrust key shouldn't spin Ren into the first landing.
				_exitSteering = Mathf.Sign(inputDirection);
				_sounds.Play(GameAudio.Cue.Seal,-4);
			}
			if (passage != null && passage.Carry(this,ride,deltaSeconds))
			{
				CancelJumpCharge();
				_previousBoardContactPoint = GetRailContactPoint();
				return;
			}
		}
		// Start rail sweeps at the destination after an instant phase transfer.
		var previousBoardContactPoint = GetRailContactPoint();
		if (wasOnFloor && !IsGrinding) BalanceManual(ref velocity, ref inputDirection, deltaSeconds);
		UpdateGrindIntent();
		UpdateTravelIntent(inputDirection, velocity.X);
		UpdateJumpCharge(deltaSeconds, wasOnFloor, _activeRail != null);
		if (wasOnFloor || _exitSteering != Mathf.Sign(inputDirection)) _exitSteering = 0;
		if (_coastToDeck && _exitSteering != 0) inputDirection = 0;
		UpdateRotationInput(_exitSteering == 0 ? inputDirection : 0, deltaSeconds, wasOnFloor, ref velocity.X);
		if (HasActiveTrick() && Mathf.Abs(velocity.X) >= ManualMinimumSpeed && GetParent() is World)
			ChangeMomentum(TrickMomentum(deltaSeconds),ref velocity.X);
		UpdateTrickState(deltaSeconds, wasOnFloor);
		UpdateStrikes();

		if (_activeRail != null)
		{
			HandleGrinding(ref velocity, inputDirection, deltaSeconds, gravity);
			FinishRideStep(velocity, deltaSeconds);
			return;
		}

		if (!wasOnFloor)
		{
			velocity.Y += gravity * deltaSeconds * (HoldingGrab && velocity.Y >= 0 ? _grabEffects.HangTimeGravityMultiplier : 1f)
				* (velocity.Y >= 0 ? Mathf.Max(.15f, 1 + Stats["fall_gravity"] - Buff("lift")) : 1);
			if (drifting) velocity.Y = Mathf.Min(velocity.Y, PocketFallSpeed);
			if (Sustained("softfall") > 0) velocity.Y = Mathf.Min(velocity.Y, 240);
			if (HoldingGrab && Power(TrickEffect.SoftfallField) > 0)
				velocity.Y = Mathf.Min(velocity.Y, 330 / (1 + 0.5f * Power(TrickEffect.SoftfallField)));
		}

		if (TryStartBufferedGrinding(previousBoardContactPoint, GetRailContactPoint(), ref velocity, inputDirection, deltaSeconds, gravity, wasOnFloor))
		{
			FinishRideStep(velocity, deltaSeconds);
			return;
		}

		if (TryReleaseJump(ref velocity, inputDirection, false, gravity))
		{
			Velocity = velocity;
			MoveAndSlide();
			_previousBoardContactPoint = GetRailContactPoint();
			UpdateBoardAnimationTilt(deltaSeconds);
			return;
		}

		ApplyHorizontalMovement(ref velocity, inputDirection, deltaSeconds, wasOnFloor, gravity, passage);
		if (passage is { Kind:Passage.ReefJets or Passage.Geyser } && passage.CatchVent(Position))
		{
			bool molten = passage.Kind == Passage.Geyser;
			float height = molten ? GeyserLaunchHeight : ReefLaunchHeight;
			float rise = Mathf.Max(0, height - (passage.Position.Y + passage.LeftGroundY - Position.Y));
			velocity.Y = Mathf.Min(velocity.Y,-Mathf.Sqrt(2 * gravity * rise));
			// Holding forward through an automatic launch should land level.
			// Intentional ollies, trick keys and mid-flight steering still work.
			if (wasOnFloor) _exitSteering = Mathf.Sign(inputDirection);
			_sounds.Play(molten ? GameAudio.Cue.Ignite : GameAudio.Cue.Wake,-2);
		}
		_landingSpeed = velocity.Y;
		var incoming = velocity;

		float beforeX = Position.X;
		Velocity = velocity;
		MoveAndSlide();
		// On a flush concave ridge, the leading corner can catch an endpoint
		// while the solver still reports only floor and full forward speed.
		// Retry just that stalled step above the seam, sweeping for obstacles.
		if (wasOnFloor && IsOnFloor() && !IsOnWall() && Mathf.Abs(velocity.X)>1 &&
			Mathf.IsEqualApprox(Position.X-beforeX,0) && GetParent() is World trail &&
			trail.ActiveLevel.TileGenerator.ActiveTiles[trail.SegmentIndex].NaturalGround &&
			GetLastSlideCollision()?.GetColliderShape() is CollisionShape2D { Shape:ConcavePolygonShape2D } &&
			!TestMove(GlobalTransform,Vector2.Up*.5f))
		{
			Position += Vector2.Up*.5f;
			Velocity = velocity;
			MoveAndSlide();
			ApplyFloorSnap();
		}
		// A box corner within SafeMargin of a curve vertex can report a wall
		// instead of the slope. Probe half a pixel uphill, keeping the rider's X.
		if (wasOnFloor && !IsOnFloor() && velocity.Y > -30 &&
			GetParent() is World world && world.ActiveLevel.TileGenerator.ActiveTiles[world.SegmentIndex].NaturalGround)
		{
			Vector2 before = Position;
			Position -= Vector2.Right * (.5f * Mathf.Sign(velocity.X));
			ApplyFloorSnap();
			Position = new Vector2(before.X, Position.Y);
		}

		velocity = Velocity;
		// Walking off, a launch pad and a socket rebound all lift the tail.
		// Only an intentional ollie (handled above) links the manual.
		if (IsManual && !IsOnFloor()) EndManual();
		// Only walking off terrain grants grace. Jump and rail exits return earlier.
		if (wasOnFloor && !IsOnFloor() && incoming.Y >= 0)
		{
			_edgeGrace = CoyoteSeconds * (1 + (_isChargingJump ? Stats["edge_grace"] : 0));
			// Riding straight off a high ledge stays level. A new direction
			// still spins the board, and a deliberate ollie uses normal controls.
			if (passage is { BigDrop:true } && Mathf.Abs(Position.Y-passage.Position.Y-passage.Lip.EndY)<2
				&& Position.X-passage.Position.X >= passage.Lip.EndX)
				_exitSteering = Mathf.Sign(inputDirection);
		}

		if (RejectInvalidLanding(wasOnFloor, incoming, ref velocity))
		{
			_previousBoardContactPoint = GetRailContactPoint();
			return;
		}
		else if (IsOnFloor())
		{
			UpdateGroundRotationState();
		}

		if (_activeRail == null && TryStartBufferedGrinding(previousBoardContactPoint, GetRailContactPoint(), ref velocity, inputDirection, deltaSeconds, gravity, wasOnFloor))
		{
			FinishRideStep(velocity, deltaSeconds, alreadyMoved: true);
			return;
		}

		_previousBoardContactPoint = GetRailContactPoint();
		UpdateVisualRotation(deltaSeconds, GetTargetRotation());
		UpdateBoardAnimationTilt(deltaSeconds);
	}

	public bool GodMode { get; set; }

	public void TakeDamage(int amount) => ReceiveHit(amount, null);

	public void ReceiveHit(int amount, EnemyBase? source, bool bullet = false, bool hazard = false, bool explosion = false)
		=> ReceiveImpact(amount, source, bullet, hazard, explosion,
			source == null ? Vector2.Up : AimPoint(source).DirectionTo(RiderCenter));

	internal void ReceiveImpact(int amount, EnemyBase? source, bool bullet, bool hazard, bool explosion,
		Vector2 incoming, MineralType? element = null, Vector2? round = null)
	{
		if (amount <= 0 || IsDead) return;

		if (GodMode)
		{
			if (!Evading && _invulnerabilityTimeRemaining <= 0) _invulnerabilityTimeRemaining = InvulnerabilityDuration;
			return;
		}
		if (Evading || _invulnerabilityTimeRemaining > 0)
		{
			HullImpact?.Invoke(new(incoming, element, round, 0, Evading ? MineralType.Solar : null));
			return;
		}

		// Compare to the same hit without active defenses. Passive damage reduction
		// and the rider's separate knockback stat still apply independently.
		bool contact = source != null && !bullet && !explosion;
		float passive = 1 - Stats.Reduction(IsGrinding, !IsOnFloor(), bullet, contact, _life * 2 < _capacity,
			explosion, Velocity.Length() > MoveSpeed, source != null && GlobalPosition.DistanceSquaredTo(source.GlobalPosition) <= 80*80,
			source?.AirTarget == true, _life >= .8f * _capacity, airFlip: AirFlips > 0);
		float hitScale = _hitScale * (source?.PatrolDamage ?? 1);
		float exposed = Mathf.RoundToInt(amount * hitScale) * passive;
		int remaining = amount - LegacyArmor;
		float barrier = Barrier;
		MineralType? guard = null;
		float damage = remaining <= 0 ? 0 : Defend(Mathf.RoundToInt(remaining * hitScale),
			source, bullet, hazard, contact, passive, out guard);
		bool broken = barrier > 0 && Barrier <= 0;
		if (OverclockImmune) damage = 0;
		element ??= explosion ? MineralType.Cinder : hazard ? MineralType.Solar : null;
		if (exposed > damage) HullFeedback?.Invoke(exposed - damage, "block");
		if (damage <= 0)
		{
			HullImpact?.Invoke(new(incoming, element, round, 0, guard, ShieldBroken:broken));
			return;
		}
		float through = Mathf.Min(1, damage / exposed);
		HullDamaged = true;
		float before = _life;
		_life = Mathf.Max(0, before - damage);
		if (IsDead) _sounds?.Play(GameAudio.Cue.Break, 0, .74f);
		else if (before > _capacity*.25f && _life <= _capacity*.25f) _sounds?.Play(GameAudio.Cue.LowHull);
		bool braced = !IsDead && (source != null || bullet) && Buff("safety_net") > 0;
		if (!braced) BreakLine();
		// The impact listener needs the final hull state to identify a lethal hit.
		string cause = !IsDead ? "" : source switch
		{
			CombatDroneEnemy { IsWarden:true } boss => Campaign.Guardians[boss.Sector],
			CombatDroneEnemy { IsGuardian:true } => "Sentinel",
			CombatDroneEnemy { IsTurret:true } => "Turret",
			BiomeMob mob => mob.Species.Name,
			BombBot => "Bomb bot",
			RaiderEnemy => "Raider",
			DroneEnemy or CombatDroneEnemy => "Drone",
			_ => bullet ? "Projectile" : hazard ? "Hazard" : explosion ? "Explosion" : ""
		};
		HullImpact?.Invoke(new(incoming, element, round, through, guard, braced, broken, cause));
		HullFeedback?.Invoke(before - _life, "hit");
		Diagnostics?.Hurt(source?.GetType().Name ?? (hazard ? "hazard" : bullet ? "projectile" : "other"),
			before - _life, IsDead);
		if (braced) Consume("safety_net");
		else if (!IsDead && (source != null || bullet))
		{
			if (HasActiveTrick()) { CancelActiveTrick(); ClearQueuedTrick(); }
			float direction = Mathf.Abs(incoming.X) > .01f ? Mathf.Sign(incoming.X)
				: source == null ? -GetVisualTravelDirection() : Mathf.Sign(GlobalPosition.X - source.GlobalPosition.X);
			float push = direction * 70 * through * (1 + Stats["knockback_received"]);
			if (!IsGrinding) _pendingBoostImpulse.X += push;
			else if (!StickyGrind) _balanceValue += push / 280;
		}
		if (hazard && Buff("purge") == 0) Store("shock_slow", .25f, 1.2f * (1 + Stats["harmful_duration"]));
		_invulnerabilityTimeRemaining = RecoveryProtection;

		if (CurrentHealth <= 0)
		{
			ClearSockets();
			Velocity = Vector2.Zero;
			_visual.SelfModulate = new Color(0.35f, 0.35f, 0.35f, 1.0f);
		}
	}

	private void UpdateDamageFlash()
	{
		if (_invulnerabilityTimeRemaining > 0.0f)
		{
			var flashOn = Mathf.PosMod(Time.GetTicksMsec() / 100, 2) == 0;
			_visual.SelfModulate = flashOn ? new Color(1.0f, 0.45f, 0.45f, 1.0f) : _baseColor;
			return;
		}

		_visual.SelfModulate = _baseColor;
	}
}
