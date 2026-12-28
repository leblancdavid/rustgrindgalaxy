using Godot;
using System.Collections.Generic;

public partial class PlayerController
{
	private const float PushOff = .72f;
	private float _recoveryDuration, _impactAngle, _fallSide;
	private int _fallFacing;
	internal bool IsRecovering => _recoveryDuration > 0;
	internal float RecoveryProgress { get; private set; }
	internal float BoardCharge => IsRecovering ? Phase(PushOff, .94f, RecoveryProgress) : 1;
	internal float BeamCharge => IsRecovering ? Phase(PushOff, .83f, RecoveryProgress) : 1;

	internal static float Phase(float start, float end, float time)
	{
		float t = Mathf.Clamp((time-start)/(end-start), 0, 1);
		return t*t*(3-2*t);
	}

	private ShaderMaterial _beamMask, _formingBoard;

	private void ApplyRecoveryPose(float dt)
	{
		float t = RecoveryProgress;
		float angle = Mathf.Abs(_impactAngle);
		float push = Phase(.47f, PushOff, t);
		float rise = Phase(PushOff, .88f, t);
		// Shallow misses buckle, side impacts sprawl, inverted landings roll over a shoulder.
		float tilt;
		if (angle > 2.25f)
			tilt = Mathf.Lerp(angle, Mathf.Tau-1.42f, Phase(0, .36f, t)) - Mathf.Tau;
		else if (angle > .95f)
			tilt = Mathf.Lerp(angle, 1.46f, Phase(0, .22f, t)) + .12f*Mathf.Sin(Phase(0,.33f,t)*Mathf.Pi);
		else
			tilt = Mathf.Lerp(angle, .68f, Phase(0, .23f, t)) + .38f*Mathf.Sin(Phase(0,.26f,t)*Mathf.Pi);
		tilt *= _fallSide * (1-push);
		float height = Mathf.Lerp(26, angle > .95f ? 11 : 15, Phase(0,.28f,t));
		height = Mathf.Lerp(height, 16, push);
		height = Mathf.Lerp(height, 26, rise);
		RideFacing = _facing = _fallFacing;
		ResetPose();
		_visual.Rotation = tilt;
		_visual.Position = new Vector2(0, 4-height);
		SetRipplesActive(BeamCharge > 0);
		if (BeamCharge > 0) UpdateRipples(dt);
		UpdateBoardFx(dt, false, false, false);
		UpdateBoardVisual(dt, false, false);
		_boardVisual.Visible = BoardCharge > 0;
		_beamMask ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/player/BeamMask.gdshader") };
		_formingBoard ??= BoardDissolve();
		_visual.Material = _beamMask;
		_boardVisual.Material = _formingBoard;
		_beamMask.SetShaderParameter("charge", BeamCharge);
		_formingBoard.SetShaderParameter("charge", BoardCharge);
	}

	private void BeginRecovery(Vector2 incoming, float floorAngle, float error)
	{
		_sounds.Play(GameAudio.Cue.Crash);
		var normal = GetFloorNormal();
		var tangent = GetSlopeTangent(normal);
		float speed = incoming.Dot(tangent);
		float impact = Mathf.Max(0, -incoming.Dot(normal));
		_fallFacing = Mathf.Abs(speed) > 5 ? Mathf.Sign(speed) : _facing;
		_impactAngle = NormalizeAngle(error + _trickRotationOffset);
		_fallSide = Mathf.Abs(_impactAngle) < .12f ? _fallFacing : Mathf.Sign(_impactAngle);
		EjectBoard(normal, tangent, speed, impact);
		CancelActiveTrick();
		ClearQueuedTrick();
		CancelJumpCharge();
		FailCurrentCombo();
		_bufferedKey = TrickKind.None;
		_grindIntentTimeRemaining = _airRotationRamp = _failedLandingVisualBlend = 0;
		_flipProgress = _grindProgress = _boardAnimationTilt = _ollieTakeoffTilt = 0;
		UpdateGroundRotationState();
		_visualContainer.Rotation = floorAngle;
		_boardVisual.Position = _boardVisualBasePosition;
		_boardVisual.Rotation = 0;
		_boardVisual.Hide();
		float softfall = Consume("softfall");
		bool soft = softfall > 0;
		float saved = .35f * Mathf.Max(softfall, _touchdownRecovery > 0 ? 1 : 0);
		_recoveryDuration = Mathf.Clamp((.85f + Mathf.Abs(_impactAngle)*.08f)
			* (1 + Stats["landing_recovery"]) * (1 - saved), .5f, 1.4f);
		RecoveryProgress = 0;
		Velocity = tangent * (speed * .68f + _fallSide * 32)
			+ normal * (Mathf.Clamp(impact * .28f, 45, 145) * (soft ? .5f : 1));
	}

