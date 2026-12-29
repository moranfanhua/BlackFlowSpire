extends SceneTree

# Run with Godot --headless --path . --script res://tests/VerifyMapBindings.gd
# The pack verifier also calls verify() after mounting the exported PCK.
const SCENES := {
	"BlackFlowSpireNodeDetails": {
		"%NodeIcon": "Control",
		"%NodeIcon/EditorPreview": "Control",
		"%NodeType": "Label",
		"%NodeTitle": "Label",
		"%NodeStatus": "Label",
		"%NodeDescription": "Label",
		"%NodeRules": "Label",
		"%EnemyIntelligence": "Button",
		"%EnemyIntelligence/Image": "TextureRect",
		"%MoveToSelectedNode": "Button",
		"%MoveToSelectedNode/Cost/MoveCost": "Label",
		"%MoveToSelectedNode/WalkText": "TextureRect",
		"%MoveToSelectedNode/UnreachableText": "TextureRect",
		"%MoveToSelectedNode/Effects": "Node2D",
		"%MoveToSelectedNode/WalkEffects": "Node2D",
		"%MoveToSelectedNode/WalkEffects/Core": "Sprite2D",
		"%MoveToSelectedNode/HuntEffects": "Node2D",
	},
	"BlackFlowSpireMovementMode": {
		"Outside": "Button",
		"Panel/Rows/Padding/List": "VBoxContainer",
		"Panel/Finish": "Button",
		"Confirm/Card/Accept": "Button",
		"Confirm/Card/Cancel": "Button",
	},
	"Hunt/BlackFlowSpireHuntNotice": {
		"%Artwork": "Control",
		"%Artwork/%ConfirmHunt": "Button",
	},
	"Hunt/BlackFlowSpireHuntDetails": {
		"Canvas/Title": "Label",
		"Canvas/Description": "Label",
		"Canvas/Availability": "Label",
		"%StartHuntBattle": "Button",
		"%EnemyIntelligence": "Button",
		"%EnemyIntelligence/Image": "TextureRect",
	},
	# PartsUi.Attach instantiates this separately from the details panel.
	"BlackFlowSpireActionPoints": {
		"%ActionPointsValue": "Label",
		"Change": "Control",
	},
}


func _initialize() -> void:
	var failure := verify()
	if not failure.is_empty():
		push_error(failure)
		quit(1)
		return
	print("Map scene bindings verified.")
	quit(0)


static func verify() -> String:
	for scene_name in SCENES:
		var path := "res://BlackFlowSpire/Scenes/Map/%s.tscn" % scene_name
		var scene := load(path) as PackedScene
		if scene == null:
			return "Missing map scene: " + path
		var instance := scene.instantiate()
		if instance == null:
			return "Cannot instantiate map scene: " + path
		var failure := _check(instance, SCENES[scene_name])
		instance.free()
		if not failure.is_empty():
			return path + ": " + failure
	return ""


static func _check(instance: Node, bindings: Dictionary) -> String:
	if not instance is Control:
		return "Expected a Control root."
	for path in bindings:
		var child := instance.get_node_or_null(path)
		if child == null or not child.is_class(bindings[path]):
			return "Expected %s at %s." % [bindings[path], path]
	if instance.find_child("ArtifactTravelReserved", true, false) != null:
		return "The unimplemented artifact travel button must not be displayed."
	if bindings.has("%ActionPointsValue") and not instance.has_method("bind_movement"):
		return "Missing bind_movement method."
	return ""
