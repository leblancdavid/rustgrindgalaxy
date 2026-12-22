using Godot;

public partial class Main : Node
{
    public override void _Ready()
    {
        Callable.From(() => GetTree().ChangeSceneToFile("res://scenes/game/MissionTerminal.tscn")).CallDeferred();
    }
}
