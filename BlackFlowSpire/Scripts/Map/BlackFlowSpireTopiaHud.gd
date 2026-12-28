extends Control

const DESIGN_SIZE := Vector2(1422.222222, 800.0)

var _has_practopia := false
var _has_utopia := false

func _ready() -> void:
	resized.connect(_layout)
	$Canvas/Backdrop.pressed.connect(_close_window)
	$Canvas/PanelWeatherWindow/WeatherView/Layout.resized.connect(_sync_bg_frames)
	$Canvas/PanelWeatherWindow/VariationView/Layout.resized.connect(_sync_bg_frames)
	for view in $Canvas/PanelWeatherWindow.get_children():
		var scroll: ScrollContainer = view.get_node("Layout/DescMargin/Scroll")
		var box: VBoxContainer = scroll.get_node("DescBox")
		box.minimum_size_changed.connect(_fit_description.bind(scroll, box))
	_close_window()
	_layout()

func _fit_description(scroll: ScrollContainer, box: VBoxContainer) -> void:
	var layout := scroll.get_parent().get_parent() as VBoxContainer
	var fixed := layout.get_combined_minimum_size().y - scroll.get_combined_minimum_size().y
	scroll.custom_minimum_size.y = minf(box.get_combined_minimum_size().y, maxf(1, 512 - fixed))
	_sync_bg_frames.call_deferred()

func _layout() -> void:
	var factor := minf(size.x / DESIGN_SIZE.x, size.y / DESIGN_SIZE.y)
	if factor <= 0.0:
		return
	$Canvas.scale = Vector2.ONE * factor
	$Canvas.size = size / factor

func _sync_bg_frames() -> void:
	var w_h: float = $Canvas/PanelWeatherWindow/WeatherView/Layout.get_combined_minimum_size().y
	$Canvas/PanelWeatherWindow/WeatherView/BgFrame.offset_bottom = w_h + 11.5
	var v_h: float = $Canvas/PanelWeatherWindow/VariationView/Layout.get_combined_minimum_size().y
	$Canvas/PanelWeatherWindow/VariationView/BgFrame.offset_bottom = v_h + 11.5

func bind_state(data: Dictionary) -> void:
	_has_practopia = bool(data.get("has_practopia", false))
	_has_utopia = bool(data.get("has_utopia", false))
	if not (_has_practopia or _has_utopia):
		_close_window()
		return

	if _has_practopia:
		var main_tex: Texture2D = data.get("main_icon")
		var sub_tex: Texture2D = data.get("sub_icon")
		var is_pos := bool(data.get("is_positive", false))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/Title/IconContainer/WeatherIconItem.call("bind_weather", main_tex, sub_tex, is_pos, false)
		$Canvas/PanelWeatherWindow/WeatherView/Layout/Title/BadTitleBg.visible = not is_pos
		$Canvas/PanelWeatherWindow/WeatherView/Layout/Title/GoodTitleBg.visible = is_pos
		$Canvas/PanelWeatherWindow/WeatherView/Layout/Title/WeatherName.text = str(data.get("weather_title", ""))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/Title/LevelBadge/LevelLabel.text = str(data.get("weather_level", ""))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/DescMargin/Scroll/DescBox/ConstText.text = str(data.get("weather_const", ""))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/DescMargin/Scroll/DescBox/EffectText.text = str(data.get("weather_effect", ""))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/DescMargin/Scroll/DescBox/DescText.text = str(data.get("weather_desc", ""))
		$Canvas/PanelWeatherWindow/WeatherView/Layout/BadWeatherHint.visible = not is_pos
		$Canvas/PanelWeatherWindow/WeatherView/Layout/BadWeatherHint/HintText.text = str(data.get("weather_bad_hint", ""))

	if _has_utopia:
		var var_tex: Texture2D = data.get("variation_icon")
		$Canvas/PanelWeatherWindow/VariationView/Layout/Title/IconContainer/WeatherIconItem.call("bind_variation", var_tex)
		$Canvas/PanelWeatherWindow/VariationView/Layout/Title/VariationName.text = str(data.get("variation_title", ""))
		$Canvas/PanelWeatherWindow/VariationView/Layout/DescMargin/Scroll/DescBox/ConstText.text = str(data.get("variation_const", ""))
		$Canvas/PanelWeatherWindow/VariationView/Layout/DescMargin/Scroll/DescBox/EffectText.text = str(data.get("variation_effect", ""))
		$Canvas/PanelWeatherWindow/VariationView/Layout/DescMargin/Scroll/DescBox/DescText.text = str(data.get("variation_desc", ""))

	# Mirrors RL06MenuWeatherWindow.Render: show WeatherView for Practopia or VariationView for Utopia.
	$Canvas/PanelWeatherWindow/WeatherView.visible = _has_practopia
	$Canvas/PanelWeatherWindow/VariationView.visible = not _has_practopia and _has_utopia
	for view in $Canvas/PanelWeatherWindow.get_children():
		var scroll: ScrollContainer = view.get_node("Layout/DescMargin/Scroll")
		scroll.scroll_vertical = 0
		_fit_description.call_deferred(scroll, scroll.get_node("DescBox"))

func toggle_window() -> void:
	if not (_has_practopia or _has_utopia):
		return
	_toggle_window()

func _toggle_window() -> void:
	var open: bool = not $Canvas/PanelWeatherWindow.visible
	$Canvas/PanelWeatherWindow.visible = open
	$Canvas/Backdrop.visible = open
	if open:
		_sync_bg_frames.call_deferred()

func _close_window() -> void:
	$Canvas/PanelWeatherWindow.visible = false
	$Canvas/Backdrop.visible = false
