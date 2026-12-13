shader_type canvas_item;
render_mode unshaded;

uniform sampler2D distortion : repeat_enable;
uniform sampler2D mask_tex : repeat_disable;

void fragment() {
    vec2 offset = texture(distortion, UV + TIME * vec2(0.1)).rg - 0.5;
    float flow = texture(TEXTURE, UV * 2.0 + TIME * vec2(0.1, -0.05) + offset * 0.05).r;
    float fade = smoothstep(0.213, 0.463, texture(mask_tex, UV).r);
    COLOR = vec4(0.69, 0.69, 0.69, 0.12 * flow * fade) * COLOR.a;
}
