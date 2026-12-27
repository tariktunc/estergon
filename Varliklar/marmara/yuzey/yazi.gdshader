shader_type spatial;
render_mode specular_disabled, diffuse_lambert;
// Duvardaki harf ve ok: resmin saydamlığı kalıptır, rengi ton verir. Işık marmara.gdshader ile aynıdır.
uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ton = vec3(1.0);
uniform vec3 parilti = vec3(0.0);
varying vec3 isik;

void vertex() {
	isik = CUSTOM0.rgb;
}

void fragment() {
	ALPHA = texture(renk, UV).a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	ALBEDO = ton;
	ROUGHNESS = 0.6;
	EMISSION = ton * isik * isik * 5.0 + parilti;
	AO = 0.0;
}
