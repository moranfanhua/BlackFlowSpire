extends Button

const FREE = preload("res://BlackFlowSpire/Images/Map/Movement/action_point_free.png")
const REACHABLE = preload("res://BlackFlowSpire/Images/Map/Movement/action_point_reachable.png")
const INSUFFICIENT = preload("res://BlackFlowSpire/Images/Map/Movement/action_point_unreachable.png")

# A route over budget still has a price. Other disabled states have no offer.
func bind_move(can_move: bool, insufficient: bool, drive: bool, hunt: bool, cost: int, amount: String) -> void:
	disabled = not can_move
	$WalkEffects.visible = can_move and not hunt and not drive
	$Effects.visible = can_move and not hunt and drive
	$HuntEffects.visible = can_move and hunt
	$InvalidRing.visible = not can_move
	$WalkText.visible = can_move and not drive
	$DriveText.visible = can_move and drive
	$WalkInvalidText.visible = insufficient and not drive
	$DriveInvalidText.visible = insufficient and drive
	$UnreachableText.visible = not can_move and not insufficient
	$Cost.visible = can_move or insufficient
	$Cost/Background.texture = INSUFFICIENT if insufficient else (FREE if cost == 0 else REACHABLE)
	$Cost/MoveCost.text = amount
