extends RefCounted
# ÖTÜKEN'in sokak eşyası: direk, tel, anten, çanak, depo, klima, sayaç, oluk, palet, varil, moloz, sandık, hurma, tabela, duvar işareti.
# Yer ve yön, aksi yazmıyorsa k._face'in yerel eksenlerindedir: x cephe boyunca sağa, y yukarı, z sokağa. yaw DERECEDİR.
# Parça adları: "acik_" ışık haritasına girmez, "ince_" ayrıca uzakta çizilmez, "tel_" ayrıca gölge düşürmez.

const OUT := "res://Varliklar/otuken/"
const TOPS := [Vector3(-0.562, 7.035, 0.525), Vector3(0, 7.035, 0.525), Vector3(0.562, 7.035, 0.525), Vector3(-0.25, 5.66, 0.525), Vector3(0.25, 5.66, 0.525)] # Direkteki izolatörlerin ucu
const PALMS := [5.2, 6.6, 8.2] # Hurma ağlarının gövde boyu
const NEAR := [0.022, 0.05, 0.1] # Ayrıntının düştüğü uzaklıklar: yaklaşık 18, 40, 80 m (Godot'nun kendi ölçüsü bu parçalarda hiç düşürmüyor)
const GREY := Color(0.17, 0.165, 0.155, 0.56)
const PIPE := Color(0.24, 0.23, 0.21, 0.6)

var k # kur.gd
var _rng := RandomNumberGenerator.new() # Yere bağlı: başka eşya eklenince görünüş değişmez
var _meshes := {}

func _init(owner = null):
	k = owner

# ---------------------------------------------------------------- Ortak

# Yerel kökü at'e taşır. Çağıran bir "ince_"/"acik_" parçasındaysa eşya onun yerine katılır, değilse 4 m'lik kareye göre toplanır:
# yan yana duranlar tek çizim olur. Dönen değer _end'e verilir.
func _begin(kind: String, at: Vector3, yaw := 0.0) -> Array:
	var save := [k._face, k._chunk, k._soft]
	k._face = k._face * Transform3D(Basis(Vector3.UP, deg_to_rad(yaw)), at)
	var o: Vector3 = k._face.origin
	var given: String = k._chunk
	var shared := given.begins_with("ince_") or given.begins_with("acik_")
	k._chunk = kind.get_slice("_", 0) + "_" + (given.trim_prefix("ince_").trim_prefix("acik_") if shared else "%d_%d_%d" % [floori(o.x / 4), floori(o.y / 4), floori(o.z / 4)])
	k._soft = Vector3.ZERO
	_rng.seed = hash([kind, roundi(o.x * 10), roundi(o.y * 10), roundi(o.z * 10)])
	return save

func _end(save: Array):
	k._face = save[0]
	k._chunk = save[1]
	k._soft = save[2]

func _solid(kind: String, center: Vector3, size: Vector3, turn := Basis.IDENTITY):
	var node := CollisionShape3D.new()
	node.shape = BoxShape3D.new()
	node.shape.size = size
	node.transform = k._face * Transform3D(turn, center)
	node.name = kind
	k._body.add_child(node, true)

# İki nokta arasında yuvarlak çubuk.
func rod(a: Vector3, b: Vector3, r: float, skin: String, tint: Color, n := 6, caps := false):
	var way := (b - a).normalized()
	var u := way.cross(Vector3.UP if absf(way.y) < 0.9 else Vector3.RIGHT).normalized()
	var v := way.cross(u)
	var shift := Vector2(_rng.randf(), _rng.randf()) * 3.0
	for i in n:
		var p := TAU * i / n
		var q := TAU * (i + 1) / n
		var s := u * cos(p) + v * sin(p)
		var e := u * cos(q) + v * sin(q)
		k._soft = [s, e, e, s]
		k._poly(skin, [a + s * r, a + e * r, b + e * r, b + s * r], tint, Vector2(p * r + shift.x, q * r + shift.x), "", [shift.y, shift.y + a.distance_to(b)])
	k._soft = Vector3.ZERO
	if not caps: return
	for i in range(0, n - 1, 2):
		var ring := []
		for j in 3: ring.append((u * cos(TAU * (i + j) / n) + v * sin(TAU * (i + j) / n)) * r)
		k._poly(skin, [b, b + ring[0], b + ring[1], b + ring[2]], tint)
		k._poly(skin, [a, a + ring[2], a + ring[1], a + ring[0]], tint)

# Dönel yüzey: çizgi [yükseklik, yarıçap] çiftleri, kendi y ekseninde.
func _lathe(at: Vector3, line: Array, skin: String, tint: Color, n := 16):
	var rise := _rng.randf() * 3.0
	var turn := _rng.randf() * 3.0
	for i in line.size() - 1:
		var a: Array = line[i]
		var b: Array = line[i + 1]
		var tall: float = b[0] - a[0]
		var out: Vector3 = Vector3.UP * (a[1] - b[1])
		var long := Vector2(tall, b[1] - a[1]).length()
		var wide: float = maxf(a[1], b[1])
		for j in n:
			var p := TAU * j / n
			var q := TAU * (j + 1) / n
			var u := Vector3(sin(p), 0, cos(p))
			var v := Vector3(sin(q), 0, cos(q))
			k._soft = [u * tall + out, v * tall + out, v * tall + out, u * tall + out]
			k._poly(skin, [at + u * a[1] + Vector3.UP * a[0], at + v * a[1] + Vector3.UP * a[0], at + v * b[1] + Vector3.UP * b[0], at + u * b[1] + Vector3.UP * b[0]], tint, Vector2(p, q) * wide + Vector2.ONE * turn, "", [rise, rise + long])
		rise += long
	k._soft = Vector3.ZERO

# Tek ağlı eşya: ışık haritasına girmez.
func _node(name: String, mesh: Mesh, at: Transform3D):
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.transform = at
	node.name = name
	node.layers = 2
	node.gi_mode = GeometryInstance3D.GI_MODE_DYNAMIC
	k._city.add_child(node, true)
	k._count += 1

