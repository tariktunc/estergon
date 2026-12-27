shader_type spatial;
// BOZKIR yaprağı ve otu (iki yüzlü): üç doku, büyük leke ve köşeye pişmiş yumuşak ışık (CUSTOM0: karekök(ışık / 4)).
// Güneş oyundan gelir; gök ve seken ışık pişmiştir, bu yüzden ortam ışığı kapalıdır.
render_mode ambient_light_disabled, cull_disabled;
uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D leke : filter_linear_mipmap, repeat_enable;
uniform vec3 ton = vec3(1.0);
uniform vec3 isik = vec3(0.0);
uniform float olcek = 1.0;
uniform float puruz = 1.0;
uniform float parlak = 0.5;
uniform float metal = 0.0;
uniform bool dokulu = true;
varying vec3 pismis;
void vertex() { vec3 l = CUSTOM0.rgb; pismis = l * l * 4.0 * (INSTANCE_CUSTOM.a > 0.5 ? INSTANCE_CUSTOM.rgb : vec3(1.0)); }
void fragment() {
	vec3 a = ton * COLOR.rgb; float r = puruz; float ao = 1.0;
	if (dokulu) {
		vec2 u = UV * olcek; vec3 o = texture(orm, u).rgb;
		a *= texture(renk, u).rgb * (0.94 + 0.12 * texture(leke, UV * 0.037).r); r *= o.g; ao = o.r;
		NORMAL_MAP = texture(normal, u).rgb;
	}
	ALBEDO = a; ROUGHNESS = clamp(r, 0.05, 1.0); SPECULAR = parlak; METALLIC = metal;
	EMISSION = a * pismis * ao + isik;
}
