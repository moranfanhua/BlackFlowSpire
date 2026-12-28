shader_type canvas_item;
render_mode unshaded;

uniform sampler2D wipe : filter_linear;

void fragment() {
    float field = texture(wipe, UV).r;
    float reveal = smoothstep(0.0, 0.4, field + 1.0 - COLOR.g * 2.0);
    vec4 sprite = texture(TEXTURE, UV);
    COLOR = vec4(sprite.rgb, sprite.a * COLOR.a * reveal);
}
