shader_type canvas_item;
render_mode unshaded;

uniform sampler2D noise_map : repeat_enable, filter_linear;
uniform sampler2D dissolve_map : repeat_enable, filter_linear;
uniform sampler2D ramp : source_color, repeat_enable, filter_linear;
uniform float speed = 0.4;
uniform bool target_ring = false;
varying vec4 tint;

void vertex() {
    tint = COLOR;
}

void fragment() {
    vec2 uv = UV;
    uv.y = 1.0 - uv.y;
    if (target_ring) {
        float distortion = texture(noise_map, uv * vec2(1.0, 0.5) + TIME * vec2(-0.1, -0.4)).r;
        vec2 offset = vec2(distortion - 0.5) * 0.1;
        float noise = texture(dissolve_map, uv * vec2(3.0, 1.0) + offset - TIME * 0.2).r;
        float mask = texture(ramp, uv * vec2(1.0, 0.5) + offset - vec2(0.0, TIME * 0.3)).a;
        COLOR = vec4(tint.rgb, tint.a * mask * smoothstep(0.02, 0.3, noise));
    } else {
        float distortion = texture(noise_map, uv + TIME * (speed > 1.0 ? 0.1 : 0.01)).r;
        vec2 flow = uv * vec2(1.0, 1.13) + vec2(TIME * speed, 0.0) + 0.01 * distortion;
        float opacity = texture(TEXTURE, flow).a * texture(dissolve_map, uv).r;
        COLOR = vec4(texture(ramp, flow).rgb * tint.rgb, opacity * tint.a);
    }
}
