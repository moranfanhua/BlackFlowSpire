shader_type canvas_item;
render_mode unshaded;

varying vec4 tint;
void vertex() {
    tint = COLOR;
}

void fragment() {
    // The source glow has its highest alpha at the outer corners.
    float falloff = 1.0 - smoothstep(0.30, 0.50, length(UV - vec2(0.5)));
    COLOR = vec4(tint.rgb, tint.a * texture(TEXTURE, UV).a * falloff);
}
