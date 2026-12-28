extends Control

var _fade: Tween

func _ready() -> void:
	$PanelWeather/Hotspot.pressed.connect(_toggle_detail)
	$DetailBackdrop.pressed.connect(_set_detail.bind(false))
	hide_weather()

func hide_weather() -> void:
	visible = false
	$PanelWeather.visible = false
	_close_detail()

func bind_node_weather(data: Dictionary) -> void:
	if not bool(data.get("affected", false)):
		hide_weather()
		return
	visible = true
	$PanelWeather.visible = true
	_close_detail()
	var is_positive := bool(data.get("is_positive", false))
	var is_eye := bool(data.get("is_eye", false))
	$PanelWeather/WeatherIconItem.call("bind_weather", data.get("main_icon"), data.get("sub_icon"), is_positive, is_eye)
	$PanelDetailWeather/Margin/Scroll/VBox/TitleRow/TitleLabel.text = str(data.get("title", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/TitleRow/LevelBadge/LevelLabel.text = str(data.get("level", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/TagLabel.text = str(data.get("tag", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/EffectLabel.text = str(data.get("effect", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/RemoveHint.text = str(data.get("remove_hint", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/RemoveHint.visible = not is_positive and not is_eye
	$PanelDetailWeather/Margin/Scroll/VBox/EyeBox.visible = is_eye
	$PanelDetailWeather/Margin/Scroll/VBox/EyeBox/TextCol/NameBar/EyeName.text = str(data.get("eye_name", ""))
	$PanelDetailWeather/Margin/Scroll/VBox/EyeBox/TextCol/EyeHint.text = str(data.get("eye_hint", ""))

func _toggle_detail() -> void:
	_set_detail(not $DetailBackdrop.visible)

func _set_detail(open: bool) -> void:
	if _fade: _fade.kill()
	$DetailBackdrop.visible = open
	$PanelDetailWeather.show()
	_fade = create_tween()
	_fade.tween_property($PanelDetailWeather, "modulate:a", 1.0 if open else 0.0, 0.16)
	if not open: _fade.tween_callback($PanelDetailWeather.hide)

func _close_detail() -> void:
	if _fade: _fade.kill()
	$PanelDetailWeather/Margin/Scroll.scroll_vertical = 0
	$PanelDetailWeather.modulate.a = 0.0
	$PanelDetailWeather.hide()
	$DetailBackdrop.hide()
