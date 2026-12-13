shader_type canvas_item;
render_mode unshaded;

uniform sampler2D detail : source_color;
uniform bool dissolving;
void fragment() {
    vec4 mask = texture(detail, UV);
    if (dissolving) {
        COLOR.a *= smoothstep(0.1, 0.6, mask.r);
    } else {
        COLOR *= mask;
    }
}
