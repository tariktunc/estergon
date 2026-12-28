extends SceneTree
# Aracın çıktısını (toros.txt, toros.bin) Godot dosyalarına çevirir: malzemeler, sehir.scn, carpisma.scn.
# Proje kökünde: godot --headless --path . -s res://Kaynak/toros/yaz.gd -- CIKTI_KLASORU
# Dokular önce --import ile tanıtılmış olmalı.
const OWN := "res://Varliklar/toros/"
const SHARED := "res://Varliklar/bozkir/" # Dokular ve gölgelendiriciler BOZKIR'ınkilerdir; TOROS kendi kopyasını taşımaz
const DETAIL_FAR := 45.0 # İnce ayrıntı bundan uzakta çizilmez

const FAR := {"agac": 32.0} # Bundan uzakta sade düzey çizilir; adı geçmeyenlerde 14 m

func _initialize():
	var dir := OS.get_cmdline_user_args()[0]
	var skins := {}
	var city := Node3D.new()
	city.name = "Sehir"
	var body := StaticBody3D.new()
	body.name = "Carpisma"
	body.collision_mask = 0
	var tiles := {}
	var kinds := {}
	var spots := {}
	var parts := {}
	var data := FileAccess.open(dir + "/toros.bin", FileAccess.READ)
	for line in FileAccess.get_file_as_string(dir + "/toros.txt").split("\n", false):
		var v := line.strip_edges().split(";")
		match v[0]:
			"malzeme":
				skins[v[1]] = _skin(v)
				kinds[v[1]] = v[2]
			"yuzey": _surface("Karo%s_%s" % [v[1], "cam" if kinds[v[3]] == "cam" else v[2]], v, data, skins, tiles)
			"parca": _surface(v[1], v, data, skins, parts)
			"kopya":
				if not spots.has(v[1]): spots[v[1]] = []
				spots[v[1]].append(v)
			"kutu":
				var shape := CollisionShape3D.new()
				var box := BoxShape3D.new()
				box.size = Vector3(float(v[5]), float(v[6]), float(v[7]))
				if v[1] == "Zemin": box.size += Vector3(0.02, 0, 0.02) # Döşemeler birbirine biner: birleşme çizgisinde ışın boşa geçmesin
				shape.shape = box
				shape.transform = Transform3D(Basis(Vector3.UP, deg_to_rad(float(v[8]))) * Basis(Vector3.BACK, deg_to_rad(float(v[9]))), Vector3(float(v[2]), float(v[3]), float(v[4])))
				shape.name = v[1] + str(body.get_child_count())
				body.add_child(shape)
	var surfaces := 0
	for key in tiles:
		var node := MeshInstance3D.new()
		node.name = key
		node.mesh = tiles[key]
		node.layers = 2 # Mermi izi düşer
		node.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
		if key.ends_with("ince") or key.ends_with("cam") or key.begins_with("Karo100"): # Dışarısı oyuna gölge düşürmez
			node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		if key.ends_with("ince"): node.visibility_range_end = DETAIL_FAR
		city.add_child(node)
		surfaces += tiles[key].get_surface_count()
	for key in parts: # Çoğaltılan parçalar: uzak düzeyi olan her yer ayrı düğümdür (uzaklık kendi yerinden ölçülür), öbürleri tek MultiMesh
		var plain: bool = key.ends_with("_uzak")
		var name: String = key.trim_suffix("_uzak")
		var levels: bool = parts.has(name + "_uzak")
		for near in [true, false]: # Harita içi ve çevre ayrı: görünmeyen küme çizilmez
			var list: Array = spots[name].filter(func(s): return (absf(float(s[2])) < 57.0 and absf(float(s[4])) < 28.0) == near)
			if list.is_empty() or (not near and not plain and levels): continue
			if near and levels:
				for s in list:
					var one := _many(parts[key], [s], Vector3(float(s[2]), float(s[3]), float(s[4])))
					one.name = "%s_%d" % [key, city.get_child_count()]
					if plain:
						one.visibility_range_begin = FAR.get(name, 14.0)
						one.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
					else: one.visibility_range_end = FAR.get(name, 14.0)
					if name == "sade_bank" or name == "bilgi_ekrani": one.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
					city.add_child(one)
			else:
				var node := _many(parts[key], list, Vector3.ZERO)
				node.name = "%s_%s" % [key, "ic" if near else "dis"]
				if not near: node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
				city.add_child(node)
	_save(city, "sehir")
	_save(body, "carpisma")
	print("ağ ", tiles.size(), ", yüzey ", surfaces, ", çarpışma ", body.get_child_count())
	city.free()
	body.free()
	quit()