# ham/<ad>.glb → ag/<ad>.res; keep: en ayrıntılı hâlinin en çok üçgen sayısı.
func _model(name: String, skin: String, keep: int) -> Mesh:
	if _meshes.has(name): return _meshes[name]
	var path := OUT + "ag/" + name + ".res"
	if not ResourceLoader.exists(path):
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		doc.append_from_file("res://ham/%s.glb" % name, state)
		var root := doc.generate_scene(state)
		var tool := SurfaceTool.new()
		tool.begin(Mesh.PRIMITIVE_TRIANGLES)
		for node: MeshInstance3D in root.find_children("*", "MeshInstance3D", true, false): tool.append_from(node.mesh, 0, Transform3D.IDENTITY)
		root.free()
		tool.index()
		tool.generate_tangents()
		var full := ImporterMesh.new()
		full.add_surface(Mesh.PRIMITIVE_TRIANGLES, tool.commit_to_arrays())
		full.generate_lods(40.0, 60.0, [])
		var arrays := full.get_surface_arrays(0)
		var lods := {}
		for i in full.get_surface_lod_count(0):
			var index := full.get_surface_lod_indices(0, i)
			if (arrays[Mesh.ARRAY_INDEX] as PackedInt32Array).size() > keep * 3: arrays[Mesh.ARRAY_INDEX] = index
			elif lods.size() < NEAR.size(): lods[NEAR[lods.size()]] = index
		_save_mesh(arrays, lods, skin, path)
	_meshes[name] = load(path)
	return _meshes[name]

func _save_mesh(arrays: Array, lods: Dictionary, skin: String, path: String):
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays, [], lods, Mesh.ARRAY_FLAG_COMPRESS_ATTRIBUTES)
	mesh.surface_set_material(0, k._skin(skin))
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT + "ag"))
	ResourceSaver.save(mesh, path, ResourceSaver.FLAG_COMPRESS)
	print("  %s: %d üçgen, uzaktan %s" % [path.get_file(), arrays[Mesh.ARRAY_INDEX].size() / 3, lods.keys().map(func(e): return "%.3f m: %d" % [e, lods[e].size() / 3])])

# ---------------------------------------------------------------- Direk ve tel (dünya konumunda)

# Ahşap elektrik direği, 7,5 m. kind: 0 sade, 1 trafolu.
func pole(at: Vector3, yaw: float, kind: int):
	var turn := Transform3D(Basis(Vector3.UP, deg_to_rad(yaw)), at)
	_node("Direk", _model("direk_%d" % (kind % 2), "direk", 6500), turn)
	var save: Transform3D = k._face
	k._face = turn
	_solid("Direk", Vector3(0, 3.75, 0), Vector3(0.3, 7.5, 0.3))
	k._face = save

# Direğin izolatörleri: üst sırada üç, altta iki.
func wire_points(at: Vector3, yaw: float) -> Array[Vector3]:
	var out: Array[Vector3] = []
	for p: Vector3 in TOPS: out.append(Transform3D(Basis(Vector3.UP, deg_to_rad(yaw)), at) * p)
	return out

# Sarkan tel. UV.x yarıçapı taşır: gölgelendirici teli uzakta bir noktadan inceltmez.
func wire(a: Vector3, b: Vector3, sag: float, r := 0.012):
	var save := [k._face, k._chunk, k._soft]
	k._face = Transform3D.IDENTITY
	var middle := (a + b) * 0.5
	k._chunk = "tel_%d_%d" % [floori(middle.x / 24.0), floori(middle.z / 24.0)]
	var n := clampi(roundi(a.distance_to(b) / 1.8), 5, 14)
	var spot := func(f: float) -> Vector3: return a.lerp(b, f) - Vector3(0, 4.0 * sag * f * (1.0 - f), 0)
	var side := Vector3.UP.cross(b - a).normalized()
	if side == Vector3.ZERO: side = Vector3.RIGHT
	var rise := (b - a).normalized().cross(side)
	for i in n:
		var p: Vector3 = spot.call(i / float(n))
		var q: Vector3 = spot.call((i + 1) / float(n))
		for j in 3:
			var s := side * cos(TAU * j / 3) + rise * sin(TAU * j / 3)
			var e := side * cos(TAU * (j + 1) / 3) + rise * sin(TAU * (j + 1) / 3)
			k._soft = [s, e, e, s]
			k._poly("tel", [p + s * r, p + e * r, q + e * r, q + s * r], Color(0.028, 0.026, 0.024), Vector2(r, r), "", [0.0, 1.0])
	_end(save)

# İki direğin izolatörlerini eşler; direkler ters bakıyorsa teller çaprazlanmasın diye sırayı çevirir.
func wires(from: Array[Vector3], to: Array[Vector3], sag := -1.0):
	var rows := [[0, 1, 2], [3, 4]] if mini(from.size(), to.size()) == 5 else [range(mini(from.size(), to.size()))]
	for row: Array in rows:
		var other := row.duplicate()
		if from[row[0]].distance_to(to[row[0]]) + from[row[-1]].distance_to(to[row[-1]]) > from[row[0]].distance_to(to[row[-1]]) + from[row[-1]].distance_to(to[row[0]]): other.reverse()
		for i in row.size():
			var a := from[row[i]]
			var b := to[other[i]]
			wire(a, b, (0.028 * a.distance_to(b) if sag < 0.0 else sag) * (1.0 + 0.12 * sin(a.x * 3.7 + i * 2.1)), 0.009)

# ---------------------------------------------------------------- Dam

