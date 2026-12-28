shader_type canvas_item;
render_mode unshaded;

uniform sampler2D noise_map : repeat_enable, filter_linear;
uniform sampler2D dissolve : repeat_enable, filter_linear;
uniform vec2 drift = vec2(-0.52, 0.0);
uniform vec2 strength = vec2(0.2, 0.0);
uniform float softness = 0.804;
uniform bool bird = false;

// The clip encodes distortion and dissolve in vertex R/G, not a tint.
void fragment() {
    vec2 displacement = texture(noise_map, UV * 0.7 + TIME * drift).rg - 0.5;
    vec2 uv = UV + displacement * strength * COLOR.r;
    vec4 sprite = texture(TEXTURE, uv);
    if (!bird) {
        float field = texture(dissolve, uv * vec2(1.5, 1.0)).r;
        sprite.a *= smoothstep(0.0, softness, field + 1.0 - COLOR.g * (1.0 + softness));
    }
    COLOR = vec4(sprite.rgb, sprite.a * COLOR.a);
}
