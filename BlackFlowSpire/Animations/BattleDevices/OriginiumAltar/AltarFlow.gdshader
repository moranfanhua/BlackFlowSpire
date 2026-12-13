shader_type canvas_item;
render_mode unshaded, blend_add;
uniform sampler2D dissolve_map : repeat_enable;
varying vec4 tint;
void vertex() {
    tint = COLOR;
}
void fragment() {
    vec2 uv = UV + vec2(TIME * 0.28, 0.0);
    vec4 flow = texture(TEXTURE, uv);
    float noise = texture(dissolve_map, UV * 1.6 - vec2(TIME * 0.35, 0.0)).r;
    COLOR = vec4(tint.rgb * flow.rgb, tint.a * flow.a * smoothstep(0.12, 0.72, noise));
}