# Televizyon anteni; at direğinin dibi, dikme 2,3 m.
func antenna(at: Vector3, yaw: float):
	var save := _begin("ince_anten", at, yaw)
	var lean := Basis.from_euler(Vector3(_rng.randf_range(-0.05, 0.05), 0, _rng.randf_range(-0.05, 0.05)))
	var top := lean * Vector3(0, 2.3, 0)
	rod(Vector3.ZERO, top, 0.02, "demir", PIPE, 6, true)
	k._box("demir", Vector3(0, 0.02, 0), Vector3(0.18, 0.04, 0.18), GREY)
	for i in 3: # Gergi telleri
		var a := TAU * i / 3 + 0.4
		rod(Vector3(sin(a) * 0.75, 0.0, cos(a) * 0.75), top * 0.62, 0.005, "demir", Color(0.12, 0.11, 0.1, 0.7), 3)
	for level in 2:
		var high := top + lean * Vector3(0, -0.08 - level * 0.62, 0)
		var length := 1.35 if level == 0 else 0.8
		var spin := lean * Basis(Vector3.UP, 0.0 if level == 0 else 0.7)
		rod(high + spin * Vector3(0, 0, -length * 0.35), high + spin * Vector3(0, 0, length * 0.65), 0.011, "demir", PIPE, 4)
		var n := 8 if level == 0 else 5
		for i in n:
			var f := i / float(n - 1)
			var half := (0.44 - 0.2 * f) * (1.0 if level == 0 else 0.75)
			var bend := _rng.randf_range(-0.05, 0.05)
			var c := high + spin * Vector3(0, 0.012, length * (f - 0.35))
			rod(c + spin * Vector3(-half, bend, 0), c + spin * Vector3(half, -bend, 0), 0.0065, "demir", PIPE, 4)
	rod(top * 0.7, top * 0.05 + Vector3(0.03, 0, 0.03), 0.006, "demir", Color(0.02, 0.02, 0.02, 1.0), 3)
	_end(save)

# Çanak anten: yaw yönüne (0: sokağa) 38° yukarı bakar.
func dish(at: Vector3, yaw: float):
	var save := _begin("acik_canak", at, yaw)
	var tint := Color(0.5, 0.48, 0.44, _rng.randf_range(0.6, 0.85))
	k._box("demir", Vector3(0, 0.02, 0), Vector3(0.24, 0.04, 0.24), GREY)
	rod(Vector3.ZERO, Vector3(0, 0.72, 0), 0.025, "demir", PIPE, 6)
	var home: Transform3D = k._face
	k._face = home * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(52)), Vector3(0, 0.74, 0.09))
	var bowl := []
	for i in 5: bowl.append([0.14 * pow(i / 4.0, 2.0), 0.46 * i / 4.0])
	_lathe(Vector3.ZERO, bowl, "demir", tint * Color(0.8, 0.8, 0.8, 1.0), 18)
	var inner := []
	for i in 5: inner.append([bowl[4 - i][0] + 0.012, bowl[4 - i][1] * 0.985])
	_lathe(Vector3.ZERO, [bowl[4], inner[0]] + inner.slice(1), "demir", tint, 18)
	rod(Vector3(0, -0.12, 0), Vector3(0, 0.0, 0), 0.05, "demir", GREY, 6, true)
	rod(Vector3(0, 0.14, 0.44), Vector3(0, 0.5, 0.05), 0.009, "demir", PIPE, 4)
	rod(Vector3(-0.36, 0.13, -0.24), Vector3(0, 0.5, 0.03), 0.006, "demir", PIPE, 3)
	rod(Vector3(0.36, 0.13, -0.24), Vector3(0, 0.5, 0.03), 0.006, "demir", PIPE, 3)
	rod(Vector3(0, 0.44, 0.03), Vector3(0, 0.56, 0.01), 0.032, "demir", Color(0.4, 0.38, 0.33, 0.95), 8, true)
	k._face = home
	rod(Vector3(0, 0.6, -0.03), Vector3(0.05, 0.01, -0.2), 0.006, "demir", Color(0.02, 0.02, 0.02, 1.0), 3)
	_end(save)

# Damdaki su deposu: demir ayak üstünde boğumlu fıçı. at damın yüzeyinde, ayağın ortası.
func tank(at: Vector3, tint: Color):
	var save := _begin("acik_depo", at)
	tint.a = 0.93
	for x: float in [-1.0, 1.0]:
		for z: float in [-1.0, 1.0]: rod(Vector3(x * 0.46, 0, z * 0.46), Vector3(x * 0.42, 0.62, z * 0.42), 0.025, "demir", GREY, 4)
		rod(Vector3(x * 0.45, 0.2, -0.45), Vector3(x * 0.43, 0.55, 0.43), 0.014, "demir", GREY, 4)
		k._box("demir", Vector3(x * 0.43, 0.64, 0), Vector3(0.05, 0.05, 0.98), GREY)
		k._box("demir", Vector3(0, 0.64, x * 0.43), Vector3(0.98, 0.05, 0.05), GREY)
	k._box("demir", Vector3(0, 0.68, 0), Vector3(1.02, 0.03, 1.02), Color(0.2, 0.17, 0.14, 0.4))
	var line := [[0.0, 0.02], [0.0, 0.52], [0.03, 0.55]]
	for i in 4: line.append_array([[0.2 + i * 0.26, 0.555], [0.23 + i * 0.26, 0.585], [0.27 + i * 0.26, 0.585], [0.3 + i * 0.26, 0.555]])
	line.append_array([[1.16, 0.55], [1.24, 0.5], [1.34, 0.24], [1.34, 0.21], [1.42, 0.21], [1.44, 0.18], [1.45, 0.02]])
	_lathe(Vector3(0, 0.7, 0), line, "demir", tint, 18)
	rod(Vector3(0.5, 0.82, 0.1), Vector3(0.68, 0.82, 0.1), 0.022, "demir", PIPE, 6)
	rod(Vector3(0.68, 0.84, 0.1), Vector3(0.68, 0.03, 0.1), 0.022, "demir", PIPE, 6)
	rod(Vector3(0.68, 0.03, 0.1), Vector3(0.68, 0.03, 0.9), 0.022, "demir", PIPE, 6)
	_solid("Duvar", Vector3(0, 1.05, 0), Vector3(1.1, 2.1, 1.1)) # "Siper" olsaydı botlar altındaki yeri siper sayardı
	_end(save)

# ---------------------------------------------------------------- Cephe

