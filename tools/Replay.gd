extends "res://tools/MissionSmoke.gd"

func run():
	var args = OS.get_cmdline_user_args()
	var seed = ""
	for arg in args:
		if arg.begins_with("--seed="):
			seed = arg.trim_prefix("--seed=")
	if not root.get_node("GameState").PrepareReplay("--last" in args, seed, false):
		push_error("Replay requires a debug build, --mission-smoke --campaign and --last or --seed=<signed integer>.")
		quit(1)
		return
	change_scene_to_file("res://scenes/world/World.tscn")