	private void StepRecovery(float dt, float gravity)
	{
		float t = RecoveryProgress;
		float next = t + dt / _recoveryDuration;
		var motion = Velocity + Vector2.Down * gravity * dt;
		// Keep the initial rebound even though the impact still reports floor contact.
		if (t > 0 && IsOnFloor() && t < PushOff)
		{
			var tangent = GetSlopeTangent(GetFloorNormal());
			float slide = Mathf.MoveToward(motion.Dot(tangent), 0, dt * 780);
			motion = tangent * slide - GetFloorNormal() * 12;
			if (next >= PushOff)
				motion = tangent * slide + Vector2.Up * Mathf.Sqrt(2 * gravity * 11);
		}
		else if (t < PushOff)
		{
			// Don't plant hands or push off over a gap.
			next = Mathf.Min(next, Mathf.Max(.38f, t));
		}
		Velocity = motion;
		MoveAndSlide();
		if (IsOnFloor())
		{
			UpdateGroundRotationState();
			_visualContainer.Rotation = _groundTilt;
		}
		_previousBoardContactPoint = GetRailContactPoint();
		RecoveryProgress = Mathf.Min(next, 1);
		if (next >= 1)
		{
			_sounds.Play(GameAudio.Cue.Reform);
			FinishRecovery();
		}
	}

	private void FinishRecovery()
	{
		_recoveryDuration = 0;
		_visual.Rotation = 0;
		_visual.Material = null;
		_boardVisual.Material = null;
		_boardVisual.Show();
		if (_animInit) ResetPose();
		_landSquash = _peakFallVy = 0;
	}

	private void ResetRecovery()
	{
		if (IsRecovering) FinishRecovery();
		foreach (var board in LooseBoards) board.Body.QueueFree();
		LooseBoards.Clear();
	}

	internal sealed class LooseBoard
	{
		public RigidBody2D Body;
		public Vector2 Flip;
		public ShaderMaterial Dissolve;
		public float Age;
		public float Charge => 1 - Phase(.08f, 1.5f, Age);
	}

	internal readonly List<LooseBoard> LooseBoards = new();
	private static ShaderMaterial BoardDissolve() => new()
	{
		Shader = GD.Load<Shader>("res://scripts/player/BoardDissolve.gdshader")
	};

	private void EjectBoard(Vector2 normal, Vector2 tangent, float speed, float impact)
	{
		// Layer zero keeps debris out of gameplay queries while it bounces off terrain.
		var body = new RigidBody2D
		{
			Name = "LooseBoard", TopLevel = true, CollisionLayer = 0, CollisionMask = this.CollisionMask,
			GravityScale = this.GravityScale,
			Position = GlobalPosition + normal * (5 + 18 * Mathf.Abs(Mathf.Sin(_impactAngle))),
			Rotation = _airRotation + _boardVisual.Rotation,
			LinearVelocity = tangent * (speed * .84f - _fallSide * 148) + normal * Mathf.Clamp(140 + impact * .42f, 140, 340),
			AngularVelocity = -_fallSide * (7 + Mathf.Min(9, impact * .018f)),
			PhysicsMaterialOverride = new PhysicsMaterial { Bounce = .46f, Friction = .34f },
			ContinuousCd = RigidBody2D.CcdMode.CastShape
		};
		body.AddChild(new CollisionShape2D { Shape = new CapsuleShape2D { Height = 40, Radius = 3 }, Rotation = Mathf.Pi/2 });
		var loose = new LooseBoard { Body = body, Flip = BoardFlipAngles, Dissolve = BoardDissolve() };
		body.AddChild(new Sprite2D { Texture = _boardVisual.Texture, Scale = _boardVisualBaseScale,
			Material = loose.Dissolve, ZIndex = 2 });
		AddChild(body);
		LooseBoards.Add(loose);
	}

	private void UpdateLooseBoards(float dt)
	{
		for (int i = LooseBoards.Count - 1; i >= 0; i--)
		{
			var board = LooseBoards[i];
			board.Age += dt;
			board.Dissolve.SetShaderParameter("charge", board.Charge);
			if (board.Age < 1.5f) continue;
			board.Body.QueueFree();
			LooseBoards.RemoveAt(i);
		}
	}
}