# Duvara asılı klima; at alt orta noktası, duvarın yüzeyinde. En 0,8, boy 0,93, taşma 0,4 m.
func aircon(at: Vector3):
	_node("Klima", _model("klima", "klima", 3200), k._face * Transform3D(Basis.IDENTITY, at + Vector3(0, 0.32, 0.22)))
	var save := _begin("ince_klima", at)
	var side := 1.0 if _rng.randf() < 0.5 else -1.0
	rod(Vector3(side * 0.36, 0.45, 0.1), Vector3(side * 0.5, 0.45, 0.03), 0.018, "demir", Color(0.45, 0.43, 0.38, 0.95), 5)
	rod(Vector3(side * 0.5, 0.45, 0.03), Vector3(side * 0.52, 1.35, 0.03), 0.018, "demir", Color(0.45, 0.43, 0.38, 0.95), 5)
	rod(Vector3(side * 0.52, 1.35, 0.03), Vector3(side * 0.52, 1.38, -0.1), 0.018, "demir", Color(0.45, 0.43, 0.38, 0.95), 5)
	_end(save)

# Elektrik sayacı; at kutunun alt orta noktası, duvarın yüzeyinde. Borusu top yüksekliğine çıkar.
func meter(at: Vector3, top: float):
	var save := _begin("ince_sayac", at)
	var tint: Color = [Color(0.24, 0.25, 0.24, 0.6), Color(0.13, 0.18, 0.165, 0.58), Color(0.3, 0.26, 0.18, 0.55)][_rng.randi() % 3]
	k._box("demir", Vector3(0, 0.24, 0.08), Vector3(0.34, 0.48, 0.16), tint)
	k._box("demir", Vector3(0, 0.24, 0.166), Vector3(0.3, 0.44, 0.012), tint * Color(1.12, 1.12, 1.12, 1.0))
	k._box("demir", Vector3(0, 0.49, 0.1), Vector3(0.38, 0.02, 0.22), tint * Color(0.85, 0.85, 0.85, 1.0))
	k._box("demir", Vector3(0, 0.335, 0.172), Vector3(0.17, 0.115, 0.012), tint * Color(0.6, 0.6, 0.6, 1.0))
	k._quad("demir", Vector3(-0.07, 0.29, 0.1785), Vector3(0.14, 0, 0), Vector3(0, 0.09, 0), Color(0.004, 0.005, 0.006, 1.0))
	k._quad("demir", Vector3(-0.045, 0.335, 0.179), Vector3(0.09, 0, 0), Vector3(0, 0.022, 0), Color(0.5, 0.5, 0.46, 1.0))
	k._box("demir", Vector3(0.12, 0.2, 0.178), Vector3(0.02, 0.05, 0.015), GREY)
	_riser(Vector3(-0.07, 0.49, 0.045), top - at.y, 0.021)
	if _rng.randf() < 0.6: _riser(Vector3(0.06, 0.49, 0.04), (top - at.y) * _rng.randf_range(0.5, 0.85), 0.014)
	rod(Vector3(0.04, 0.0, 0.05), Vector3(0.04, maxf(-at.y, -1.3), 0.05), 0.014, "demir", PIPE, 5)
	_end(save)

# Duvar boyunca yükselen, tepede duvara giren boru.
func _riser(a: Vector3, top: float, r: float):
	if top <= a.y + 0.1: return
	rod(a, Vector3(a.x, top, a.z), r, "demir", PIPE, 6)
	rod(Vector3(a.x, top - r, a.z + r * 0.4), Vector3(a.x, top - r, -0.06), r * 1.15, "demir", PIPE, 6, true)
	for i in maxi(1, int((top - a.y) / 1.1)): k._box("demir", Vector3(a.x, a.y + 0.35 + i * 1.1, a.z * 0.5 + r * 0.6), Vector3(r * 4.2, 0.025, a.z + r), GREY)

# Yağmur borusu: tepede hazne, kelepçeler, dipte sokağa dönen ağız.
func drain(x: float, top: float, z: float):
	var save := _begin("ince_oluk", Vector3(x, 0, z))
	var tint: Color = [Color(0.36, 0.34, 0.3, 0.52), Color(0.3, 0.22, 0.15, 0.4), Color(0.4, 0.4, 0.37, 0.6)][_rng.randi() % 3]
	var r := 0.05
	var out := 0.075
	k._box("demir", Vector3(0, top - 0.11, out + 0.02), Vector3(0.25, 0.22, 0.19), tint)
	k._box("demir", Vector3(0, top - 0.26, out), Vector3(0.15, 0.09, 0.12), tint)
	var y := top - 0.28
	while y > 0.5: # Boy boy boru: her ek yerinde bilezik
		var low := maxf(y - 1.9, 0.3)
		rod(Vector3(0, low, out), Vector3(0, y, out), r, "demir", tint, 8)
		rod(Vector3(0, y - 0.1, out), Vector3(0, y, out), r + 0.008, "demir", tint, 8, true)
		k._box("demir", Vector3(0, y - 0.22, -0.02), Vector3(0.16, 0.03, 0.3), GREY)
		if low <= 0.3: break
		y = low
	rod(Vector3(0, 0.34, out), Vector3(0, 0.12, out + 0.17), r + 0.004, "demir", tint, 8, true)
	_end(save)

# Dükkân tabelası (en:boy 4:1); at alt orta noktası, duvarın yüzeyinde. i: 0-7.
func sign(i: int, at: Vector3, w: float):
	var save := _begin("acik_tabela", at)
	var h := w * 0.25
	var home: Transform3D = k._face
	k._face = home * Transform3D(Basis(Vector3.RIGHT, 0.05), Vector3(0, 0, 0.07))
	var column := (i % 8) % 2 * 0.5
	var row := (i % 8) / 2 * 0.25
	k._poly("tabela", [Vector3(-w * 0.5, 0, 0.012), Vector3(w * 0.5, 0, 0.012), Vector3(w * 0.5, h, 0.012), Vector3(-w * 0.5, h, 0.012)], Color.WHITE, Vector2(column + 0.0015, column + 0.4985), "", [row + 0.2475, row + 0.0025])
	var frame := Color(0.55, 0.5, 0.45)
	for s: float in [0.0, 1.0]:
		_rail(Vector3(0, h * s, 0), Vector3(w + 0.05, 0.028, 0.045), frame)
		_rail(Vector3((s - 0.5) * w, h * 0.5, 0), Vector3(0.028, h, 0.045), frame)
	k._poly("tabela", [Vector3(w * 0.5, 0, 0.002), Vector3(-w * 0.5, 0, 0.002), Vector3(-w * 0.5, h, 0.002), Vector3(w * 0.5, h, 0.002)], frame, RAIL_U, "", RAIL_V)
	k._face = home
	for s: float in [-1.0, 1.0]: # Duvar bağları
		for high: float in [0.03, h - 0.03]: _rail(Vector3(s * w * 0.36, high, 0.02), Vector3(0.035, 0.035, 0.12 + high * 0.05), frame)
	_end(save)

