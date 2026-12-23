using Godot;

public partial class PlayerController : CharacterBody2D
{
	private Vector2 GetSlopeTangent(Vector2 floorNormal)
	{
		var tangent = new Vector2(floorNormal.Y, -floorNormal.X).Normalized();
		return tangent.X < 0.0f ? -tangent : tangent;
	}

	private float GetBoardAngleDifferenceForSurface(Vector2 floorNormal)
	{
		return GetAngleDifference(GetSlopeTangent(floorNormal).Angle(), GetBoardAngle());
	}

	private bool IsWithinLandingTolerance(float surfaceAngle)
	{
		return Mathf.Abs(GetAngleDifference(surfaceAngle, GetBoardAngle())) <= GetLandingToleranceRadians();
	}

	private float GetLandingToleranceRadians()
	{
		return Mathf.DegToRad(Mathf.Max(0.0f, LandingDegrees + (IsGrinding ? 0 : LandingBonus)));
	}

	private bool IsWithinGrindEntryTolerance(float surfaceAngle)
	{
		return Mathf.Abs(GetAngleDifference(surfaceAngle, GetBoardAngle())) <= Mathf.DegToRad(Mathf.Max(0.0f, GrindEntryToleranceDegrees + 8 * Power(TrickEffect.GlideTransfer)));
	}

	private static float GetAngleDifference(float targetAngle, float currentAngle)
	{
		return NormalizeAngle(currentAngle - targetAngle);
	}

	private static float NormalizeAngle(float angle)
	{
		return Mathf.PosMod(angle + Mathf.Pi, Mathf.Tau) - Mathf.Pi;
	}

	private static float RideAxis() => Input.GetAxis(GameSettings.LeftAction, GameSettings.RightAction);
}
