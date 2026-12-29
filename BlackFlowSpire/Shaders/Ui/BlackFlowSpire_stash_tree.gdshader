shader_type canvas_item;
render_mode unshaded;

uniform sampler2D wipe : filter_linear;

varying vec4 controls;

void vertex() {
    controls = COLOR;
}

void fragment() {
    float field = texture(wipe, UV).r;
    float reveal = smoothstep(0.0, 0.4, field + 1.0 - controls.g * 2.0);
    vec4 sprite = texture(TEXTURE, UV);
    if (controls.b > 0.0) {
        // The glow has a second wipe that closes behind the reveal.
        reveal *= smoothstep(0.0, 0.4, 2.0 - field - controls.b * 2.0);
        sprite.rgb *= 2.0;
    }
    COLOR = vec4(sprite.rgb, sprite.a * controls.a * reveal);
}