# Tabelanın demir çıtası: rengini tabela resmindeki koyu kuşaktan alır, böylece tabela tek malzemedir.
const RAIL_U := Vector2(0.53, 0.97)
const RAIL_V := [0.7465, 0.7365]
func _rail(center: Vector3, size: Vector3, tint: Color):
	for axis in 3:
		for sign: float in [-1.0, 1.0]:
			var n := Vector3.ZERO
			n[axis] = sign
			var up: Vector3 = Vector3.UP if axis != 1 else Vector3.FORWARD * sign
			var u := up.cross(n) * absf(up.cross(n).dot(size))
			var v := up * absf(up.dot(size))
			var o := center + n * size * 0.5 - u * 0.5 - v * 0.5
			k._poly("tabela", [o, o + u, o + u + v, o + v], tint, RAIL_U, "", RAIL_V)

# Duvara püskürtülmüş bölge harfi. at duvarın yüzeyinde harfin ortası, normal duvardan dışarı.
# arrow: 0 yok, -1 sola, 1 sağa, 2 ileri (yukarı ok). size harfin boyu (m).
func mark(letter: String, at: Vector3, normal: Vector3, size: float, arrow := 0, tint := Color(0.3, 0.035, 0.028)):
	var out: Vector3 = (k._face.basis * normal).normalized()
	var right := Vector3.UP.cross(out).normalized()
	if right == Vector3.ZERO: right = Vector3.RIGHT
	var up := out.cross(right)
	_decal("isaret_" + letter.to_lower(), k._face * at, right, out, up, size * 1.3, tint)
	if arrow == 0: return
	var way := up if arrow == 2 else right * signf(arrow)
	_decal("isaret_ok", k._face * at - up * size * 0.88, way, out, out.cross(way), size * 1.05, tint)

func _decal(picture: String, at: Vector3, right: Vector3, out: Vector3, up: Vector3, size: float, tint: Color):
	var node := Decal.new()
	node.texture_albedo = load(OUT + "doku/" + picture + ".png")
	node.size = Vector3(size, 0.5, size)
	node.transform = Transform3D(Basis(right, out, -up), at)
	node.modulate = tint
	node.albedo_mix = 0.92
	node.normal_fade = 0.6
	node.upper_fade = 0.02
	node.lower_fade = 0.02
	node.cull_mask = 2
	node.name = "Isaret"
	k._city.add_child(node, true)

# ---------------------------------------------------------------- Yerdeki eşya

func _plank(center: Vector3, size: Vector3, tint: Color, turn := Basis.IDENTITY):
	k._box("tahta", center, size, tint * _rng.randf_range(0.72, 1.12), turn * Basis.from_euler(Vector3(0, _rng.randf_range(-0.012, 0.012), _rng.randf_range(-0.008, 0.008))))

# Yük paleti 1,2 × 0,8 m. lean: arkasını (−z) duvara dayamış; at duvarın dibindeki orta noktadır. Yerde yatanın çarpışması yoktur.
func pallet(at: Vector3, yaw: float, lean: bool):
	var save := _begin("acik_palet", at, yaw)
	var wood := Color(1.0, 0.95, 0.88)
	if lean:
		_solid("Siper", Vector3(0, 0.39, 0.18), Vector3(1.2, 0.78, 0.36))
		k._face = k._face * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(74)), Vector3(0, 0.385, 0.18)) * Transform3D(Basis.IDENTITY, Vector3(0, -0.072, 0))
	for i in 5:
		if i in [1, 3] and _rng.randf() < 0.18: continue # Eksik tahta
		_plank(Vector3(0, 0.133, -0.35 + i * 0.175), Vector3(1.2, 0.022, 0.135 if i % 2 == 0 else 0.1), wood)
	for i in 3:
		_plank(Vector3(-0.55 + i * 0.55, 0.111, 0), Vector3(0.1, 0.022, 0.8), wood * 0.9)
		_plank(Vector3(0, 0.011, -0.35 + i * 0.35), Vector3(1.2, 0.022, 0.1), wood * 0.9)
		for j in 3: k._box("tahta", Vector3(-0.55 + i * 0.55, 0.061, -0.35 + j * 0.35), Vector3(0.1, 0.078, 0.1), wood * 0.75)
	_end(save)

# Paslı varil, 0,9 m.
func drum(at: Vector3, tint: Color):
	var save := _begin("acik_varil", at, _rng.randf() * 360.0)
	if tint.a > 0.99: tint.a = _rng.randf_range(0.42, 0.62)
	var line := [[0.0, 0.27], [0.0, 0.295], [0.025, 0.295], [0.03, 0.286], [0.285, 0.286], [0.3, 0.3], [0.32, 0.3], [0.335, 0.286], [0.565, 0.286], [0.58, 0.3], [0.6, 0.3], [0.615, 0.286], [0.86, 0.286], [0.865, 0.297], [0.89, 0.297], [0.89, 0.278], [0.868, 0.274], [0.868, 0.0]]
	_lathe(Vector3.ZERO, line, "demir", tint, 18)
	_lathe(Vector3(0.17, 0.868, 0.05), [[0.0, 0.036], [0.018, 0.034], [0.018, 0.0]], "demir", GREY, 8)
	_lathe(Vector3(-0.19, 0.868, -0.03), [[0.0, 0.022], [0.014, 0.02], [0.014, 0.0]], "demir", GREY, 6)
	_solid("Siper", Vector3(0, 0.445, 0), Vector3(0.54, 0.89, 0.54))
	_end(save)

