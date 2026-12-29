extends Button

func bind_part(title: String, description: String, icon: String, category: String, uses: int, maximum: int, loaded: bool, value: int, original: int = -1) -> void:
	$Content.show()
	$Empty.hide()
	$Content/Name.text = title
	$Content/Description.text = description
	var changed := original >= 0 and original != value
	$Content/Price/Original.visible = changed
	$Content/Price/Original.text = str(original)
	var arrow := "↑" if value > original else "↓"
	$Content/Price/Amount.text = (arrow if changed else "") + str(value)
	$Content/Price/Amount.modulate = Color("ffda12") if changed else Color.WHITE
	$Content/Icon.bind_part(icon, category, uses, maximum, false)
	$Content/Type.texture = $Content/Icon/Type.texture
	$Content/Icon/Type.hide()
	$Frame/Background.modulate.a = 1.0
	$Equipped.visible = loaded
	$Loaded.visible = loaded
	disabled = false

func bind_empty() -> void:
	$Content.hide()
	$Empty.show()
	$Frame/Background.modulate.a = 0.5
	$Equipped.hide()
	$Loaded.hide()
	disabled = true
