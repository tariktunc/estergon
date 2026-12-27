shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
// Açık yaz göğü: gerçek göğün hemen önünde duran kubbe. Kamerayla birlikte gider, hep en geridedir.
uniform sampler2D renk : source_color, filter_linear, repeat_enable;
varying vec3 yon;

void vertex() {
	yon = VERTEX;
	POSITION = PROJECTION_MATRIX * vec4(mat3(VIEW_MATRIX) * VERTEX * 100.0, 1.0);
	POSITION.z = POSITION.w * 0.000001; // Uzak düzlem 0'dır; gerçek gök bunun üstüne çizilmez
}

void fragment() {
	vec3 d = normalize(yon);
	ALBEDO = textureLod(renk, vec2(atan(d.z, d.x) / TAU, acos(clamp(d.y, -1.0, 1.0)) / PI), 0.0).rgb * 2.5;
}