func _many(mesh: Mesh, list: Array, origin: Vector3) -> MultiMeshInstance3D:
	var many := MultiMesh.new()
	many.transform_format = MultiMesh.TRANSFORM_3D
	many.use_custom_data = true
	many.mesh = mesh
	many.instance_count = list.size()
	# Penceresiz çalışmada tek tek verilen yerler dosyaya geçmez; tampon bütün olarak yazılır: 12 dönüşüm, 4 ışık
	var buffer := PackedFloat32Array()
	for s: PackedStringArray in list:
		var b := Basis(Vector3.UP, deg_to_rad(float(s[5]))).scaled(Vector3.ONE * float(s[6]))
		var o := Vector3(float(s[2]), float(s[3]), float(s[4])) - origin
		buffer.append_array([b.x.x, b.y.x, b.z.x, o.x, b.x.y, b.y.y, b.z.y, o.y, b.x.z, b.y.z, b.z.z, o.z, float(s[7]), float(s[8]), float(s[9]), 1.0])
	many.buffer = buffer
	var node := MultiMeshInstance3D.new()
	node.multimesh = many
	node.position = origin
	node.layers = 2 # Mermi izi düşer
	node.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	return node

func _surface(key: String, v: PackedStringArray, data: FileAccess, skins: Dictionary, tiles: Dictionary):
	var n := int(v[4])
	var m := int(v[5])
	data.seek(int(v[6]))
	var a := []
	a.resize(Mesh.ARRAY_MAX)
	a[Mesh.ARRAY_VERTEX] = data.get_buffer(n * 12).to_vector3_array()
	a[Mesh.ARRAY_NORMAL] = data.get_buffer(n * 12).to_vector3_array()
	a[Mesh.ARRAY_TANGENT] = data.get_buffer(n * 16).to_float32_array()
	a[Mesh.ARRAY_TEX_UV] = data.get_buffer(n * 8).to_vector2_array()
	a[Mesh.ARRAY_COLOR] = data.get_buffer(n * 16).to_color_array()
	a[Mesh.ARRAY_CUSTOM0] = data.get_buffer(n * 4)
	a[Mesh.ARRAY_INDEX] = data.get_buffer(m * 4).to_int32_array()
	if not tiles.has(key): tiles[key] = ArrayMesh.new()
	var mesh: ArrayMesh = tiles[key]
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
	mesh.surface_set_material(mesh.get_surface_count() - 1, skins[v[3]])

func _skin(v: PackedStringArray) -> Material:
	var tone := Vector3(float(v[5]), float(v[6]), float(v[7]))
	var m: Material
	if v[2] == "cam":
		m = StandardMaterial3D.new()
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		m.albedo_color = Color(0.10, 0.13, 0.14, 0.26)
		m.roughness = 0.05
		m.cull_mode = BaseMaterial3D.CULL_DISABLED
	elif v[2] == "yazi":
		m = StandardMaterial3D.new()
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
		m.albedo_texture = load(SHARED + "doku/yazi_renk.png" if v[3] == "" else OWN + "doku/%s_renk.png" % v[3])
		m.albedo_color = Color(tone.x, tone.y, tone.z).linear_to_srgb()
		if float(v[11]) > 0.0: # Işıklı pano
			m.emission_enabled = true
			m.emission_texture = m.albedo_texture
			m.emission_operator = BaseMaterial3D.EMISSION_OP_MULTIPLY
			m.emission = Color.WHITE
			m.emission_energy_multiplier = float(v[11])
		m.cull_mode = BaseMaterial3D.CULL_DISABLED
	else:
		m = ShaderMaterial.new()
		m.shader = load(SHARED + ("yuzey/yaprak.gdshader" if v[1] in ["yaprak", "ot"] else "yuzey/bozkir.gdshader"))
		m.set_shader_parameter("dokulu", v[2] == "doku")
		if v[2] == "doku":
			for k in ["renk", "normal", "orm"]: m.set_shader_parameter(k, load(SHARED + "doku/%s_%s.jpg" % [v[3], k]))
			m.set_shader_parameter("leke", load(SHARED + "doku/leke.jpg"))
			m.set_shader_parameter("olcek", float(v[4]))
		m.set_shader_parameter("ton", tone)
		m.set_shader_parameter("puruz", float(v[8]))
		m.set_shader_parameter("parlak", float(v[9]))
		m.set_shader_parameter("metal", float(v[10]))
		m.set_shader_parameter("isik", Vector3(float(v[11]), float(v[12]), float(v[13])))
	var path := OWN + "yuzey/%s.tres" % v[1]
	ResourceSaver.save(m, path)
	return load(path)

func _save(root: Node, name: String):
	for child in root.get_children(): child.owner = root
	var scene := PackedScene.new()
	scene.pack(root)
	ResourceSaver.save(scene, OWN + name + ".scn", ResourceSaver.FLAG_COMPRESS)
