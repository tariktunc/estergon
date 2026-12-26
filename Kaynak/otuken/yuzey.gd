extends SceneTree
# Düz yüzeylerin malzemeleri: Varliklar/otuken/yuzey/*.tres
const D := "res://Varliklar/doku/"
const O := "res://Varliklar/otuken/yuzey/"
func _initialize():
	var noise := FastNoiseLite.new()
	noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	noise.fractal_octaves = 5
	noise.frequency = 0.012
	noise.get_seamless_image(512, 512).save_png("res://Varliklar/otuken/yuzey/leke.png")
	if not ResourceLoader.exists(O + "leke.png"):
		print("leke.png yazıldı; önce --import")
	var shader: Shader = load(O + "yuzey.gdshader")
	var list := { # Doku, metreye oran, ton, dökülme oranı, dip tozu, alt doku, alt ton, alt oran
		"siva_duz": ["siva_duz", 0.3, Vector3(1.25, 1.18, 1.05), 0.34, 0.6, "tugla"],
		"siva_boya": ["siva_boya", 0.3, Vector3(1.2, 1.12, 1.0), 0.3, 0.6, "tugla"],
		"siva_kum": ["siva_kum", 0.3, Vector3(0.95, 1.02, 1.22), 0.3, 0.6, "tugla"],
		"tas": ["tas_yuzey", 0.5, Vector3(1.4, 1.2, 0.95), 0.0, 0.2, "tugla"],
		"ahsap": ["ahsap", 0.7, Vector3(0.95, 0.9, 0.85), 0.0, 0.0, "tugla"],
		"tugla": ["tugla", 0.73, Vector3(1, 1, 1), 0.0, 0.55, "tugla"],
		"dam": ["kum", 0.4, Vector3(1.1, 0.92, 0.68), 0.0, 0.0, "tugla"],
		"zemin": ["kum", 0.33, Vector3(1.02, 0.83, 0.58), 0.45, 0.0, "cakil"],
		"meydan": ["parke", 0.5, Vector3(1.05, 0.9, 0.68), 0.42, 0.0, "kum"],
		"asfalt": ["asfalt", 0.3, Vector3(1.75, 1.6, 1.4), 0.24, 0.0, "cakil"],
		"kaldirim": ["kaldirim", 0.45, Vector3(1.35, 1.2, 0.98), 0.3, 0.0, "cakil"],
		"bordur": ["tas_yuzey", 0.8, Vector3(1.75, 1.12, 0.2), 0.3, 0.0, "tas_yuzey", Vector3(1.3, 1.14, 0.92), 0.6],
		"mavi_tahta": ["mavi_tahta", 0.62, Vector3(0.28, 0.6, 1.05), 0.0, 0.35, "tugla"],
		"kepenk_pasli": ["pasli_kepenk", 0.5, Vector3(1.9, 1.9, 2.0), 0.0, 0.4, "tugla"],
		"kepenk": ["kepenk", 0.5, Vector3(0.95, 1.0, 1.05), 0.26, 0.4, "pasli_kepenk", Vector3(2.6, 1.9, 1.5), 0.5],
	}
	for name in list:
		var v: Array = list[name]
		var m := ShaderMaterial.new()
		m.shader = shader
		for k in ["renk", "normal", "orm"]: m.set_shader_parameter(k, _picture(v[0], k))
		m.set_shader_parameter("leke", load(O + "leke.png"))
		m.set_shader_parameter("olcek", v[1])
		m.set_shader_parameter("ton", v[2])
		m.set_shader_parameter("dokuk", v[3])
		m.set_shader_parameter("toz", v[4])
		var ground: bool = name in ["zemin", "meydan", "asfalt", "kaldirim"]
		m.set_shader_parameter("yigin", 0.9 if ground else 0.0)
		m.set_shader_parameter("toz_renk", Color(0.6, 0.49, 0.34) if ground else Color(0.62, 0.5, 0.36))
		for k in ["renk", "normal"]: m.set_shader_parameter("alt_" + k, _picture(v[5], k))
		m.set_shader_parameter("alt_ton", v[6] if v.size() > 6 else Vector3(1.0, 0.78, 0.5) if ground else Vector3(1, 1, 1))
		m.set_shader_parameter("alt_olcek", v[7] if v.size() > 7 else 0.5 if ground else 0.73)
		ResourceSaver.save(m, O + name + ".tres")
	var dark := StandardMaterial3D.new()
	dark.albedo_color = Color(0.02, 0.018, 0.016)
	dark.roughness = 1.0
	dark.metallic_specular = 0.0
	ResourceSaver.save(dark, O + "karanlik.tres")
	for v in [["kilim", 1.0, 0.0], ["yazit", 0.95, 1.0]]:
		var picture := StandardMaterial3D.new()
		picture.albedo_texture = load("res://Varliklar/otuken/doku/%s_renk.jpg" % v[0])
		picture.roughness = v[1]
		picture.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
		if v[2] > 0.0:
			picture.normal_enabled = true
			picture.normal_scale = 1.4
			picture.normal_texture = load("res://Varliklar/otuken/doku/%s_normal.jpg" % v[0])
		ResourceSaver.save(picture, O + v[0] + ".tres")
	var lamp := StandardMaterial3D.new()
	lamp.albedo_color = Color(1, 0.9, 0.7)
	lamp.emission_enabled = true
	lamp.emission = Color(1.0, 0.72, 0.4)
	lamp.emission_energy_multiplier = 5.0
	ResourceSaver.save(lamp, O + "lamba.tres")
	var clay := StandardMaterial3D.new()
	clay.vertex_color_use_as_albedo = true
	clay.albedo_color = Color(0.72, 0.6, 0.5)
	clay.albedo_texture = load(D + "siva_boya_renk.jpg")
	clay.roughness = 0.8
	ResourceSaver.save(clay, O + "comlek.tres")
	var sack := StandardMaterial3D.new() # Çuval bezi: içi dolu, ışık geçirmez
	sack.vertex_color_use_as_albedo = true
	sack.roughness = 1.0
	sack.metallic_specular = 0.1
	sack.normal_enabled = true
	sack.normal_scale = 1.5
	sack.normal_texture = load(D + "siva_duz_normal.jpg")
	ResourceSaver.save(sack, O + "cuval.tres")
	var cloth := StandardMaterial3D.new()
	cloth.vertex_color_use_as_albedo = true
	cloth.cull_mode = BaseMaterial3D.CULL_DISABLED
	cloth.roughness = 1.0
	cloth.metallic_specular = 0.1
	cloth.normal_enabled = true
	cloth.normal_texture = load(D + "siva_boya_normal.jpg")
	cloth.backlight_enabled = true
	cloth.backlight = Color(0.35, 0.3, 0.22)
	ResourceSaver.save(cloth, O + "bez.tres")
	var tile := StandardMaterial3D.new() # Firuze çini
	tile.vertex_color_use_as_albedo = true
	tile.albedo_color = Color(0.09, 0.36, 0.4)
	tile.albedo_texture = load(D + "parke_renk.jpg")
	tile.normal_enabled = true
	tile.normal_texture = load(D + "parke_normal.jpg")
	tile.normal_scale = 0.5
	tile.uv1_scale = Vector3(0.6, 0.6, 1)
	tile.roughness = 0.38
	ResourceSaver.save(tile, O + "cini.tres")
	quit()

# Dokunun yeri: haritanın kendi klasöründe yoksa ortak dokulardan.
func _picture(name: String, kind: String) -> Texture2D:
	if name == "tugla" and kind != "orm": name = "tugla_tarama"
	var own := "res://Varliklar/otuken/doku/%s_%s.jpg" % [name, kind]
	return load(own if ResourceLoader.exists(own) else D + "%s_%s.jpg" % [name, "arm" if kind == "orm" else kind])