# Köşeleri kırık taş ya da tuğla parçası.
func _stone(skin: String, center: Vector3, size: Vector3, tint: Color, turn: Basis, rough: float):
	var c := []
	for i in 8: c.append(center + turn * (Vector3(-0.5 if i & 1 == 0 else 0.5, -0.5 if i & 2 == 0 else 0.5, -0.5 if i & 4 == 0 else 0.5) * size * Vector3(1.0 - _rng.randf() * rough, 1.0 - _rng.randf() * rough, 1.0 - _rng.randf() * rough)))
	for f in [[4, 5, 7, 6], [1, 0, 2, 3], [5, 1, 3, 7], [0, 4, 6, 2], [6, 7, 3, 2], [0, 1, 5, 4]]: k._poly(skin, [c[f[0]], c[f[1]], c[f[2]], c[f[3]]], tint)

# Duvar dibine dökülmüş moloz: alçak toz yığını, üstünde tuğla ve sıva parçaları. at yığının ortası (duvarın dibi), spread sağa ve sola yayılma (m).
func rubble(at: Vector3, spread: float, n: int):
	var save := _begin("ince_moloz", at)
	var deep := minf(spread * 0.62, 0.95)
	var high := minf(0.14 + spread * 0.17, 0.42)
	var bump := []
	for i in 14: bump.append(_rng.randf_range(0.72, 1.15))
	var heap := func(i: int, r: float) -> Vector3:
		var a := TAU * i / 14.0
		return Vector3(-cos(a) * spread * r * bump[i % 14], high * pow(1.0 - r, 1.25) - 0.015, sin(a) * deep * r * bump[i % 14])
	for i in 14:
		var a := TAU * (i + 0.5) / 14.0
		for j in 3:
			var r0: float = [0.0, 0.35, 0.7, 1.0][j]
			var r1: float = [0.0, 0.35, 0.7, 1.0][j + 1]
			k._soft = Vector3(-cos(a) * 0.3, 0.94, sin(a) * 0.3)
			k._poly("siva_duz", [heap.call(i, r1), heap.call(i + 1, r1), heap.call(i + 1, r0), heap.call(i, r0)], Color(0.86, 0.76, 0.6))
	k._soft = Vector3.ZERO
	for i in n:
		var a := _rng.randf_range(-0.08, 1.08) * PI
		var r := pow(_rng.randf(), 0.6) * 1.08
		var big := lerpf(1.25, 0.55, r) * _rng.randf_range(0.75, 1.2)
		var spot := Vector3(-cos(a) * spread * r, 0, sin(a) * deep * r)
		spot.y = high * pow(maxf(1.0 - r, 0.0), 1.25) + 0.02 * big
		var turn := Basis.from_euler(Vector3(_rng.randf_range(-0.45, 0.45), _rng.randf() * TAU, _rng.randf_range(-0.45, 0.45)))
		if _rng.randf() < 0.62: _stone("tugla", spot, Vector3(0.23 if _rng.randf() < 0.5 else 0.13, 0.07, 0.11) * clampf(big, 0.7, 1.05), Color(1.0, 0.87, 0.74) * _rng.randf_range(0.7, 1.1), turn, 0.35)
		else: _stone("siva_duz", spot, Vector3(0.3, _rng.randf_range(0.07, 0.16), 0.22) * big, Color(1.1, 0.98, 0.8) * _rng.randf_range(0.75, 1.0), turn, 0.6)
	_end(save)

# Çıtalı tahta sandık; alt orta noktası kendi kökünde.
func _crate(at: Vector3, yaw: float, size: Vector3, tint: Color):
	var home: Transform3D = k._face
	k._face = home * Transform3D(Basis(Vector3.UP, deg_to_rad(yaw)), at)
	var h := size * 0.5
	for side in 4:
		var save: Transform3D = k._face
		k._face = save * Transform3D(Basis(Vector3.UP, PI * 0.5 * side), Vector3.ZERO)
		var w := size.x if side % 2 == 0 else size.z
		var z := (size.z if side % 2 == 0 else size.x) * 0.5
		var n := maxi(3, roundi(size.y / 0.17))
		for i in n: # Yatay tahtalar: aralarında ince karanlık boşluk
			var low := size.y * i / n
			k._quad("tahta", Vector3(-w * 0.5 + 0.012, low + 0.006, z - 0.024), Vector3(w - 0.024, 0, 0), Vector3(0, size.y / n - 0.012, 0), tint * _rng.randf_range(0.62, 1.05))
		k._quad("tahta", Vector3(-w * 0.5 + 0.02, 0.01, z - 0.032), Vector3(w - 0.04, 0, 0), Vector3(0, size.y - 0.02, 0), tint * 0.12)
		for s: float in [-1.0, 1.0]:
			k._box("tahta", Vector3(s * (w * 0.5 - 0.045), h.y, z - 0.0115), Vector3(0.09, size.y, 0.023), tint * _rng.randf_range(0.85, 1.1))
			k._box("tahta", Vector3(0, h.y + s * (h.y - 0.045), z - 0.0125), Vector3(w - 0.18, 0.09, 0.021), tint * _rng.randf_range(0.85, 1.1))
		var long := Vector2(w - 0.18, size.y - 0.18)
		if side % 2 == 0: k._box("tahta", Vector3(0, h.y, z - 0.0145), Vector3(long.length() - 0.05, 0.08, 0.017), tint * 0.95, Basis(Vector3.BACK, atan2(long.y, long.x)))
		k._face = save
	var boards := maxi(4, roundi(size.z / 0.16))
	for i in boards: k._box("tahta", Vector3(_rng.randf_range(-0.006, 0.006), size.y - 0.012, -h.z + size.z * (i + 0.5) / boards), Vector3(size.x + 0.01, 0.024, size.z / boards - 0.008), tint * _rng.randf_range(0.75, 1.1))
	k._quad("tahta", Vector3(-h.x + 0.01, size.y - 0.022, h.z - 0.01), Vector3(size.x - 0.02, 0, 0), Vector3(0, 0, -size.z + 0.02), tint * 0.12)
	k._quad("tahta", Vector3(-h.x, 0.004, -h.z), Vector3(size.x, 0, 0), Vector3(0, 0, size.z), tint * 0.5)
	_solid("Siper", Vector3(0, h.y, 0), size)
	k._face = home

