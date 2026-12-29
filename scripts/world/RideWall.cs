using Godot;

// The shader and controller share the same tile-local rideable face.
internal sealed class RideWall(LevelTile tile)
{
    internal const float Left = 156, Right = 472, Bottom = 8, Lip = 216;
    internal const float RailHeight = 190, RailStart = 380, RailEnd = 1140;
    internal const int BonusDistance = 160;
    internal GrindRail? Rail { get; private set; }
    private bool _claimed;
    internal float Height(Vector2 point) => tile.GlobalPosition.Y + tile.LeftGroundY - point.Y;

    internal bool CanCatch(Vector2 point) =>
        point.X - tile.GlobalPosition.X is >= Left and <= Right && Height(point) is >= Bottom and <= Lip;

    internal bool Reveal(Vector2 point)
    {
        if (Rail != null || Height(point) < RailHeight || point.X >= tile.GlobalPosition.X + RailEnd) return false;
        // Adding the configured span also registers its live 3D model. Until
        // then a high jump can pass here without catching an invisible rail.
        Rail = GrindRail.Create();
        Rail.Name = "SkyRail";
        Rail.Position = new((RailStart + RailEnd) / 2, tile.LeftGroundY - RailHeight);
        Rail.Width = RailEnd - RailStart;
        Rail.Finish = GrindRail.Surface.Neon;
        tile.AddChild(Rail);
        return true;
    }

    internal bool Claim(GrindRail rail, float distance)
    {
        if (_claimed || rail != Rail || distance < BonusDistance) return false;
        _claimed = true;
        return true;
    }
}