# Tahta kasa yığını: 1-3 kasa, en yükseği 0,8-1,5 m. Her kasanın çarpışma kutusu kendi boyundadır.
func crates(at: Vector3, yaw: float):
	var save := _begin("acik_kasa", at, yaw)
	var tints := [Color(1.0, 0.94, 0.84), Color(0.8, 0.79, 0.77), Color(1.0, 0.86, 0.68)]
	var n := _rng.randi_range(1, 3)
	var base := Vector3(_rng.randf_range(0.9, 1.05), _rng.randf_range(0.8, 0.92), _rng.randf_range(0.8, 0.9))
	_crate(Vector3.ZERO, 0.0, base, tints[_rng.randi() % 3])
	if n > 1:
		var size := Vector3(0.72, 0.6, 0.62)
		_crate(Vector3(base.x * 0.5 + size.x * 0.5 + 0.1, 0, _rng.randf_range(-0.08, 0.14)), _rng.randf_range(-9, 9), size, tints[_rng.randi() % 3])
	if n > 2: _crate(Vector3(_rng.randf_range(-0.08, 0.06), base.y, _rng.randf_range(-0.06, 0.04)), _rng.randf_range(-14, 14), Vector3(0.68, 0.52, 0.56), tints[_rng.randi() % 3])
	_end(save)

# ---------------------------------------------------------------- Hurma ağacı (dünya konumunda)

# height: yerden yaprakların çıktığı yere (m); üç ağdan boyu en yakın olan ölçeklenir.
func palm(at: Vector3, height: float, seed: int):
	var pick := 0
	for i in 3:
		if absf(PALMS[i] - height) < absf(PALMS[pick] - height): pick = i
	var size: float = height / PALMS[pick]
	_node("Palmiye", _palm_mesh(pick), Transform3D(Basis(Vector3.UP, fmod(seed * 2.399, TAU)).scaled(Vector3.ONE * size), at))
	var save: Transform3D = k._face
	k._face = Transform3D(Basis.IDENTITY, at)
	_solid("Direk", Vector3(0, height * 0.5, 0), Vector3(0.36, height, 0.36))
	k._face = save

func _palm_mesh(which: int) -> Mesh:
	var name := "palmiye_%d" % which
	if _meshes.has(name): return _meshes[name]
	var path := OUT + "ag/" + name + ".res"
	if not ResourceLoader.exists(path):
		_rng.seed = 40 + which
		var p := Palm.new(_rng, PALMS[which])
		_save_mesh(p.arrays(), { 0.035: p.index[1], 0.11: p.index[2] }, "palmiye", path)
	_meshes[name] = load(path)
	return _meshes[name]

# Üç ayrıntı düzeyi aynı köşe listesini paylaşır.
class Palm:
	var points := PackedVector3Array()
	var normals := PackedVector3Array()
	var tangents := PackedFloat32Array()
	var uvs := PackedVector2Array()
	var colors := PackedColorArray()
	var index := [PackedInt32Array(), PackedInt32Array(), PackedInt32Array()]
	var rng: RandomNumberGenerator
	var tall: float
	var bend: Vector3
	var heart: Vector3

	func _init(random: RandomNumberGenerator, height: float):
		rng = random
		tall = height
		bend = Vector3(rng.randf_range(-1, 1), 0, rng.randf_range(-1, 1)).normalized() * rng.randf_range(0.12, 0.4)
		heart = _spine(1.0)
		_trunk(0, 13, 10)
		_trunk(1, 6, 7)
		_trunk(2, 3, 4)
		var n := 16
		for i in n: # Altın açıyla dizilir: içtekiler dik ve yeşil, dıştakiler sarkık ve tozlu
			var f := i / float(n - 1)
			var way := i * 2.39996 + rng.randf_range(-0.2, 0.2)
			var lift := lerpf(1.32, 0.12, pow(f, 0.8)) + rng.randf_range(-0.08, 0.08)
			var green := Color(0.17, 0.215, 0.085).lerp(Color(0.25, 0.235, 0.105), f) * rng.randf_range(0.85, 1.12)
			_frond(way, lift, lerpf(2.2, 2.95, sin(f * PI)) * rng.randf_range(0.92, 1.08), lerpf(1.15, 1.45, f), green, 33)
		for i in 5: # Gövdeye yatmış kuru dallar
			_frond(i * 1.31 + 0.5, -0.55 + rng.randf_range(-0.15, 0.1), rng.randf_range(1.3, 1.8), 0.95, Color(0.29, 0.19, 0.095) * rng.randf_range(0.8, 1.15), 11)

	func arrays() -> Array:
		var a := []
		a.resize(Mesh.ARRAY_MAX)
		a[Mesh.ARRAY_VERTEX] = points
		a[Mesh.ARRAY_NORMAL] = normals
		a[Mesh.ARRAY_TANGENT] = tangents
		a[Mesh.ARRAY_TEX_UV] = uvs
		a[Mesh.ARRAY_COLOR] = colors
		a[Mesh.ARRAY_INDEX] = index[0]
		return a

	func _spine(f: float) -> Vector3:
		return Vector3(0, tall * f, 0) + bend * f * f

	func _add(p: Vector3, n: Vector3, uv: Vector2, c: Color, side: Vector3) -> int:
		points.append(p)
		normals.append(n.normalized())
		var t := (side - n * side.dot(n) / maxf(n.length_squared(), 0.0001)).normalized()
		tangents.append_array([t.x, t.y, t.z, 1.0])
		uvs.append(uv)
		colors.append(c)
		return points.size() - 1

	# Dönel gövde: dipte kabarık, tepede kesik yaprak dipleriyle yeniden kalınlaşır.
	func _trunk(level: int, n: int, sides: int):
		var first := points.size()
		for i in n + 1:
			var f := i / float(n)
			var r := 0.165 + 0.13 * exp(-f * tall * 2.2) + 0.075 * smoothstep(0.86, 0.985, f) - 0.1 * smoothstep(0.985, 1.0, f)
			r *= 1.0 + (0.045 if i % 2 else -0.03)
			for j in sides + 1:
				var a := TAU * j / sides
				var s := Vector3(sin(a), 0, cos(a))
				var shade := lerpf(0.78, 1.0, smoothstep(0.0, 0.12, f)) * lerpf(1.0, 0.72, smoothstep(0.93, 1.0, f))
				_add(_spine(f) - Vector3(0, 0.1 * (1.0 - f), 0) + s * r, s + Vector3(0, 0.1, 0), Vector2(0.004 + 0.492 * j / sides, -f * tall / 1.9), Color(1.0, 0.95, 0.88) * shade, Vector3(cos(a), 0, -sin(a)))
		for i in n:
			for j in sides:
				var v := first + i * (sides + 1) + j
				index[level].append_array([v, v + sides + 1, v + 1, v + 1, v + sides + 1, v + sides + 2])

	# Bir dal: way yönü, lift başlangıç eğimi, long boyu, fall ucuna dek sarkması (radyan), pairs karşılıklı yaprakçık sayısı.
	func _frond(way: float, lift: float, long: float, fall: float, tint: Color, pairs: int):
		var out := Vector3(sin(way), 0, cos(way))
		var side := Vector3.UP.cross(out)
		var sway := rng.randf_range(-0.22, 0.22)
		var base := heart + out * 0.1 + Vector3(0, 0.02 + 0.1 * maxf(lift, 0.0), 0)
		var steps := 24
		var line := PackedVector3Array([base])
		var ways := PackedVector3Array()
		for i in steps:
			var f := (i + 0.5) / steps
			var e := lift - fall * pow(f, 1.35)
			var d := (out * cos(e) + Vector3.UP * sin(e) + side * sway * f).normalized()
			ways.append(d)
			line.append(line[i] + d * long / steps)
		ways.append(ways[steps - 1])
		var at := func(f: float) -> Vector3: return line[mini(int(f * steps), steps - 1)].lerp(line[mini(int(f * steps), steps - 1) + 1], f * steps - mini(int(f * steps), steps - 1))
		var stem := Color(0.33, 0.29, 0.14).lerp(tint, 0.3)
		for level in 2: # Orta damar: üçgen kesit, uzakta ikişer yüz
			var n := 6 if level == 0 else 3
			var sides := 3 if level == 0 else 2
			var first := points.size()
			for i in n + 1:
				var f := i / float(n)
				var d := ways[mini(int(f * steps), steps)]
				var up := side.cross(d).normalized() * -1.0
				var r := lerpf(0.034, 0.006, pow(f, 0.7))
				for j in sides:
					var a := TAU * j / sides + (0.5 if sides == 3 else 0.0)
					var s := side * cos(a) + up * sin(a)
					_add(at.call(f) + s * r, s + Vector3(0, 0.3, 0), Vector2(0.7 + 0.02 * j, f), stem, d)
			for i in n:
				for j in (sides if sides == 3 else 1):
					var v := first + i * sides + j
					var w := first + i * sides + (j + 1) % sides
					index[level].append_array([v, w, v + sides, w, w + sides, v + sides])
		var start := 0.13
		for level in 2:
			var n := pairs if level == 0 else pairs / 2
			var wide := 0.05 if level == 0 else 0.092
			for i in n:
				var f := lerpf(start, 0.985, (i + 0.5) / n)
				var d := ways[int(f * steps)]
				var up := side.cross(d).normalized() * -1.0
				var length := (0.2 + 0.34 * pow(sin(clampf((f - 0.02) * 1.02, 0.0, 1.0) * PI), 0.65)) * (0.8 + 0.2 * long / 3.0)
				for s: float in [-1.0, 1.0]:
					var spread := lerpf(1.12, 0.42, pow(f, 1.6)) + rng.randf_range(-0.12, 0.12) # Damarla açısı: uca doğru kapanır
					var rise := 0.38 + 0.2 * (1.0 if (i + int(s)) % 2 else -1.0) + rng.randf_range(-0.12, 0.12)
					var dir := (d * cos(spread) + (side * s * cos(rise) + up * sin(rise)) * sin(spread)).normalized()
					var root: Vector3 = at.call(clampf(f + rng.randf_range(-0.012, 0.012), 0.0, 1.0))
					var cross := dir.cross(up).normalized()
					var middle := root + dir * length * 0.46
					var tip := root + dir * length + Vector3(0, -0.16 * length - 0.03, 0)
					var face := cross.cross(dir)
					if face.y < 0: face = -face
					var soft := face * 0.75 + ((middle - heart).normalized() + Vector3.UP * 0.5) * 0.55
					var c := tint * rng.randf_range(0.8, 1.18)
					var u := rng.randf_range(0.53, 0.93)
					var first := points.size()
					_add(root, soft, Vector2(u + 0.015, 0.0), c * 0.75, cross)
					_add(middle - cross * wide * 0.5, soft - cross * 0.25, Vector2(u, 0.2), c, cross)
					_add(middle + cross * wide * 0.5, soft + cross * 0.25, Vector2(u + 0.03, 0.2), c, cross)
					_add(tip, soft, Vector2(u + 0.015, 0.45), c.lerp(Color(0.42, 0.36, 0.19), 0.4), cross)
					index[level].append_array([first, first + 1, first + 2, first + 1, first + 3, first + 2])
		# En uzakta dalın iki yanı birer şerit
		for s: float in [-1.0, 1.0]:
			var first := points.size()
			for i in 5:
				var f := lerpf(0.1, 1.0, i / 4.0)
				var d := ways[mini(int(f * steps), steps)]
				var up := side.cross(d).normalized() * -1.0
				var width := 0.3 * pow(sin(clampf(f * 0.97, 0.0, 1.0) * PI), 0.7) + 0.02
				var edge := (side * s * 0.92 + up * 0.38 + d * 0.5).normalized()
				var soft := up * 0.8 + side * s * 0.3 + Vector3.UP * 0.4
				_add(at.call(f), soft, Vector2(0.7, f * 0.5), tint * 0.85, d)
				_add(at.call(f) + edge * width, soft, Vector2(0.75, f * 0.5), tint, d)
			for i in 4:
				var v := first + i * 2
				index[2].append_array([v, v + 1, v + 2, v + 1, v + 3, v + 2])
