extends SceneTree
# ÖTÜKEN haritasını plan.txt'ten kurar: her sokak cephesi yapılara bölünür, yapılar taranmış parçalardan
# (ham/*.glb) ve sıva yüzeylerden dizilir. Çıktı: Varliklar/otuken/{sehir.scn, carpisma.scn, ag/*.res} ve ışığın
# pişeceği isik.tscn. Yerel eksenler: x cephe boyunca sağa, y yukarı, z sokağa doğru.

const OUT := "res://Varliklar/otuken/"
const CELL := 3.0
const FLOOR := 3.9 # Tuğla yapılarda kat yüksekliği
const TEXEL := 0.14
const FINE := 4 # Yol ve kaldırım için karenin bölümü (0,75 m)
const RAISED := 1.3 # Yüksek yolun yerden yüksekliği
# Kaldırımlı sokaklar ve içlerindeki asfalt: x0, z0, x1, z1 (kuzey yarısı; güneyi aynadaki görüntüsü)
const STREETS := [[-42, -57, 42, -51], [-15, -60, 15, -48], [-42, -51, -33, -39], [33, -51, 42, -45], [33, -39, 42, -12], [27, -12, 45, 0], [15, -39, 21, -12], [9, -39, 15, -33], [21, -18, 33, -12], [12, -3, 27, 0]]
const ROADS := [[-40.5, -56.25, 40.5, -51.75], [-13.5, -58.5, 13.5, -49.5], [-40.5, -56.25, -34.5, -39], [34.5, -56.25, 40.5, -45], [34.5, -39, 40.5, 0]]
# Yol gösteren harfler: harf, x, z (kuzey yarısı), ok (1 sağ, -1 sol, 0 yok), boy
const MARKS := [["a", 40.6, -45, 1, 0.95], ["b", -1.6, -27, -1, 0.95], ["b", -1.3, -48, 1, 0.95], ["c", -40.6, -39, -1, 0.95], ["a", 45, -4, 0, 1.4], ["b", -12, -6.5, 0, 1.4], ["b", 12, -7, 0, 1.4], ["c", -45, -4, 0, 1.4]]
const BLUE := [Color(1, 1, 1), Color(0.8, 0.9, 1.05), Color(1.15, 1.15, 1.05), Color(0.9, 1.25, 0.95), Color(1.5, 1.1, 0.75)] # Kapı ve kepenk boyaları
# Güneş ve gök: Kod/TownLight.cs ile aynı olmalı
const SUN_AZIMUTH := 205.0
const SUN_HEIGHT := 44.0
const SUN_COLOR := Color("ffdeb6")
const SUN_ENERGY := 4.3
const SKY_SUN := 215.9
const SKY_ENERGY := 1.25
const FILL := 2.2 # Pişirirken göğün payı
const BOUNCE := 2.3
# Duvar parçalarında kenar silmesinin öne çıktığı yer: hepsi aynı çizgiye gelsin.
const EDGE := { "wall_brick_modular_01": 0.08, "wall_brick_modular_06": 0.26, "wall_brick_modular_14": 0.12, "wall_brick_modular_15": 0.1,
	"wall_brick_modular_16": 0.15, "window_brick_modular_01": 0.14, "window_brick_modular_02": 0.11, "window_brick_modular_03": 0.05,
	"window_brick_modular_04": 0.25, "window_brick_modular_05": 0.15, "doorway_brick_modular": 0.15, "arch_brick_modular_03": 0.24,
	"arch_brick_modular_06": 0.53, "window_bay_m_01": 0.26, "window_bay_m_02": 0.04 }

var _plan: PackedStringArray
var _rng := RandomNumberGenerator.new() # Görünüş: iki yarıda farklı
var _twin := RandomNumberGenerator.new() # Biçim: iki yarıda aynı
var _city := Node3D.new()
var _body := StaticBody3D.new()
var _meshes := {}
var _materials := {}
var _batches := {}
var _face := Transform3D.IDENTITY
var _chunk := ""
var _count := 0
var _block_of := {} # Kapalı kare → ada numarası
var _block_look := {} # Ada → [kat, biçim]: köşede buluşan iki cephe aynı yapı olsun
var _mirror := false # Siperler güney yarısına kuruluyor
var _land := PackedByteArray() # İnce karelerin zemini: 0 yapı, 1 kum, 2 taş meydan, 3 kaldırım, 4 asfalt
var _free := [] # Cephenin zemin katında dolu aralıklar: kapı, kepenk, pencere
var _upright := false # Tahtaları dikine çevirir
var _paint := Color.WHITE # Yapının kapı ve panjur boyası
var _lamps := PackedVector3Array() # Geçitlerin lambaları: ışıkları yalnız pişirilir
var _shaded := {} # Gölge gövdesi konmuş yapı kareleri
var _things: RefCounted # esya.gd: direk, tel, anten, tabela...
var _soft: Variant = Vector3.ZERO # Verilirse dörtgenin (ya da dört köşesinin) gölgelenme yönü: yumuşak görünür
var _cut := [false, false] # Yapının solunda ve sağında dik cephe var: yan duvar çizilmez
var _ends := [false, false] # Koşunun solu ve sağı dış köşe mi

func _initialize():
	var start := Time.get_ticks_msec()
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT + "ag"))
	_plan = FileAccess.get_file_as_string("res://plan.txt").strip_edges().split("\n")
	_city.name = "Sehir"
	_body.name = "Carpisma"
	_body.collision_mask = 0
	_rng.seed = 7
	if ResourceLoader.exists("res://esya.gd"):
		_things = load("res://esya.gd").new()
		_things.k = self
	_blocks()
	_ground()
	_runs()
	_ceilings()
	_covers()
	_landmarks()
	_wiring()
	_commit()
	_save(_city, "sehir.scn")
	_save(_body, "carpisma.scn")
	_light_scene()
	print("%d parça, %d ağ, %d çarpışma, %d ms" % [_count, _meshes.size(), _body.get_child_count(), Time.get_ticks_msec() - start])
	quit()

# ---------------------------------------------------------------- Plan

func _open(r: int, c: int) -> String:
	return "#" if r < 0 or c < 0 or r >= _plan.size() or c >= _plan[0].length() else _plan[r][c]

# Yolun yüksekliği: kısa yolun ortası yüksektir; -1 oraya çıkan basamaklar.
func _level(r: int, c: int) -> float:
	var m := mini(r, _plan.size() - 1 - r)
	if c < 22 or c > 23 or m < 10 or m > 14: return 0.0
	return -1.0 if m == 10 or m == 14 else RAISED

func _height_at(x: float, z: float) -> float:
	return maxf(_level(floori(z / CELL) + _plan.size() / 2, floori(x / CELL) + _plan[0].length() / 2), 0.0)

func _corner(r: float, c: float) -> Vector3:
	return Vector3((c - _plan[0].length() / 2.0) * CELL, 0, (r - _plan.size() / 2.0) * CELL)

func _blocks():
	var id := 0
	for r in _plan.size():
		for c in _plan[0].length():
			if _open(r, c) != "#" or _block_of.has(Vector2i(r, c)): continue
			var queue: Array[Vector2i] = [Vector2i(r, c)]
			_block_of[queue[0]] = id
			var middle := Vector3.ZERO
			var n := 0
			while n < queue.size():
				var at := queue[n]
				middle += _corner(at.x + 0.5, at.y + 0.5)
				n += 1
				for step in [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]:
					var next: Vector2i = at + step
					if next.x < 0 or next.y < 0 or next.x >= _plan.size() or next.y >= _plan[0].length(): continue
					if _open(next.x, next.y) == "#" and not _block_of.has(next):
						_block_of[next] = id
						queue.append(next)
			middle = (middle / n).snapped(Vector3.ONE * 0.5)
			_twin.seed = mini(hash([middle, n]), hash([middle * Vector3(1, 1, -1) + Vector3.ZERO, n]))
			_block_look[id] = [1 + int(_twin.randf() < 0.75), "tuğla" if _rng.randf() < (0.36 if middle.z < 0 else 0.14) else "sıva"]
			id += 1

# Açık karelerin kapalıya baktığı her düz kenar bir cephedir.
func _runs():
	var rows := _plan.size()
	var cols := _plan[0].length()
	for side in 4: # Cephenin baktığı yön: 0 güney (+z), 1 kuzey, 2 doğu (+x), 3 batı
		var step: Vector2i = [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)][side]
		for line in (rows if side < 2 else cols):
			var from := -1
			var kind := ""
			for k in (cols if side < 2 else rows) + 1:
				var r := line if side < 2 else k
				var c := k if side < 2 else line
				var here := _open(r, c)
				var wall := _open(r - step.x, c - step.y)
				var now := ""
				if here != "#" and wall == "#": now = "duvar" if here == "." else "geçit"
				elif here == "." and wall == ",": now = "kapı"
				if now == "duvar" and _level(r, c) != 0.0: now = "merdiven" if _level(r, c) < 0.0 else "yüksek"
				if now != kind:
					if kind != "": _run(side, line, from, k, kind)
					from = k
					kind = now

func _run(side: int, line: int, from: int, to: int, kind: String):
	var out: Vector3 = [Vector3.BACK, Vector3.FORWARD, Vector3.RIGHT, Vector3.LEFT][side]
	var right := Vector3.UP.cross(out)
	var left: Vector3
	match side:
		0: left = _corner(line, from)
		1: left = _corner(line + 1, to)
		2: left = _corner(to, line)
		3: left = _corner(from, line + 1)
	_face = Transform3D(Basis(right, Vector3.UP, out), left + Vector3.UP * (RAISED if kind == "yüksek" else 0.0))
	var length := (to - from) * CELL
	# İki yarıda aynı biçim: aynadaki eşinin kimliği ortak.
	var middle := left + right * length * 0.5
	var glass := Vector3(1, 1, -1)
	_twin.seed = mini(hash([out.round() + Vector3.ZERO, middle.round() + Vector3.ZERO]), hash([(out * glass).round() + Vector3.ZERO, (middle * glass).round() + Vector3.ZERO]))
	_chunk = "c%d_%d_%d" % [side, line, from]
	var back: Vector2i = [Vector2i(-1, 0), Vector2i(1, 0), Vector2i(0, -1), Vector2i(0, 1)][side]
	var first := Vector2i(line, from) if side < 2 else Vector2i(from, line)
	var last := Vector2i(line, to - 1) if side < 2 else Vector2i(to - 1, line)
	var along := Vector2i(0, 1) if side < 2 else Vector2i(1, 0)
	var before := first - along
	var after := last + along
	var ends := [_open(before.x, before.y) != "#" and _open(before.x + back.x, before.y + back.y) != "#", _open(after.x, after.y) != "#" and _open(after.x + back.x, after.y + back.y) != "#"]
	_ends = ends if side == 0 or side == 3 else [ends[1], ends[0]]
	var look: Array = _block_look.get(_block_of.get(first + back, -1), [2, "tuğla"])
	if kind == "kapı": _gate(length)
	elif kind == "geçit": _passage(length)
	elif kind == "merdiven":
		_cut = _ends
		_panel("siva_duz", Vector3.ZERO, length, 5.6, Color(1.0, 0.86, 0.66))
		_block(0, length, 5.6, 0.0, 6.0, "siva_duz", 0.0, Color(1.0, 0.86, 0.66))
		_wall(0, length, 0, 14, 0, 1)
	else: _street(length, _depth(side, line, from, to), middle, look, _across(side, line, from, to))

# Cephenin arkasındaki kapalı yerin kalınlığı (metre).
func _depth(side: int, line: int, from: int, to: int) -> float:
	var back: Vector2i = [Vector2i(-1, 0), Vector2i(1, 0), Vector2i(0, -1), Vector2i(0, 1)][side]
	for d in range(1, 5):
		for k in range(from, to):
			var r := line if side < 2 else k
			var c := k if side < 2 else line
			if _open(r + back.x * d, c + back.y * d) != "#": return (d - 1) * CELL * 0.5
	return 6.0

# Karşı cepheye uzaklık (metre).
func _across(side: int, line: int, from: int, to: int) -> float:
	var step: int = [1, -1, 1, -1][side]
	var best := 99
	for k in range(from, to):
		var d := 0
		while d < 30 and _open(line + step * d if side < 2 else k, k if side < 2 else line + step * d) != "#": d += 1
		best = mini(best, d)
	return best * CELL

func _street(length: float, depth: float, middle: Vector3, look: Array, across: float):
	var sizes: Array[float] = []
	var left := length
	while left > 0.1:
		var size: float = [7.2, 9.6, 12.0][_twin.randi() % 3]
		if left - size < 6.0: size = left if left < 14.5 else left * 0.5
		sizes.append(size)
		left -= size
	var at := 0.0
	var north := middle.z < 0
	for i in sizes.size():
		var size := sizes[i]
		var floors := 1 + int(_twin.randf() < 0.75) + int(_twin.randf() < 0.2)
		var back := _twin.randf_range(0.0, 0.3)
		var kind := "tuğla" if _rng.randf() < (0.36 if north else 0.18) else "sıva"
		if _rng.randf() < 0.16 and size > 6.5: kind = "ahşap"
		var corner: bool = (i == 0 and _ends[0]) or (i == sizes.size() - 1 and _ends[1])
		if i == 0 or i == sizes.size() - 1: back = 0.0
		if corner:
			floors = look[0]
			kind = look[1]
		_cut = [i == 0 and _ends[0], i == sizes.size() - 1 and _ends[1]]
		_free = []
		_paint = BLUE[[0, 0, 1, 1, 2, 3, 4][_rng.randi() % 7]]
		match kind:
			"tuğla": _brick(at, size, floors, back, depth)
			"ahşap": _timber(at, size, back, depth)
			_: _plaster(at, size, floors, back, depth)
		_wall(at, size, 0.0, 14.0, -back, 1.0)
		_drift(at, size, back)
		_dress(at, size, floors, back, depth, kind, corner)
		at += size
	# Dar sokağın üstüne gerilen gölgelik bezler
	if across <= 6.1 and _face.basis.z.x + _face.basis.z.z > 0.5 and length > 8.0:
		var x := _rng.randf_range(1.5, 4.0)
		while x < length - 3.0:
			_canopy(x, _rng.randf_range(1.7, 2.6), across)
			x += _rng.randf_range(4.5, 11.0)

# Zemin katta w genişliğinde boş yer: x, yoksa -1.
func _room(x: float, size: float, w: float) -> float:
	for i in 12:
		var a := x + _rng.randf_range(0.25, maxf(0.26, size - w - 0.25))
		var ok := a + w < x + size - 0.1
		for f: Array in _free: ok = ok and (a + w < f[0] or a > f[1])
		if ok:
			_free.append([a - 0.15, a + w + 0.15])
			return a
	return -1.0

# Cephenin önündeki, duvarındaki ve damındaki eşya.
func _dress(at: float, size: float, floors: int, back: float, depth: float, kind: String, corner: bool):
	var spot := -1.0
	if _things != null: _signpost(at, size, back)
	if kind == "sıva":
		if _rng.randf() < 0.14:
			spot = _room(at, size, 1.2)
			if spot >= 0.0: _rug(spot, 1.15, 3.1, -back + 0.05)
		if not corner and size > 7.0 and depth > 4.0 and _rng.randf() < 0.3:
			var r := _rng.randf_range(1.5, 2.1)
			_cupola(Vector3(at + size * _rng.randf_range(0.35, 0.65), floors * 3.5 + 0.15, -back - r - 0.8), r)
	if _rng.randf() < 0.22:
		spot = _room(at, size, 1.5)
		if spot >= 0.0: _jars(Vector3(spot + 0.75, 0, -back + 0.42), _rng.randi_range(1, 3), false)
	if _rng.randf() < 0.3 and kind != "ahşap":
		spot = _room(at, size, 2.6)
		if spot >= 0.0: _awning(spot, 2.6, -back)
	if _things == null: return
	var place := "%s_%d" % [_chunk, roundi(at * 10)]
	var save := _chunk
	_chunk = "ince_" + place
	if _rng.randf() < 0.5:
		spot = _room(at, size, 0.5)
		if spot >= 0.0: _things.meter(Vector3(spot + 0.25, 1.35, -back), 3.3)
	if _rng.randf() < 0.4: _things.drain(at + 0.12, floors * 3.5 + 0.1, -back + 0.09)
	if _rng.randf() < 0.45: _things.rubble(Vector3(at + _rng.randf_range(0.5, size - 0.5), 0, -back + 0.28), 0.6, _rng.randi_range(7, 16))
	if _rng.randf() < 0.24:
		spot = _room(at, size, 1.3)
		if spot >= 0.0: _things.pallet(Vector3(spot + 0.65, 0, -back + 0.1), 0.0, true)
	if _rng.randf() < 0.3 and floors > 1: _things.aircon(Vector3(at + _rng.randf_range(0.8, size - 0.8), 3.75, -back))
	_chunk = "acik_" + place
	var top := floors * (FLOOR if kind == "tuğla" else 3.5) + (0.25 if kind == "tuğla" else 0.2)
	if kind != "ahşap" and depth > 2.0:
		if _rng.randf() < 0.55: _things.antenna(Vector3(at + _rng.randf_range(0.6, size - 0.6), top, -back - _rng.randf_range(0.5, 1.4)), _rng.randf() * 360.0)
		if _rng.randf() < 0.45: _things.dish(Vector3(at + _rng.randf_range(0.6, size - 0.6), top, -back - 0.6), _rng.randf_range(-35, 35))
		if _rng.randf() < 0.3: _things.tank(Vector3(at + _rng.randf_range(1.0, size - 1.0), top, -back - 1.5), [Color(0.03, 0.12, 0.26), Color(0.05, 0.05, 0.055), Color(0.42, 0.38, 0.3)][_rng.randi() % 3])
	_chunk = save

# Bu cepheye düşen yol harfini istenen yere en yakın boş duvara püskürtür.
func _signpost(at: float, size: float, back: float):
	for m: Array in MARKS:
		for side: float in [1.0, -1.0]:
			var p: Vector3 = _face.affine_inverse() * Vector3(m[1], 0, m[2] * side)
			var w: float = m[4] * 1.15
			if absf(p.z) > 0.6 or p.x < at or p.x > at + size: continue
			for i in 60:
				var a: float = p.x - w * 0.5 + (0.2 * (i / 2 + 1)) * (1.0 if i % 2 else -1.0)
				if a < at + 0.45 or a + w > at + size - 0.45: continue
				var ok := true
				for f: Array in _free: ok = ok and (a + w < f[0] or a > f[1])
				if not ok: continue
				_free.append([a - 0.1, a + w + 0.1])
				_things.mark(m[0], Vector3(a + w * 0.5, 2.0, -back), Vector3.BACK, m[4], m[3] * int(side))
				break

# ---------------------------------------------------------------- Yapılar

# Taranmış tuğla cephe: zemin katta bir kapı, üstte pencere sırası, katların arasında silme, tepede korkuluk.
func _brick(x: float, length: float, floors: int, back: float, depth: float):
	var n := maxi(2, roundi(length / 2.42))
	var w := length / n
	var door := _rng.randi_range(0, n - 1)
	var last := ""
	for f in floors:
		var bay := _rng.randi_range(0, n - 1) if f == 1 and _rng.randf() < 0.75 else -1
		for i in n:
			var name := ""
			if f == 0: name = ["doorway_brick_modular", "wall_brick_modular_06"][_rng.randi() % 2] if i == door else _other(["wall_brick_modular_14", "window_brick_modular_01", "window_brick_modular_05", "wall_brick_modular_14", "window_brick_modular_04", "arch_brick_modular_03"], last)
			elif i == bay: name = "window_bay_m_02"
			else: name = _other(["window_brick_modular_01", "window_brick_modular_05", "wall_brick_modular_14", "window_brick_modular_01", "window_brick_modular_04"], last)
			last = name
			var at := Vector3(x + i * w, f * FLOOR, -back)
			if name == "window_bay_m_02": _module(name, at + Vector3(0, -0.4, 0), w, 4.25)
			else: _module(name, at, w, 3.55)
			if name == "doorway_brick_modular":
				if _rng.randf() < 0.7: _door(at + Vector3(w * 0.505, 0.06, -0.12), 1.14, 2.32)
				else: _leaf("door_wood_m_01", at + Vector3(w * 0.505, 0.08, -0.3), 1.14, 2.3)
			if f == 0 and name != "wall_brick_modular_14": _free.append([at.x, at.x + w])
		for i in n: _module("trim_brick_set:1" if f < floors - 1 else "wall_brick_set_01:1", Vector3(x + i * w, (f + 1) * FLOOR - (0.55 if f < floors - 1 else 0.42), -back - 0.16), w, 0.66 if f < floors - 1 else 1.33)
	_block(x, length, floors * FLOOR + 0.25, back, depth, "siva_duz", 0.0, Color(1.0, 0.86, 0.66))

# Sıvalı kerpiç ev: düz duvar, içe oturmuş kapı ve pencereler, dam altında dışa taşan kiriş uçları.
func _plaster(x: float, length: float, floors: int, back: float, depth: float):
	var n := maxi(1, roundi(length / 3.0))
	var w := length / n
	var tint: Color = [Color(1.0, 0.84, 0.62), Color(1.12, 1.0, 0.82), Color(0.92, 0.7, 0.5), Color(1.2, 1.12, 0.98), Color(1.0, 0.76, 0.6)][_rng.randi() % 5]
	var skin: String = ["siva_duz", "siva_duz", "siva_boya", "siva_kum"][_rng.randi() % 4]
	if skin == "siva_kum": tint = Color(1.0, 0.95, 0.88)
	var door := _rng.randi_range(0, n - 1)
	var market := _rng.randf() < 0.45 # Alt katı dükkân
	var wings := _rng.randf() < 0.5 # Pencereleri panjurlu
	var h := 3.5
	for f in floors:
		for i in n:
			var at := Vector3(x + i * w, f * h, -back)
			var wide := w > 2.6
			var pick := _rng.randf()
			var item := []
			if f == 0 and wide and ((i == door and pick < 0.3) or (i != door and market and pick < 0.75)):
				item = ["kepenk", minf(w - 0.6, _rng.randf_range(2.1, 2.8)), 2.4, 0.0]
			elif f == 0 and i == door and pick < 0.78: item = ["kapı", 1.45 if not wide else [1.5, 1.8, 2.0][_rng.randi() % 3], 2.7, 0.0]
			elif f == 0 and i == door:
				item = [["door_wood_s_02", 1.5, 2.3], ["door_wood_s_01", 1.33, 2.1], ["door_wood_s_03", 1.6, 2.4]][_rng.randi() % 3] + [0.0]
			elif f == 0 and pick < 0.42: item = [["vent_brick_02", 0.95, 0.88], ["window_wood_weathered_03", 0.86, 1.32], ["window_wood_01", 0.95, 1.44]][_rng.randi() % 3] + [1.15]
			elif f > 0 and pick < 0.8: item = [["window_wood_01", 0.95, 1.44], ["window_wood_weathered_02", 1.0, 1.42], ["window_wood_weathered_01", 0.85, 1.9], ["window_wood_weathered_03", 0.86, 1.32]][_rng.randi() % 4] + [0.75]
			if item and item[0].begins_with("vent"):
				_panel(skin, at, w, h, tint)
				_leaf(item[0], at + Vector3(w * 0.5, 1.5, 0.0), item[1], item[2])
				_free.append([at.x + w * 0.5 - 0.7, at.x + w * 0.5 + 0.7])
			elif item:
				_panel(skin, at, w, h, tint, Rect2((w - item[1]) * 0.5 + 0.04, item[3], item[1] - 0.08, item[2] - 0.04))
				if f == 0: _free.append([at.x + (w - item[1]) * 0.5 - 0.3, at.x + (w + item[1]) * 0.5 + 0.3])
				if item[0] == "kepenk":
					_shutter(at + Vector3(w * 0.5, 0, 0), item[1] - 0.08, item[2] - 0.04)
					if _things and _rng.randf() < 0.75: _things.sign(_rng.randi() % 8, at + Vector3(w * 0.5, 3.02, 0.04), minf(w - 0.35, 2.7))
				elif item[0] == "kapı":
					_arch(skin, at + Vector3(w * 0.5, 0, 0), item[1] - 0.08, item[2] - 0.04, tint)
					_door(at + Vector3(w * 0.5, 0, 0), item[1] - 0.08, item[2] - 0.04)
				else: _leaf(item[0], at + Vector3(w * 0.5, item[3], -0.16), item[1], item[2])
				if item[3] > 0.0 and wings: _wings(at + Vector3(w * 0.5, item[3], 0), item[1], item[2])
				if item[3] > 0.0: _box("tas", at + Vector3(w * 0.5, item[3] - 0.06, 0.05), Vector3(item[1] + 0.3, 0.12, 0.22), tint)
			else:
				_panel(skin, at, w, h, tint)
				if f == 0 and pick > 0.7: _module("detail_brick_s_03", at + Vector3(w * _rng.randf_range(0.1, 0.5), _rng.randf_range(0.6, 1.9), -0.2), 0.84, 0.77)
		if f > 0: _box("tas", Vector3(x + length * 0.5, f * h, -back + 0.03), Vector3(length, 0.16, 0.14), tint)
	var top := floors * h
	_box(skin, Vector3(x + length * 0.5, top + 0.4, -back - 0.15), Vector3(length, 0.8, 0.3), tint)
	_box("tas", Vector3(x + length * 0.5, top + 0.84, -back - 0.14), Vector3(length, 0.1, 0.42), tint)
	for i in int(length / 0.95): _box("ahsap", Vector3(x + 0.5 + i * 0.95, top - 0.18, -back + 0.12), Vector3(0.13, 0.13, 0.5), Color(0.8, 0.75, 0.7))
	if _rng.randf() < 0.6: _quoins(x, length, top, back)
	_block(x, length, top + 0.2, back, depth, skin, 0.0, tint)

# Zemin katı sıvalı, üst katı sokağa taşan ahşap çatkılı ev.
func _timber(x: float, length: float, back: float, depth: float):
	_plaster_base(x, length, back)
	var lift := 3.5
	var ahead := 0.7
	var n := maxi(3, roundi(length / 2.0))
	var w := length / n
	for i in n:
		var name: String = ["arch_wood_m", "wall_plaster_timbered", "wall_wood_modular_01"][(i + int(length)) % 3]
		var at := Vector3(x + i * w, lift + 0.1, -back + ahead)
		_module(name, at, w, 3.7)
		if name == "arch_wood_m": _leaf("window_wood_02", at + Vector3(w * 0.5, 0.52, -0.3), 1.2, 2.55)
	# Taşan katın altı, kirişleri ve payandaları
	_box("ahsap", Vector3(x + length * 0.5, lift + 0.05, -back + ahead * 0.5), Vector3(length, 0.1, ahead), Color(0.75, 0.7, 0.65))
	for i in int(length / 0.8) + 1: _box("ahsap", Vector3(minf(x + 0.1 + i * 0.8, x + length - 0.1), lift - 0.09, -back + ahead * 0.5 + 0.06), Vector3(0.16, 0.18, ahead + 0.12), Color(0.7, 0.64, 0.6))
	for i in range(0, n + 1, 2): _beam(Vector3(clampf(x + i * w, x + 0.15, x + length - 0.15), 2.55, -back), Vector3(clampf(x + i * w, x + 0.15, x + length - 0.15), 3.4, -back + ahead - 0.05), 0.14)
	_box("ahsap", Vector3(x + length * 0.5, lift + 3.86, -back + ahead * 0.5 + 0.15), Vector3(length + 0.1, 0.12, ahead + 0.7), Color(0.6, 0.55, 0.5))
	_box("siva_duz", Vector3(x + length * 0.5, lift + 4.2, -back + ahead - 0.3), Vector3(length, 0.6, 0.3), Color(1.05, 0.9, 0.7))
	_block(x, length, lift + 4.2, back - ahead, depth + ahead, "siva_duz", lift + 0.1, Color(1.05, 0.9, 0.7))
	_block(x, length, lift, back, depth, "siva_duz", 0.0, Color(1.12, 1.0, 0.82))

func _plaster_base(x: float, length: float, back: float):
	var n := maxi(2, roundi(length / 3.2))
	var w := length / n
	var shop := _rng.randi_range(0, n - 1)
	for i in n:
		var at := Vector3(x + i * w, 0, -back)
		if i == shop and w > 3.3:
			_panel("siva_duz", at, w, 3.5, Color(1.12, 1.0, 0.82), Rect2((w - 3.14) * 0.5, 0, 3.14, 2.92))
			_shutter(at + Vector3(w * 0.5, 0, 0), 3.14, 2.92)
			_free.append([at.x, at.x + w])
		elif i == shop:
			_panel("siva_duz", at, w, 3.5, Color(1.12, 1.0, 0.82), Rect2((w - 1.8) * 0.5, 0, 1.8, 2.7))
			_arch("siva_duz", at + Vector3(w * 0.5, 0, 0), 1.8, 2.7, Color(1.12, 1.0, 0.82))
			_door(at + Vector3(w * 0.5, 0, 0), 1.8, 2.7)
			_free.append([at.x + w * 0.5 - 1.2, at.x + w * 0.5 + 1.2])
		else:
			_panel("siva_duz", at, w, 3.5, Color(1.12, 1.0, 0.82))
			if _rng.randf() < 0.6:
				_leaf(["vent_brick_01", "vent_brick_02"][_rng.randi() % 2], at + Vector3(w * 0.5, 1.4, 0.0), 1.07, 1.0)
				_free.append([at.x + w * 0.5 - 0.65, at.x + w * 0.5 + 0.65])

# İki kanatlı boyalı tahta kapı; at deliğin alt ortası, duvarın yüzünde.
func _door(at: Vector3, w: float, h: float):
	var z := at.z - 0.2
	for side: float in [-1.0, 1.0]:
		var x := at.x + side * w * 0.25
		_upright = true
		_box("mavi_tahta", Vector3(x, at.y + h * 0.5, z), Vector3(w * 0.5 - 0.025, h, 0.06), _paint * _rng.randf_range(0.88, 1.08))
		_upright = false
		for k: float in [0.1, 0.5, 0.86]:
			_box("mavi_tahta", Vector3(x, at.y + h * k, z + 0.045), Vector3(w * 0.5 - 0.06, 0.13, 0.035), _paint * 0.82)
			_box("demir", Vector3(at.x + side * (w * 0.5 - 0.17), at.y + h * k, z + 0.07), Vector3(0.3, 0.035, 0.02), Color(0.05, 0.042, 0.036))
	_box("mavi_tahta", Vector3(at.x, at.y + h * 0.5, z + 0.045), Vector3(0.07, h, 0.04), _paint * 0.8)
	_box("demir", Vector3(at.x + 0.12, at.y + 1.05, z + 0.06), Vector3(0.05, 0.22, 0.05), Color(0.07, 0.055, 0.045))
	_box("tas", Vector3(at.x, at.y + 0.02, at.z + 0.02), Vector3(w + 0.3, 0.07, 0.42), Color(0.95, 0.88, 0.76))

# Kapı deliğinin üstünü kemere çevirir ve taş söve koyar.
func _arch(skin: String, at: Vector3, w: float, h: float, tint: Color):
	var r := w * 0.5
	var f := minf(r, 0.62)
	var c := at + Vector3(0, h - f, 0)
	var n := 12
	var stone := Color(1.05, 0.95, 0.8)
	for i in n:
		var a := PI * (1.0 - i / float(n))
		var b := PI * (1.0 - (i + 1) / float(n))
		var p := c + Vector3(cos(a) * r, sin(a) * f, 0)
		var q := c + Vector3(cos(b) * r, sin(b) * f, 0)
		var top := at.y + h
		_poly(skin, [p, q, Vector3(q.x, top, at.z), Vector3(p.x, top, at.z)], tint)
		var deep := Vector3(0, 0, -0.32)
		_poly(skin, [p + deep, q + deep, q, p], tint)
		# Sövenin kemer taşları
		var u := c + Vector3(cos(a) * (r + 0.2), sin(a) * (f + 0.2), 0)
		var v := c + Vector3(cos(b) * (r + 0.2), sin(b) * (f + 0.2), 0)
		var ahead := Vector3(0, 0, 0.055)
		var tone := stone * _rng.randf_range(0.82, 1.1)
		_poly("tas", [p + ahead, q + ahead, v + ahead, u + ahead], tone)
		_poly("tas", [u + ahead, v + ahead, v, u], tone)
		_poly("tas", [p, q, q + ahead, p + ahead], tone * 0.9)
	for side: float in [-1.0, 1.0]:
		var y := at.y
		while y < c.y - 0.05:
			var tall := minf(_rng.randf_range(0.3, 0.5), c.y - y)
			if c.y - y - tall < 0.15: tall = c.y - y
			_box("tas", Vector3(at.x + side * (r + 0.1), y + tall * 0.5, at.z + 0.01), Vector3(0.2, tall - 0.012, 0.09), stone * _rng.randf_range(0.8, 1.1))
			y += tall

# Dükkân kepengi: paslı sarmal sac, yan raylar, üstte kutusu.
func _shutter(at: Vector3, w: float, h: float):
	var skin: String = ["kepenk_pasli", "kepenk_pasli", "kepenk"][_rng.randi() % 3]
	var tint := Color.WHITE * _rng.randf_range(0.85, 1.15) if skin == "kepenk_pasli" else Color(0.42, 0.62, 0.8).lerp(_paint * 0.7, 0.4)
	var lift := 0.0 if _rng.randf() < 0.8 else _rng.randf_range(0.12, 0.5)
	var z := at.z - 0.16
	_quad(skin, Vector3(at.x - w * 0.5, at.y + lift, z), Vector3(w, 0, 0), Vector3(0, h - lift, 0), tint)
	_box("demir", Vector3(at.x, at.y + lift + 0.04, z + 0.02), Vector3(w - 0.08, 0.08, 0.05), Color(0.16, 0.14, 0.12))
	for side: float in [-1.0, 1.0]: _box("demir", Vector3(at.x + side * (w * 0.5 - 0.03), at.y + h * 0.5, z + 0.04), Vector3(0.07, h, 0.08), Color(0.1, 0.12, 0.14))
	_box("demir", Vector3(at.x, at.y + h + 0.06, at.z + 0.06), Vector3(w + 0.24, 0.3, 0.2), Color(0.1, 0.16, 0.22) * _rng.randf_range(0.8, 1.3))
	_box("tas", Vector3(at.x, at.y + 0.02, at.z + 0.04), Vector3(w + 0.2, 0.08, 0.4), Color(0.9, 0.84, 0.74))

# Pencerenin iki yanına açılmış tahta panjurlar; at pencerenin alt ortası.
func _wings(at: Vector3, w: float, h: float):
	for side: float in [-1.0, 1.0]:
		if _rng.randf() < 0.08: continue # Biri düşmüş
		var lean := _rng.randf_range(0.06, 0.3)
		var turn := Basis(Vector3.UP, -side * lean)
		_upright = true
		_box("mavi_tahta", at + Vector3(side * w * 0.5, h * 0.5, 0.05) + turn * Vector3(side * w * 0.25, 0, 0), Vector3(w * 0.48, h, 0.035), _paint * _rng.randf_range(0.85, 1.08), turn)
		_upright = false
		for k: float in [0.16, 0.84]: _box("mavi_tahta", at + Vector3(side * w * 0.5, h * k, 0.05) + turn * Vector3(side * w * 0.25, 0, 0.025), Vector3(w * 0.44, 0.08, 0.02), _paint * 0.8, turn)

# Yapının köşelerinde sıvadan taşan taşlar.
func _quoins(x: float, length: float, top: float, back: float):
	for side in 2:
		var y := 0.0
		var i := 0
		while y < top - 0.35:
			var tall := _rng.randf_range(0.27, 0.36)
			var w := (0.52 if i % 2 else 0.33) * _rng.randf_range(0.9, 1.1)
			if _rng.randf() < 0.82: _box("tas", Vector3(x + w * 0.5 if side == 0 else x + length - w * 0.5, y + tall * 0.5, -back - 0.02), Vector3(w, tall - 0.015, 0.09), Color(1.0, 0.9, 0.74) * _rng.randf_range(0.78, 1.1))
			y += tall
			i += 1

# Üstü kapalı geçidin iki ucundaki çift kemer ve üstündeki kat.
func _gate(length: float):
	var n := roundi(length / 3.0)
	_cut = [false, false]
	for i in n:
		_module("arch_brick_modular_06", Vector3(i * 3.0, 0, 0), 3.0, 3.92)
		_piers(i * 3.0, 3.0, 0.0, 1.0)
	# Ardına kadar açık duran büyük tahta kanatlar
	_paint = BLUE[0]
	for side: float in [0.0, 1.0]:
		var save := _face
		_face = _face * Transform3D(Basis(Vector3.UP, (0.5 - side) * PI * 0.94), Vector3(0.24 + side * (length - 0.48), 0, -1.75))
		_door_leaf(1.35, 2.9)
		_face = save
	n = maxi(2, roundi(length / 2.42))
	var w := length / n
	for i in n:
		_module(["window_brick_modular_05", "window_brick_modular_01"][i % 2], Vector3(i * w, 3.95, -0.02), w, 3.55)
		_module("trim_brick_set:1", Vector3(i * w, 3.6, -0.1), w, 0.6)
		_module("wall_brick_set_01:1", Vector3(i * w, 7.45, -0.18), w, 1.33)
	_block(0, length, 8.0, 0.0, 3.0, "siva_duz", 3.9, Color(1.0, 0.86, 0.66))

# Tek kanat; ortası yerel sıfırda, yüzü +z'ye bakar.
func _door_leaf(w: float, h: float):
	_upright = true
	_box("mavi_tahta", Vector3(0, h * 0.5 + 0.03, 0), Vector3(w, h, 0.07), _paint)
	_upright = false
	for k: float in [0.1, 0.5, 0.88]: _box("mavi_tahta", Vector3(0, h * k, 0.055), Vector3(w - 0.08, 0.15, 0.04), _paint * 0.82)

func _piers(x: float, w: float, z: float, depth: float):
	_wall(x, 0.58, 0, 3.92, z, depth)
	_wall(x + w - 0.6, 0.6, 0, 3.92, z, depth)
	_wall(x + 0.5, w - 1.0, 3.1, 11.0, z, depth)

# Geçidin iç duvarı ve ahşap kirişli tavanın yarısı.
func _passage(length: float):
	_panel("siva_duz", Vector3.ZERO, length, 3.9, Color(1.12, 1.0, 0.84))
	_panel("tugla", Vector3(0, 0, 0.05), length, 0.95, Color(0.95, 0.92, 0.88))
	_quad("tas", Vector3(0, 0.95, 0.06), Vector3(length, 0, 0), Vector3(0, 0, -0.06), Color(1.0, 0.92, 0.8))
	for i in roundi(length / CELL) + 1:
		var x := clampf(i * CELL, 0.1, length - 0.1)
		_box("ahsap", Vector3(x, 1.87, 0.1), Vector3(0.2, 3.74, 0.18), Color(0.72, 0.64, 0.56) * _rng.randf_range(0.85, 1.1))
	_drift(0, length, -0.05)
	_wall(0, length, 0, 8, 0, 1)

# Geçitlerin kirişli tavanı ve lambaları.
func _ceilings():
	_face = Transform3D.IDENTITY
	for r in _plan.size():
		for c in _plan[0].length():
			if _open(r, c) != ",": continue
			_chunk = "tavan%d_%d" % [r / 6, c / 6]
			var o := _corner(r + 0.5, c + 0.5)
			_box("ahsap", o + Vector3(0, 3.92, 0), Vector3(CELL, 0.12, CELL), Color(0.6, 0.55, 0.5))
			_shade(r, c)
			var wide := _open(r, c - 1) == "#" or _open(r, c + 1) == "#" # Geçit kuzey-güney uzanıyor
			for i in 3:
				var d := -1.0 + i
				_box("ahsap", o + (Vector3(0, 3.74, d) if wide else Vector3(d, 3.74, 0)), Vector3(CELL, 0.26, 0.2) if wide else Vector3(0.2, 0.26, CELL), Color(0.62, 0.56, 0.5))
			# Her iki karede bir, geçidin ortasına asılı lamba
			var first := _open(r, c + 1) == "," and _open(r, c - 1) == "#" if wide else _open(r + 1, c) == "," and _open(r - 1, c) == "#"
			if first and (r if wide else c) % 3 == 1:
				var p := _corner(r + 0.5, c + 1) if wide else _corner(r + 1, c + 0.5)
				_box("demir", p + Vector3(0, 3.45, 0), Vector3(0.025, 0.35, 0.025), Color(0.03, 0.03, 0.03))
				_ring(p + Vector3(0, 3.1, 0), [0.0, 0.2], [0.17, 0.04], "demir", Color(0.05, 0.1, 0.09), 12)
				_ring(p + Vector3(0, 3.0, 0), [0.0, 0.02], [0.1, 0.07], "lamba", Color.WHITE, 10)
				_lamps.append(p + Vector3(0, 2.85, 0))

# Tek yüzlü duvarlar arkadan gelen güneşi kesmez: geçidin üstüne ve yanındaki yapıların içine görünmeyen gölge gövdesi konur.
func _shade(r: int, c: int):
	var save := _chunk
	_chunk = "golge"
	_box("karanlik", _corner(r + 0.5, c + 0.5) + Vector3(0, 4.08, 0), Vector3(CELL + 0.6, 0.44, CELL + 0.6), Color.BLACK)
	for dr in [-1, 0, 1]:
		for dc in [-1, 0, 1]:
			var at := Vector2i(r + dr, c + dc)
			if _open(at.x, at.y) != "#" or _shaded.has(at): continue
			_shaded[at] = true
			# Açık havaya bakan yanda cephenin arkasında kalır
			var a := _corner(at.x, at.y)
			var b := _corner(at.x + 1, at.y + 1)
			if _open(at.x - 1, at.y) == ".": a.z += 0.7
			if _open(at.x + 1, at.y) == ".": b.z -= 0.7
			if _open(at.x, at.y - 1) == ".": a.x += 0.7
			if _open(at.x, at.y + 1) == ".": b.x -= 0.7
			for side in [[-1, 0], [1, 0], [0, -1], [0, 1]]: # Geçidin duvarına değmesin
				if _open(at.x + side[0], at.y + side[1]) != ",": continue
				if side[0] < 0: a.z += 0.04
				elif side[0] > 0: b.z -= 0.04
				elif side[1] < 0: a.x += 0.04
				else: b.x -= 0.04
			_box("karanlik", (a + b) * 0.5 + Vector3(0, 1.84, 0), Vector3(b.x - a.x, 3.68, b.z - a.z), Color.BLACK)
	_chunk = save

# Rüzgârın duvar dibine yığdığı kum: duvarla yerin keskin çizgisini kırar.
func _drift(x: float, length: float, back: float):
	var n := maxi(6, roundi(length / 0.4))
	var seed := _rng.randf() * 900.0
	var wave := FastNoiseLite.new()
	wave.frequency = 0.28
	wave.fractal_octaves = 3
	var high := func(f: float) -> float: return 0.025 + 0.2 * pow(clampf(wave.get_noise_2d(f, seed) + 0.5, 0.0, 1.0), 2.0)
	var wide := func(f: float) -> float: return 0.4 + 0.75 * clampf(wave.get_noise_2d(f, seed + 60.0) + 0.5, 0.0, 1.0)
	for i in n:
		var a := x + length * i / n
		var b := x + length * (i + 1) / n
		var ha: float = high.call(a)
		var hb: float = high.call(b)
		var wa: float = wide.call(a)
		var wb: float = wide.call(b)
		_soft = Vector3(0, 0.96, 0.28)
		_poly("zemin", [Vector3(a, -0.012, -back + wa), Vector3(b, -0.012, -back + wb), Vector3(b, hb * 0.42, -back + wb * 0.45), Vector3(a, ha * 0.42, -back + wa * 0.45)], Color(1, 1, 1, 0.1))
		_soft = Vector3(0, 0.9, 0.44)
		_poly("zemin", [Vector3(a, ha * 0.42, -back + wa * 0.45), Vector3(b, hb * 0.42, -back + wb * 0.45), Vector3(b, hb, -back - 0.14), Vector3(a, ha, -back - 0.14)], Color(1, 1, 1, 0.1))
	_soft = Vector3.ZERO

# Dükkân tentesi: iki çubuk üstünde sarkan çizgili bez.
func _awning(x: float, w: float, z: float, stall := false):
	var pair: Array = [[Color(0.24, 0.035, 0.025), Color(0.42, 0.33, 0.22)], [Color(0.025, 0.11, 0.13), Color(0.4, 0.33, 0.23)], [Color(0.32, 0.16, 0.035), Color(0.42, 0.34, 0.23)], [Color(0.33, 0.25, 0.16), Color(0.26, 0.19, 0.11)]][_rng.randi() % 4]
	var high := 2.62 if stall else _rng.randf_range(2.95, 3.2)
	var low := high - (0.42 if stall else _rng.randf_range(0.45, 0.75))
	var out := 1.75 if stall else _rng.randf_range(1.3, 1.8)
	var n := roundi(w / 0.36)
	for i in n:
		var a := x + w * i / n
		var b := x + w * (i + 1) / n
		for k in 3:
			var y0 := lerpf(high, low, k / 3.0) - sin(k / 3.0 * PI) * 0.09
			var y1 := lerpf(high, low, (k + 1) / 3.0) - sin((k + 1) / 3.0 * PI) * 0.09
			_poly("bez", [Vector3(a, y1, z + out * (k + 1) / 3.0), Vector3(b, y1, z + out * (k + 1) / 3.0), Vector3(b, y0, z + out * k / 3.0), Vector3(a, y0, z + out * k / 3.0)], pair[i % 2])
		_poly("bez", [Vector3(a, low - 0.2 - 0.05 * (i % 2), z + out + 0.01), Vector3(b, low - 0.2 - 0.05 * (i % 2), z + out + 0.01), Vector3(b, low, z + out), Vector3(a, low, z + out)], pair[i % 2])
	for side in ([] if stall else [x + 0.06, x + w - 0.06]):
		_beam(Vector3(side, low - 0.75, z), Vector3(side, low - 0.03, z + out - 0.02), 0.06)
		_beam(Vector3(side, high - 0.04, z), Vector3(side, low - 0.04, z + out), 0.05)
	_box("ahsap", Vector3(x + w * 0.5, low - 0.03, z + out - 0.02), Vector3(w, 0.06, 0.06), Color(0.7, 0.62, 0.55))

# İki yaka arasına gerilmiş sarkık bez.
func _canopy(x: float, w: float, across: float):
	var tint: Color = [Color(0.29, 0.22, 0.14), Color(0.2, 0.035, 0.024), Color(0.024, 0.09, 0.105), Color(0.22, 0.12, 0.04)][_rng.randi() % 4]
	var a := _rng.randf_range(4.1, 5.0)
	var b := _rng.randf_range(4.1, 5.0)
	var drop := _rng.randf_range(0.35, 0.7)
	var skew := _rng.randf_range(-0.7, 0.7)
	var n := 8
	for i in n:
		var p := []
		for k: int in [i, i + 1]:
			var f := k / float(n)
			p.append(Vector3(x + skew * f, lerpf(a, b, f) - sin(f * PI) * drop, across * f))
		_poly("bez", [p[1], p[1] + Vector3(w, 0.05, 0), p[0] + Vector3(w, 0.05, 0), p[0]], tint * (1.0 if i % 2 else 0.94))

# Duvara asılı kilim (dört desenden biri).
func _rug(x: float, w: float, top: float, z: float):
	var i := _rng.randi() % 4
	_poly("kilim", [Vector3(x, top - w * 1.95, z), Vector3(x + w, top - w * 1.95, z), Vector3(x + w, top, z), Vector3(x, top, z)], Color.WHITE, Vector2(i * 0.25 + 0.002, i * 0.25 + 0.248), "", [1.0, 0.0])
	_box("ahsap", Vector3(x + w * 0.5, top + 0.02, z), Vector3(w + 0.2, 0.05, 0.05), Color(0.6, 0.5, 0.42))

func _jars(at: Vector3, n: int, solid: bool):
	for i in n:
		var k := _rng.randf_range(0.75, 1.25)
		var p := at + Vector3((i - (n - 1) * 0.5) * 0.62, 0, _rng.randf_range(-0.08, 0.3 if solid else 0.05))
		var tint := Color(1.25, 0.8, 0.52) * _rng.randf_range(0.7, 1.1)
		var rings := [[0.0, 0.13], [0.1, 0.19], [0.2, 0.245], [0.32, 0.285], [0.44, 0.295], [0.55, 0.265], [0.64, 0.2], [0.7, 0.14], [0.75, 0.125], [0.8, 0.15], [0.83, 0.155], [0.83, 0.115], [0.6, 0.1]]
		for r in rings.size() - 1: _ring(p, [rings[r][0] * k, rings[r][1] * k], [rings[r + 1][0] * k, rings[r + 1][1] * k], "comlek", tint, 18)
	if solid: _solid(at + Vector3(0, 0.45, 0.1), Vector3(n * 0.62, 0.9, 0.62))

func _cupola(at: Vector3, r: float):
	_ring(at, [0.0, r], [0.5, r], "siva_duz", Color(1.1, 0.95, 0.75), 20)
	for i in 6:
		var a := i / 6.0 * PI * 0.5
		var b := (i + 1) / 6.0 * PI * 0.5
		_ring(at, [0.5 + sin(a) * r * 0.95, maxf(cos(a) * r, 0.02)], [0.5 + sin(b) * r * 0.95, maxf(cos(b) * r, 0.02)], "siva_duz", Color(1.15, 1.0, 0.8), 20)

# ---------------------------------------------------------------- Siperler (kuzey yarısı; güney yarısı aynadaki görüntüsü)

func _place(x: float, z: float, yaw: float):
	if _mirror:
		z = -z
		yaw = 180.0 - yaw
	_face = Transform3D(Basis(Vector3.UP, deg_to_rad(yaw)), Vector3(x, _height_at(x, z), z))

func _covers():
	_cut = [false, false]
	for turn in 2:
		_rng.seed = 31 + turn
		_mirror = turn == 1
		_chunk = "siper%d" % turn
		# Üs ve iki yanındaki sokak
		_ruin(-17.5, -53.2, 84, 3.0, 1.25)
		_ruin(17.5, -54.8, 96, 3.0, 1.25)
		_stall(1.8, -48.9, 0, 0)
		_cart(-27.0, -55.4, 14)
		_stall(-35.6, -56.2, 0, 1)
		_ruin(29.0, -52.6, 90, 2.4, 1.2)
		# Batı sokağı, tünel ve batı meydanı
		_ruin(-39.6, -46.0, 0, 2.8, 1.2)
		_place(-33.7, -41.6, -90); _jars(Vector3.ZERO, 3, true)
		_boxes(-42.2, -9.6, 4, 2)
		_cart(-31.2, -10.4, 66)
		_ruin(-28.0, -4.6, 86, 2.8, 1.2)
		_stall(-44.0, -4.0, 90, 2)
		_boxes(-36.4, -5.8, -8, 1)
		# Üst orta ve orta kapı
		_boxes(-4.6, -34.6, 6, 1)
		_stall(8.0, -39.6, -90, 1)
		_cart(4.6, -31.2, -20)
		_place(-8.3, -37.4, 90); _jars(Vector3.ZERO, 4, true)
		_ruin(6.8, -17.2, 90, 2.4, 1.2)
		# Orta meydan
		_ruin(-8.2, -8.0, 38, 3.0, 1.25)
		_boxes(5.4, -7.6, -14, 1)
		_stall(-6.6, -14.0, 0, 0)
		_stall(11.0, -9.6, -90, 2)
		# Kısa yol
		_ruin(16.4, -36.6, 90, 2.2, 1.2)
		_ruin(20.0, -24.0, 90, 2.4, 1.15)
		_boxes(16.3, -14.4, 6, 0)
		_cart(24.6, -16.6, 6)
		# Uzun yol ve doğu meydanı
		_ruin(35.0, -33.0, 0, 3.0, 1.25)
		_cart(40.4, -28.6, 84)
		_boxes(40.0, -21.6, 0, 0)
		_stall(34.0, -22.8, 90, 1)
		_boxes(37.4, -11.0, 4, 1)
		_stall(28.0, -8.6, 90, 0)
		_boxes(31.0, -4.4, 82, 2)
		_ruin(41.4, -4.8, -30, 2.6, 1.2)
		if _things != null: # Duvar dibindeki variller ve kasalar
			for v in [[-12.9, -48.9, 0], [27.9, -56.2, 1], [33.8, -30.2, 0], [44.2, -4.6, 0], [-11.3, -3.4, 0], [-24.9, -11.6, 0], [8.2, -28.0, 1], [-41.2, -40.0, 1], [21.9, -17.2, 0]]:
				_place(v[0], v[1], v[0] * 37.0)
				if v[2] == 1: _things.crates(Vector3.ZERO, 0.0)
				else:
					_things.drum(Vector3.ZERO, [Color(0.05, 0.13, 0.22), Color(0.26, 0.07, 0.03), Color(0.1, 0.15, 0.09)][_rng.randi() % 3])
					_things.drum(Vector3(0.66, 0, 0.12), Color(0.24, 0.1, 0.05))
	_mirror = false
	_well(29.6, 0.0)
	_place(19.0, 0.0, 90); _jars(Vector3.ZERO, 4, true)
	_stele()

# Oyunda siper sayılan çarpışma kutusu.
func _solid(center: Vector3, size: Vector3, turn := Basis.IDENTITY):
	var node := CollisionShape3D.new()
	node.shape = BoxShape3D.new()
	node.shape.size = size
	node.transform = _face * Transform3D(turn, center)
	node.name = "Siper"
	_body.add_child(node, true)

# Büyük tahta sandıklar. kind: 0 yan yana iki, 1 üstünde üçüncüsü olan iki, 2 tek yüksek sandık ve yanında alçağı.
func _boxes(x: float, z: float, yaw: float, kind: int):
	if _things == null:
		_ruin(x, z, yaw, 2.8, 1.25)
		return
	_place(x, z, yaw)
	var save: Array = _things._begin("acik_kasa", Vector3.ZERO)
	var tints := [Color(0.92, 0.94, 0.92), Color(0.8, 0.84, 0.86), Color(1.0, 0.98, 0.9)]
	var set: Array = [[[-0.62, 0, 0, 1.25, 0], [0.62, 0, 0.1, 1.0, 9]], [[-0.68, 0, 0, 1.3, 0], [0.68, 0, 0.06, 1.3, -3], [-0.5, 1.3, 0, 1.0, 11]], [[-0.4, 0, 0, 1.75, 0], [1.0, 0, 0.3, 0.95, 14]]][kind]
	for i in set.size(): _things._crate(Vector3(set[i][0], set[i][1], set[i][2]), set[i][4], Vector3.ONE * set[i][3], tints[(i + kind) % 3])
	_things._end(save)

# Yıkık kerpiç/tuğla duvar parçası: üstü basamak basamak kırık, dibinde dökülmüş tuğla.
func _ruin(x: float, z: float, yaw: float, length: float, height: float):
	_place(x, z, yaw)
	var plaster := _rng.randf() < 0.5
	var n := roundi(length / 0.24)
	var h := height
	for i in n:
		var edge := minf(i, n - 1 - i) / (n * 0.5)
		h = height * (0.92 + 0.1 * edge) + _rng.randf_range(-0.07, 0.09)
		if edge < 0.2: h -= _rng.randf_range(0.0, 0.22)
		var a := (i - n * 0.5) * length / n
		var b := a + length / n
		for s: float in [1.0, -1.0]:
			_quad("siva_duz" if plaster else "tugla", Vector3(a if s > 0 else b, 0, 0.2 * s), Vector3((b - a) * s, 0, 0), Vector3(0, h, 0), Color(1.05, 0.88, 0.66) if plaster else Color(1.05, 0.96, 0.86))
		_box("tugla", Vector3((a + b) * 0.5, h - 0.05, 0), Vector3(b - a, 0.1, 0.4), Color(1.0, 0.9, 0.78))
		if i == 0 or i == n - 1: _box("tugla", Vector3(a + 0.03 if i == 0 else b - 0.03, h * 0.5, 0), Vector3(0.06, h, 0.39), Color(1.0, 0.9, 0.78))
	for i in roundi(length * 9):
		var side := -1.0 if _rng.randf() < 0.5 else 1.0
		_box("tugla", Vector3(_rng.randf_range(-0.6, 0.6) * length, 0.03, side * (0.22 + absf(_rng.randfn(0, 0.28)))), Vector3(0.23, 0.07, 0.11) * _rng.randf_range(0.6, 1.1), Color(1.0, 0.85, 0.7) * _rng.randf_range(0.75, 1.15), Basis.from_euler(Vector3(_rng.randf_range(-0.3, 0.3), _rng.randf() * TAU, _rng.randf_range(-0.3, 0.3))))
	for side in 2:
		var save := _face
		_face = _face * Transform3D(Basis(Vector3.UP, PI * side), Vector3.ZERO)
		_drift(-length * 0.5 - 0.1, length + 0.2, -0.2)
		_face = save
	_solid(Vector3(0, height * 0.5, 0), Vector3(length, height, 0.42))

# Pazar tezgâhı: kalın tahtalı masa, dört direk, bez örtü, üstünde ve altında mal.
func _stall(x: float, z: float, yaw: float, goods: int):
	_place(x, z, yaw)
	var wood := Color(0.72, 0.62, 0.54)
	for i in 5: _box("ahsap", Vector3(_rng.randf_range(-0.03, 0.03), 0.92, -0.4 + i * 0.2), Vector3(2.4, 0.05, 0.19), wood * _rng.randf_range(0.8, 1.1))
	for sx: float in [-1.0, 1.0]:
		for sz: float in [-1.0, 1.0]: _box("ahsap", Vector3(sx * 1.16, 1.18 + sz * -0.12, sz * 0.46), Vector3(0.08, 2.36 - sz * 0.24, 0.08), wood * 0.85)
		_box("ahsap", Vector3(sx * 1.16, 2.32, 0), Vector3(0.06, 0.06, 1.1), wood * 0.8, Basis(Vector3.RIGHT, 0.25))
	for i in 9: _box("ahsap", Vector3(-1.08 + i * 0.27, 0.46, 0.42), Vector3(0.24, 0.84, 0.035), wood * _rng.randf_range(0.65, 1.0)) # Ön tahtalar
	for sx: float in [-1.0, 1.0]: _box("ahsap", Vector3(sx * 1.16, 0.46, 0), Vector3(0.035, 0.84, 0.84), wood * 0.75)
	_awning(-1.35, 2.7, -0.75, true)
	match goods:
		0: # Kumaş topları ve kilim
			for i in 7: _box("bez", Vector3(-0.9 + i * 0.3, 1.02 + 0.03 * (i % 2), -0.05), Vector3(0.24, 0.15, 0.7), [Color(0.24, 0.035, 0.025), Color(0.025, 0.11, 0.13), Color(0.32, 0.16, 0.035), Color(0.08, 0.05, 0.12)][i % 4])
			_rug(-0.55, 0.62, 0.9, 0.455)
		1: # Testiler
			for i in 5:
				var save := _face
				_face = _face * Transform3D(Basis.IDENTITY, Vector3(-0.85 + i * 0.42, 0.945, -0.05))
				_jars(Vector3.ZERO, 1, false)
				_face = save
		2: # Baharat ve tahıl çuvalları
			for i in 4:
				var p := Vector3(-0.8 + i * 0.53, 0.945, 0.0)
				_ring(p, [0.0, 0.2], [0.3, 0.22], "cuval", Color(0.3, 0.22, 0.13), 14)
				_ring(p, [0.28, 0.2], [0.42, 0.01], "bez", [Color(0.4, 0.13, 0.02), Color(0.42, 0.26, 0.03), Color(0.2, 0.04, 0.02), Color(0.36, 0.3, 0.17)][i], 14)
	_solid(Vector3(0, 0.48, 0), Vector3(2.4, 0.96, 1.0))

# İki tekerlekli yük arabası.
func _cart(x: float, z: float, yaw: float):
	_place(x, z, yaw)
	var wood := Color(0.68, 0.57, 0.48)
	for i in 6: _box("ahsap", Vector3(0, 0.78, -0.55 + i * 0.22), Vector3(2.3, 0.05, 0.21), wood * _rng.randf_range(0.75, 1.1))
	for s: float in [-1.0, 1.0]:
		for i in 2: _box("ahsap", Vector3(0, 0.95 + i * 0.19, s * 0.66), Vector3(2.3, 0.16, 0.04), wood * _rng.randf_range(0.75, 1.0))
		_box("ahsap", Vector3(1.75, 0.62, s * 0.42), Vector3(1.5, 0.08, 0.08), wood * 0.9, Basis(Vector3.BACK, -0.2)) # Oklar
		_box("ahsap", Vector3(-1.13, 0.95, s * 0.6), Vector3(0.06, 0.5, 0.06), wood * 0.8)
		# Tekerlek: çember ve parmaklar
		for i in 16:
			var a := TAU * i / 16
			_box("ahsap", Vector3(-0.1 + sin(a) * 0.58, 0.6 + cos(a) * 0.58, s * 0.8), Vector3(0.25, 0.09, 0.09), wood * 0.7, Basis(Vector3.BACK, -a))
		for i in 4: _box("ahsap", Vector3(-0.1, 0.6, s * 0.8), Vector3(0.06, 1.12, 0.05), wood * 0.75, Basis(Vector3.BACK, PI * i / 4))
		_box("ahsap", Vector3(-0.1, 0.6, s * 0.8), Vector3(0.18, 0.18, 0.16), wood * 0.6)
	_box("ahsap", Vector3(-1.14, 1.05, 0), Vector3(0.04, 0.34, 1.3), wood * 0.85)
	_box("ahsap", Vector3(-0.1, 0.62, 0), Vector3(0.1, 0.1, 1.6), wood * 0.6)
	for i in 6: # Çuvallar
		var p := Vector3(-0.78 + (i % 3) * 0.62, 0.8, -0.3 + (i / 3) * 0.58)
		var k := _rng.randf_range(0.85, 1.12)
		var sack := Color(0.33, 0.25, 0.16) * _rng.randf_range(0.7, 1.1)
		for r in [[0.0, 0.2, 0.08, 0.27], [0.08, 0.27, 0.28, 0.29], [0.28, 0.29, 0.42, 0.22], [0.42, 0.22, 0.5, 0.08], [0.5, 0.08, 0.58, 0.12]]: _ring(p, [r[0] * k, r[1] * k], [r[2] * k, r[3] * k], "cuval", sack, 14)
	_solid(Vector3(0, 0.68, 0), Vector3(2.3, 1.36, 1.7))

# Taş bilezikli, çatılı kuyu.
func _well(x: float, z: float):
	_place(x, z, 12)
	_ring(Vector3.ZERO, [0.0, 1.12], [0.82, 1.08], "tas", Color(0.95, 0.88, 0.76))
	_ring(Vector3.ZERO, [0.82, 1.18], [0.98, 1.18], "tas", Color(1.05, 0.98, 0.86))
	_ring(Vector3.ZERO, [0.82, 1.08], [0.82, 1.18], "tas", Color(0.9, 0.85, 0.76))
	_ring(Vector3.ZERO, [0.98, 1.18], [0.98, 0.8], "tas", Color(1.05, 0.98, 0.86))
	_ring(Vector3.ZERO, [0.98, 0.8], [0.5, 0.8], "tas", Color(0.5, 0.46, 0.4))
	_ring(Vector3.ZERO, [0.5, 0.8], [0.5, 0.01], "karanlik", Color.BLACK)
	for s: float in [-1.0, 1.0]:
		_box("ahsap", Vector3(s * 0.98, 1.6, 0), Vector3(0.14, 1.5, 0.14), Color(0.65, 0.56, 0.48))
		for k in 5: _box("ahsap", Vector3(0, 2.62 - k * 0.13, s * (0.1 + k * 0.21)), Vector3(2.7, 0.035, 0.26), Color(0.6, 0.5, 0.43) * _rng.randf_range(0.75, 1.1), Basis(Vector3.RIGHT, s * 0.56))
	_box("ahsap", Vector3(0, 1.75, 0), Vector3(2.1, 0.13, 0.13), Color(0.55, 0.47, 0.4))
	_box("ahsap", Vector3(0, 2.32, 0), Vector3(2.5, 0.12, 0.12), Color(0.55, 0.47, 0.4))
	_box("bez", Vector3(0.15, 1.42, 0), Vector3(0.03, 0.6, 0.03), Color(0.3, 0.22, 0.13))
	_ring(Vector3(0.15, 0.86, 0), [0.0, 0.13], [0.3, 0.17], "ahsap", Color(0.7, 0.6, 0.5), 12)
	_solid(Vector3(0, 0.49, 0), Vector3(2.2, 0.98, 1.5))
	_solid(Vector3(0, 0.49, 0), Vector3(1.5, 0.98, 2.2))

# B meydanının ortası: iki basamaklı kaide üstünde, dört yüzü yazılı bengü taş.
func _stele():
	_chunk = "yazit"
	_face = Transform3D(Basis(Vector3.UP, deg_to_rad(28)), Vector3.ZERO)
	_box("tas", Vector3(0, 0.1, 0), Vector3(4.4, 0.2, 3.4), Color(0.95, 0.88, 0.76))
	_box("tas", Vector3(0, 0.3, 0), Vector3(3.2, 0.2, 2.3), Color(1.0, 0.93, 0.8))
	_box("tas", Vector3(0, 0.62, 0), Vector3(2.0, 0.46, 1.15), Color(0.88, 0.8, 0.68))
	var w := 0.72
	var d := 0.26
	for s in 2:
		var save := _face
		_face = _face * Transform3D(Basis(Vector3.UP, PI * s), Vector3.ZERO)
		_poly("yazit", [Vector3(-w, 0.85, d), Vector3(w, 0.85, d), Vector3(w * 0.93, 4.0, d * 0.92), Vector3(-w * 0.93, 4.0, d * 0.92)], Color.WHITE, Vector2(0, 1), "", [1.0, 0.12])
		_poly("yazit", [Vector3(-w * 0.93, 4.0, d * 0.92), Vector3(w * 0.93, 4.0, d * 0.92), Vector3(w * 0.5, 4.45, d * 0.85), Vector3(-w * 0.5, 4.45, d * 0.85)], Color.WHITE, Vector2(0, 1), "", [0.12, 0.0])
		_poly("yazit", [Vector3(w, 0.85, d), Vector3(w, 0.85, -d), Vector3(w * 0.93, 4.0, -d * 0.92), Vector3(w * 0.93, 4.0, d * 0.92)], Color.WHITE, Vector2(0.17, 0.52), "", [1.0, 0.12])
		_poly("yazit", [Vector3(w * 0.93, 4.0, d * 0.92), Vector3(w * 0.93, 4.0, -d * 0.92), Vector3(w * 0.5, 4.45, -d * 0.85), Vector3(w * 0.5, 4.45, d * 0.85)], Color.WHITE, Vector2(0, 0.35), "", [0.12, 0.0])
		_face = save
	_poly("yazit", [Vector3(-w * 0.5, 4.45, d * 0.85), Vector3(w * 0.5, 4.45, d * 0.85), Vector3(w * 0.5, 4.45, -d * 0.85), Vector3(-w * 0.5, 4.45, -d * 0.85)], Color.WHITE, Vector2(0, 0.35), "", [0.1, 0.0])
	_wall(-2.2, 4.4, 0, 0.2, 1.7, 3.4)
	_wall(-1.6, 3.2, 0, 0.4, 1.15, 2.3)
	_solid(Vector3(0, 0.42, 0), Vector3(2.0, 0.85, 1.15))
	_solid(Vector3(0, 2.6, 0), Vector3(1.44, 3.7, 0.52))

# ---------------------------------------------------------------- Meydanlar ve ufuk

func _landmarks():
	# İki yarının ortasındaki geniş adalarda birer anıt: kuzeybatıda tuğla minare, güneydoğuda mavi kubbe. Her yerden görünür, yön buldurur.
	_face = Transform3D.IDENTITY
	_chunk = "anit"
	_minaret(Vector3(-21, 0, -42))
	_dome(Vector3(27, 0, 34.5))

# Burana Kulesi gibi yukarı daralan, tuğla kuşaklı minare.
func _minaret(at: Vector3):
	var rings := [[0.0, 2.7], [7.0, 2.62], [7.0, 2.9], [7.6, 2.9], [7.6, 2.5], [12.4, 2.25], [12.4, 2.42], [12.7, 2.42], [12.7, 2.2], [17.6, 1.95], [17.6, 2.12], [17.9, 2.12], [17.9, 1.9], [21.4, 1.72], [21.8, 2.1], [22.3, 2.5], [22.5, 2.5], [22.5, 2.3], [23.3, 2.3], [23.3, 1.5]]
	for i in rings.size() - 1: _ring(at, rings[i], rings[i + 1], "tugla", Color(1.12, 0.98, 0.84) if i % 4 != 2 else Color(0.16, 0.5, 0.56))
	for i in 8: _box("tugla", at + Vector3(sin(i * TAU / 8), 0, cos(i * TAU / 8)) * 1.3 + Vector3(0, 24.4, 0), Vector3(0.45, 2.3, 0.45), Color(1.1, 0.95, 0.82), Basis(Vector3.UP, i * TAU / 8))
	for r in [[[25.5, 1.75], [25.8, 1.75]], [[25.8, 1.65], [26.9, 1.3]], [[26.9, 1.3], [27.8, 0.7]], [[27.8, 0.7], [28.4, 0.05]]]: _ring(at, r[0], r[1], "cini", Color.WHITE)
	_ring(at, [23.3, 1.0], [25.6, 1.0], "karanlik", Color.WHITE)

# Kasnağı kitabe kuşaklı, dilimsiz türkuaz kubbe.
func _dome(at: Vector3):
	var rings := [[0.0, 4.3], [10.6, 4.3], [10.6, 4.55], [11.0, 4.55], [11.0, 4.2], [14.0, 4.2], [14.0, 4.4], [14.4, 4.4]]
	for i in rings.size() - 1: _ring(at, rings[i], rings[i + 1], "cini" if i == 4 else "tugla", Color(1.1, 0.96, 0.82) if i != 4 else Color(0.8, 0.95, 1.1))
	var old := [14.4, 4.3]
	for i in 9:
		var f := (i + 1) / 9.0
		var new := [14.4 + 5.6 * pow(sin(f * PI * 0.5), 0.92), 4.3 * pow(cos(f * PI * 0.5), 0.8) * (1.0 + 0.06 * sin(f * PI))]
		_ring(at, old, new, "cini", Color.WHITE)
		old = new
	_ring(at, [19.9, 0.12], [21.2, 0.05], "ahsap", Color(0.9, 0.7, 0.3))

func _ring(at: Vector3, a: Array, b: Array, skin: String, tint: Color, n := 28):
	var out: Vector3 = Vector3.UP * (a[1] - b[1])
	var tall: float = b[0] - a[0]
	for i in n:
		var p := TAU * i / n
		var q := TAU * (i + 1) / n
		var u := Vector3(sin(p), 0, cos(p))
		var v := Vector3(sin(q), 0, cos(q))
		_soft = [u * tall + out, v * tall + out, v * tall + out, u * tall + out]
		_poly(skin, [at + u * a[1] + Vector3.UP * a[0], at + v * a[1] + Vector3.UP * a[0], at + v * b[1] + Vector3.UP * b[0], at + u * b[1] + Vector3.UP * b[0]], tint, Vector2(p, q) * maxf(a[1], b[1]))
	_soft = Vector3.ZERO

# ---------------------------------------------------------------- Zemin

func _kind(r: int, c: int) -> int:
	var cols := _plan[0].length() * FINE
	return 0 if r < 0 or c < 0 or c >= cols or r >= _plan.size() * FINE else _land[r * cols + c]

func _inside(rects: Array, x: float, z: float) -> bool:
	for q: Array in rects:
		if x > q[0] and x < q[2] and z > q[1] and z < q[3]: return true
	return false

# İnce karelerin zeminini belirler.
func _survey():
	var step := CELL / FINE
	for r in _plan.size() * FINE:
		for c in _plan[0].length() * FINE:
			var mark := _open(r / FINE, c / FINE)
			var x := (c + 0.5) * step - _plan[0].length() * CELL * 0.5
			var z := -absf((r + 0.5) * step - _plan.size() * CELL * 0.5)
			var kind := 1
			if mark == "#": kind = 0
			elif mark == ",": kind = 2
			elif _inside(ROADS, x, z): kind = 4
			elif _inside(STREETS, x, z): kind = 3
			elif absf(x) < 12.0 and z > -15.0: kind = 2
			_land.append(kind)

# Köşenin temizliği (0 kum altında, 1 temiz): yolun bittiği yerde, duvar dibinde ve bordürün önünde kum birikir.
func _clean(r: int, c: int, kind: int) -> float:
	var out := 1.0
	for dr in range(-3, 3):
		for dc in range(-3, 3):
			var other := _kind(r + dr, c + dc)
			if other == kind: continue
			var far := maxi(dr if dr >= 0 else -dr - 1, dc if dc >= 0 else -dc - 1)
			if other == 1 or other == 2: out = minf(out, [0.0, 0.4, 0.8][far])
			elif other == 0: out = minf(out, [0.45, 0.8, 1.0][far])
			elif kind == 4: out = minf(out, [0.66, 0.95, 1.0][far])
	return out

func _ground():
	_face = Transform3D.IDENTITY
	_survey()
	for r in _plan.size():
		for c in _plan[0].length():
			var near := false
			for dr in [-1, 0, 1]:
				for dc in [-1, 0, 1]: near = near or _open(r + dr, c + dc) != "#"
			if not near: continue
			_chunk = "z%d_%d" % [r / 7, c / 7]
			var level := _level(r, c)
			if level < 0.0:
				_stairs(r, c)
				continue
			var o := _corner(r, c) + Vector3.UP * level
			var kind := _kind(r * FINE, c * FINE)
			if kind >= 3:
				var step := CELL / FINE
				for i in FINE:
					for j in FINE:
						var fr := r * FINE + i
						var fc := c * FINE + j
						var here := _kind(fr, fc)
						var p := o + Vector3(j * step, 0, i * step)
						var shade := []
						for k in [Vector2i(1, 0), Vector2i(1, 1), Vector2i(0, 1), Vector2i(0, 0)]: shade.append(Color(1, 1, 1, _clean(fr + k.x, fc + k.y, here)))
						_poly("asfalt" if here == 4 else "kaldirim", [p + Vector3(0, 0, step), p + Vector3(step, 0, step), p + Vector3(step, 0, 0), p], shade)
				continue
			# Köşenin duvara ya da asfalta değip değmediği renk kanalında: gölgelendirici oraya kum yığar.
			var shade := []
			for k in [Vector2i(1, 0), Vector2i(1, 1), Vector2i(0, 1), Vector2i(0, 0)]:
				var walls := 0
				var road := false
				for d in [Vector2i(0, 0), Vector2i(-1, 0), Vector2i(0, -1), Vector2i(-1, -1)]:
					walls += int(_open(r + k.x + d.x, c + k.y + d.y) == "#")
					road = road or _kind((r + k.x) * FINE + d.x, (c + k.y) * FINE + d.y) >= 3
				shade.append(Color(1, 1, 1, 0.0 if road else [1.0, 0.55, 0.25, 0.1, 0.0][walls]))
			_poly("meydan" if kind == 2 else "zemin", [o + Vector3(0, 0, CELL), o + Vector3(CELL, 0, CELL), o + Vector3(CELL, 0, 0), o], shade)
	_curbs()
	_chunk = "z"
	_wall(-60, 120, -1, 0, 75, 150)
	for turn in 2: # Yüksek yolun gövdesi ve basamakların altındaki eğim
		_face = Transform3D(Basis(Vector3.UP, 0), Vector3(18, 0, -25.5 if turn == 0 else 25.5))
		_bump(Vector3(0, RAISED * 0.5, 0), Vector3(6, RAISED, 9), Basis.IDENTITY)
		var tilt := atan2(RAISED, CELL)
		var long := Vector2(RAISED, CELL).length()
		for side: float in [-1.0, 1.0]:
			var turned := Basis(Vector3.RIGHT, side * tilt)
			_bump(Vector3(0, RAISED * 0.5, side * (4.5 + CELL * 0.5)) - turned.y * 0.25, Vector3(6, 0.5, long), turned)
	_face = Transform3D.IDENTITY

# Zemin çarpışması: üstünde yürünür, haritada siper sayılmaz.
func _bump(center: Vector3, size: Vector3, turn: Basis):
	var node := CollisionShape3D.new()
	node.shape = BoxShape3D.new()
	node.shape.size = size
	node.transform = _face * Transform3D(turn, center)
	node.name = "Zemin"
	_body.add_child(node, true)

# Bir karelik taş merdiven; yüksek yola doğru çıkar.
func _stairs(r: int, c: int):
	var o := _corner(r + 0.5, c + 0.5)
	var up := -1.0 if _level(r - 1, c) == RAISED else 1.0 # Yükselen yön: -z ya da +z
	var n := 7
	for i in n:
		var deep := CELL / n
		var h := RAISED * (i + 1) / n
		_box("tas", o + Vector3(0, h * 0.5, up * (-CELL * 0.5 + deep * (i + 0.5))), Vector3(CELL, h, deep), Color(1.0, 0.92, 0.78) * _rng.randf_range(0.85, 1.08))

# Asfaltla kaldırımın arasındaki boyası dökülmüş sarı taşlar.
func _curbs():
	var rows := _plan.size() * FINE
	var cols := _plan[0].length() * FINE
	for axis in 2:
		for line in range(1, rows if axis == 0 else cols):
			var from := 0
			var side := 0
			for k in (cols if axis == 0 else rows) + 1:
				var a := _kind(line - 1, k) if axis == 0 else _kind(k, line - 1)
				var b := _kind(line, k) if axis == 0 else _kind(k, line)
				var now := 1 if a == 4 and b == 3 else -1 if a == 3 and b == 4 else 0
				if now == side: continue
				if side != 0: _curb(axis, line, from, k, side)
				from = k
				side = now

func _curb(axis: int, line: int, from: int, to: int, side: int):
	var out := Vector3(0, 0, -side) if axis == 0 else Vector3(-side, 0, 0) # Yola bakan yön
	var right := Vector3.UP.cross(out)
	var step := 1.0 / FINE
	var p := _corner(line * step, from * step) if axis == 0 else _corner(from * step, line * step)
	var q := _corner(line * step, to * step) if axis == 0 else _corner(to * step, line * step)
	if right.dot(q - p) < 0.0: p = q
	_face = Transform3D(Basis(right, Vector3.UP, out), p)
	var length := (to - from) * CELL * step
	var x := 0.0
	while x < length - 0.05:
		var w := _rng.randf_range(0.85, 1.15)
		if length - x < 1.5: w = length - x
		var at := _face * Vector3(x + w * 0.5, 0, 0)
		_chunk = "z%d_%d" % [int(at.z / CELL + _plan.size() * 0.5) / 7, int(at.x / CELL + _plan[0].length() * 0.5) / 7]
		if _rng.randf() > 0.05:
			var h := _rng.randf_range(0.05, 0.075)
			var z := _rng.randf_range(-0.012, 0.012)
			var a := x + 0.008
			var b := x + w - 0.008
			var skin := "bordur" if _rng.randf() < 0.88 else "tas"
			var tint := Color.WHITE * _rng.randf_range(0.8, 1.1)
			_poly(skin, [Vector3(a, -0.01, z), Vector3(b, -0.01, z), Vector3(b, h * 0.65, z), Vector3(a, h * 0.65, z)], tint)
			_poly(skin, [Vector3(a, h * 0.65, z), Vector3(b, h * 0.65, z), Vector3(b, h, z - 0.035), Vector3(a, h, z - 0.035)], tint)
			_poly(skin, [Vector3(a, h, z - 0.035), Vector3(b, h, z - 0.035), Vector3(b, h, z - 0.17), Vector3(a, h, z - 0.17)], tint)
			_poly(skin, [Vector3(b, -0.01, z - 0.17), Vector3(a, -0.01, z - 0.17), Vector3(a, h, z - 0.17), Vector3(b, h, z - 0.17)], tint)
		x += w
	_face = Transform3D.IDENTITY

# ---------------------------------------------------------------- Parçalar

func _other(list: Array, last: String) -> String:
	var name: String = list[_rng.randi() % list.size()]
	return name if name != last else list[(list.find(name) + 1) % list.size()]

# Duvar parçası: sol alt köşesi at, genişliği w, boyu h olacak biçimde ölçeklenir.
func _module(name: String, at: Vector3, w: float, h: float):
	var mesh := _piece(name)
	var box := mesh.get_aabb()
	var k := Vector3((w + 0.05) / box.size.x, h / box.size.y, 1.0)
	_put(name, mesh, Transform3D(Basis.from_scale(k), at + Vector3(-0.025 - box.position.x * k.x, -box.position.y * k.y, -EDGE.get(name, box.end.z if name.contains("wood") or name.contains("timber") else 0.0))))

# Kapı ya da pencere: alt orta noktası at.
func _leaf(name: String, at: Vector3, w: float, h: float):
	var mesh := _piece(name)
	var box := mesh.get_aabb()
	var k := Vector3(w / box.size.x, h / box.size.y, 1.0)
	_put(name, mesh, Transform3D(Basis.from_scale(k), at + Vector3(-box.get_center().x * k.x, -box.position.y * k.y, 0)))

func _put(name: String, mesh: ArrayMesh, local: Transform3D):
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.transform = _face * local
	node.name = name.replace(":", "_")
	node.layers = 2
	node.gi_mode = GeometryInstance3D.GI_MODE_STATIC
	_city.add_child(node, true)
	_count += 1

func _piece(name: String) -> ArrayMesh:
	if _meshes.has(name): return _meshes[name]
	var path := OUT + "ag/" + name.replace(":", "_") + ".res"
	if ResourceLoader.exists(path):
		_meshes[name] = load(path)
		return _meshes[name]
	var file := name.get_slice(":", 0)
	var only := name.get_slice(":", 1).to_int() if name.contains(":") else -1
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	doc.append_from_file("res://ham/%s.glb" % file, state)
	var root := doc.generate_scene(state)
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var index := 0
	for node: MeshInstance3D in root.find_children("*", "MeshInstance3D", true, false):
		if only < 0 or index == only:
			var at := Transform3D.IDENTITY
			var p: Node = node
			while p != root:
				at = p.transform * at
				p = p.get_parent()
			for s in node.mesh.get_surface_count(): tool.append_from(node.mesh, s, at)
		index += 1
	root.free()
	tool.generate_tangents()
	var raw := tool.commit()
	if EDGE.has(name) and name != "arch_brick_modular_06" and not name.begins_with("window_bay"): raw = _front(raw)
	raw.lightmap_unwrap(Transform3D.IDENTITY, TEXEL)
	var hint := raw.lightmap_size_hint
	var full := ImporterMesh.new()
	full.add_surface(Mesh.PRIMITIVE_TRIANGLES, raw.surface_get_arrays(0), [], {}, _scan(file), "", Mesh.ARRAY_FLAG_COMPRESS_ATTRIBUTES)
	full.generate_lods(25.0, 60.0, [])
	var mesh := full.get_mesh()
	mesh.lightmap_size_hint = hint
	ResourceSaver.save(mesh, path, ResourceSaver.FLAG_COMPRESS)
	_meshes[name] = load(path)
	return _meshes[name]

# Duvarın içinde kalan arka yüzleri atar.
func _front(mesh: ArrayMesh) -> ArrayMesh:
	var a := mesh.surface_get_arrays(0)
	var keep := PackedInt32Array()
	var index: PackedInt32Array = a[Mesh.ARRAY_INDEX]
	var normal: PackedVector3Array = a[Mesh.ARRAY_NORMAL]
	for i in range(0, index.size(), 3):
		if normal[index[i]].z + normal[index[i + 1]].z + normal[index[i + 2]].z > -1.2: keep.append_array([index[i], index[i + 1], index[i + 2]])
	print("  arka yüz: %d → %d üçgen" % [index.size() / 3, keep.size() / 3])
	a[Mesh.ARRAY_INDEX] = keep
	var out := ArrayMesh.new()
	out.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
	return out

func _scan(name: String) -> Material:
	var path := OUT + "malzeme/%s.tres" % name
	if ResourceLoader.exists(path): return load(path)
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT + "malzeme"))
	var m := ORMMaterial3D.new()
	m.albedo_texture = load(OUT + "doku/%s_renk.jpg" % name)
	m.normal_enabled = true
	m.normal_texture = load(OUT + "doku/%s_normal.jpg" % name)
	m.orm_texture = load(OUT + "doku/%s_orm.jpg" % name)
	m.ao_light_affect = 0.1
	m.albedo_color = Color(1.42, 1.38, 1.32) if name.contains("brick") else Color(1.1, 1.12, 1.14) # Kirli tuğla gölgede kararmasın
	m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	ResourceSaver.save(m, path)
	return load(path)

# ---------------------------------------------------------------- Düz yüzeyler

# Delikli duvar: hole yerel (x, alt, en, boy); kenarları içeri döner.
func _panel(skin: String, at: Vector3, w: float, h: float, tint: Color, hole := Rect2()):
	if hole.size == Vector2.ZERO:
		_quad(skin, at, Vector3(w, 0, 0), Vector3(0, h, 0), tint)
		return
	var a := hole.position
	var b := hole.end
	_quad(skin, at, Vector3(a.x, 0, 0), Vector3(0, h, 0), tint)
	_quad(skin, at + Vector3(b.x, 0, 0), Vector3(w - b.x, 0, 0), Vector3(0, h, 0), tint)
	_quad(skin, at + Vector3(a.x, b.y, 0), Vector3(b.x - a.x, 0, 0), Vector3(0, h - b.y, 0), tint)
	if a.y > 0: _quad(skin, at + Vector3(a.x, 0, 0), Vector3(b.x - a.x, 0, 0), Vector3(0, a.y, 0), tint)
	var deep := Vector3(0, 0, -0.32)
	_quad(skin, at + Vector3(a.x, a.y, 0), deep, Vector3(0, b.y - a.y, 0), tint)
	_quad(skin, at + Vector3(b.x, a.y, 0) + deep, -deep, Vector3(0, b.y - a.y, 0), tint)
	_quad(skin, at + Vector3(a.x, b.y, 0), Vector3(b.x - a.x, 0, 0), deep * -1.0, tint, "", true)
	if a.y > 0: _quad(skin, at + Vector3(a.x, a.y, 0), Vector3(b.x - a.x, 0, 0), deep, tint)

# Yapının gövdesi: boşlukların arkasındaki karanlık, yanlar ve dam.
func _block(x: float, length: float, top: float, back: float, depth: float, skin: String, bottom := 0.0, tint := Color.WHITE):
	var z := -back - 0.62
	var front := -back - 0.03
	var far := minf(z - 0.5, -depth)
	_quad("karanlik", Vector3(x, bottom, z), Vector3(length, 0, 0), Vector3(0, top - bottom, 0), Color.BLACK)
	if not _cut[0]: _quad(skin, Vector3(x, bottom, far), Vector3(0, 0, front - far), Vector3(0, top - bottom, 0), tint)
	if not _cut[1]: _quad(skin, Vector3(x + length, bottom, front), Vector3(0, 0, far - front), Vector3(0, top - bottom, 0), tint)
	_quad("dam", Vector3(x, top, front), Vector3(length, 0, 0), Vector3(0, 0, far - front), Color.WHITE)
	_quad(skin, Vector3(x + length, bottom, far), Vector3(-length, 0, 0), Vector3(0, top - bottom, 0), tint)
	var occluder := OccluderInstance3D.new()
	occluder.occluder = BoxOccluder3D.new()
	occluder.occluder.size = Vector3(length - 0.1, top - bottom - 0.4, z - far - 0.1)
	occluder.transform = _face * Transform3D(Basis.IDENTITY, Vector3(x + length * 0.5, (top + bottom) * 0.5 - 0.1, (z + far) * 0.5))
	occluder.name = "Ortucu"
	_city.add_child(occluder, true)

func _box(skin: String, center: Vector3, size: Vector3, tint: Color, turn := Basis.IDENTITY):
	var h := size * 0.5
	for axis: int in 3:
		for sign: float in [-1.0, 1.0]:
			var n := Vector3.ZERO
			n[axis] = sign
			var up: Vector3 = Vector3.UP if axis != 1 else Vector3.FORWARD * sign
			var across := up.cross(n)
			var o := center + turn * (n * h[axis] - across * absf(across.dot(h)) - up * absf(up.dot(h)))
			_quad(skin, o, turn * across * absf(across.dot(size)), turn * up * absf(up.dot(size)), tint)

func _beam(a: Vector3, b: Vector3, thick: float):
	var way := b - a
	_box("ahsap", (a + b) * 0.5, Vector3(thick, thick, way.length()), Color(0.68, 0.62, 0.56), Basis.looking_at(way.normalized(), Vector3.RIGHT))

# Köşesi o, kenarları u (sağa) ve v (yukarı); ön yüzü u × v yönüne bakar.
func _quad(skin: String, o: Vector3, u: Vector3, v: Vector3, tint: Color, chunk := "", flip := false):
	if u.length() < 0.001 or v.length() < 0.001: return
	if flip:
		v = -v
		o -= v
	_poly(skin, [o, o + u, o + u + v, o + v], tint, Vector2.ZERO, chunk)

# Dört köşe: sol alt, sağ alt, sağ üst, sol üst. Doku metre cinsindendir; span verilirse yatay doku oradan (silindir).
func _poly(skin: String, points: Array, tint: Variant, span := Vector2.ZERO, chunk := "", rise_uv := []):
	var key := (_chunk if chunk == "" else chunk) + "|" + skin
	if not _batches.has(key): _batches[key] = [PackedVector3Array(), PackedVector3Array(), PackedFloat32Array(), PackedVector2Array(), PackedColorArray(), PackedInt32Array()]
	var b: Array = _batches[key]
	var first: int = b[0].size()
	var p: Array[Vector3] = []
	if _upright: points = [points[1], points[2], points[3], points[0]]
	for point: Vector3 in points: p.append(_face * point)
	var side := p[1] - p[0] if p[1].distance_to(p[0]) > p[2].distance_to(p[3]) else p[2] - p[3]
	var rise := (p[3] - p[0]) + (p[2] - p[1])
	var n := side.cross(rise).normalized()
	var across := side.normalized()
	var up := n.cross(across)
	for i in 4:
		b[0].append(p[i])
		b[1].append((_face.basis * _soft[i]).normalized() if _soft is Array else n if _soft == Vector3.ZERO else (_face.basis * _soft).normalized())
		b[2].append_array([across.x, across.y, across.z, 1.0])
		b[3].append(Vector2(p[i].dot(across), -p[i].dot(up)) if span == Vector2.ZERO else Vector2([span.x, span.y, span.y, span.x][i], -p[i].y if rise_uv.is_empty() else rise_uv[i / 2]))
		b[4].append(tint[i] if tint is Array else tint)
	b[5].append_array([first, first + 2, first + 1, first, first + 3, first + 2])

# Direkler ve aralarındaki teller, bölge harfleri, hurmalar.
func _wiring():
	if _things == null: return
	_face = Transform3D.IDENTITY
	# Uzun yol: tek sıra
	var last: Array[Vector3] = []
	for v in [[-36.6, 0], [-18.2, 1], [0.0, 0], [18.2, 0], [36.6, 1]]:
		var at := Vector3(41.3, 0, v[0])
		_things.pole(at, 0.0, v[1])
		var now: Array[Vector3] = _things.wire_points(at, 0.0)
		if not last.is_empty(): _things.wires(last, now)
		last = now
	for side: float in [-1.0, 1.0]:
		last = []
		for v in [[-30.5, 0], [-16.0, 1], [16.0, 0], [31.0, 1]]: # Üssün sokağı
			var at := Vector3(v[0], 0, side * 51.4)
			_things.pole(at, 90.0, v[1])
			var now: Array[Vector3] = _things.wire_points(at, 90.0)
			if not last.is_empty(): _things.wires(last, now)
			last = now
		# Karşıdan karşıya sarkan teller
		for v in [[33, -31.5, 42, -30.0], [33, -23.0, 42, -25.5], [33, -15.0, 42, -16.0], [15, -32.0, 21, -30.6], [15, -19.0, 21, -20.2], [-42, -44.6, -33, -43.0], [-9, -31.0, 9, -33.0], [-12, -9.6, 12, -12.4]]:
			for i in 2: _things.wire(Vector3(v[0] - 0.05, 3.42 + i * 0.05, side * v[1] + i * 0.3), Vector3(v[2] + 0.05, 3.38, side * v[3]), 0.028 * (v[2] - v[0]) * (1.0 + 0.4 * i))
		for v in [[-43.8, -13.8, 6.8], [-25.2, -14.2, 5.4], [28.2, -11.0, 6.2], [44.0, -11.2, 7.8], [-13.9, -57.2, 7.4], [11.2, -13.9, 5.6], [-8.2, -40.9, 6.4]]: _things.palm(Vector3(v[0], 0, side * v[1]), v[2], int(v[0] * 3.0 + side * 5.0))

func _skin(name: String) -> Material:
	return load(OUT + "yuzey/%s.tres" % name)

func _commit():
	var chunks := {}
	for key: String in _batches: chunks.get_or_add(key.get_slice("|", 0), []).append(key)
	for chunk in chunks:
		var raw := ArrayMesh.new()
		for key: String in chunks[chunk]:
			var b: Array = _batches[key]
			var a := []
			a.resize(Mesh.ARRAY_MAX)
			a[Mesh.ARRAY_VERTEX] = b[0]
			a[Mesh.ARRAY_NORMAL] = b[1]
			a[Mesh.ARRAY_TANGENT] = b[2]
			a[Mesh.ARRAY_TEX_UV] = b[3]
			a[Mesh.ARRAY_COLOR] = b[4]
			a[Mesh.ARRAY_INDEX] = b[5]
			raw.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
			raw.surface_set_material(raw.get_surface_count() - 1, _skin(key.get_slice("|", 1)))
		# İnce eşya ışık haritasına girmez, ışığını sondalardan alır.
		var small: bool = chunk.begins_with("ince_") or chunk.begins_with("acik_") or chunk.begins_with("tel_")
		if not small: raw.lightmap_unwrap(Transform3D.IDENTITY, 0.2)
		var node := MeshInstance3D.new()
		node.mesh = raw
		node.name = "Yuzey_" + chunk
		node.layers = 2
		node.gi_mode = GeometryInstance3D.GI_MODE_DYNAMIC if small else GeometryInstance3D.GI_MODE_STATIC
		if chunk.begins_with("ince_"): node.visibility_range_end = 60.0
		if chunk == "golge": node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
		if chunk.begins_with("tel_"): node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		_city.add_child(node, true)

# ---------------------------------------------------------------- Çarpışma ve kayıt

# Yerel kutu: sol kenarı x, arkası z - depth.
func _wall(x: float, length: float, bottom: float, top: float, z: float, depth: float):
	var node := CollisionShape3D.new()
	node.shape = BoxShape3D.new()
	node.shape.size = Vector3(length, top - bottom, depth)
	node.transform = _face * Transform3D(Basis.IDENTITY, Vector3(x + length * 0.5, (top + bottom) * 0.5, z - depth * 0.5))
	node.name = "Duvar"
	_body.add_child(node, true)

func _save(root: Node, name: String):
	for child in root.get_children(): child.owner = root
	var scene := PackedScene.new()
	scene.pack(root)
	ResourceSaver.save(scene, OUT + name, ResourceSaver.FLAG_COMPRESS)

# Işığın pişeceği sahne (Kaynak/bistro/isik_pisir eklentisi açar).
func _light_scene():
	var root := Node3D.new()
	root.name = "Harita"
	var sun := DirectionalLight3D.new()
	sun.light_color = SUN_COLOR
	sun.light_energy = SUN_ENERGY
	sun.shadow_enabled = true
	var azimuth := deg_to_rad(SUN_AZIMUTH)
	var height := deg_to_rad(SUN_HEIGHT)
	sun.basis = Basis.looking_at(-Vector3(sin(azimuth) * cos(height), sin(height), -cos(azimuth) * cos(height)))
	var panorama := PanoramaSkyMaterial.new()
	panorama.panorama = load("res://Varliklar/gok/gok.hdr")
	panorama.energy_multiplier = SKY_ENERGY
	var world := WorldEnvironment.new()
	world.environment = Environment.new()
	world.environment.background_mode = Environment.BG_SKY
	world.environment.sky = Sky.new()
	world.environment.sky.sky_material = panorama
	world.environment.background_energy_multiplier = FILL
	world.environment.sky_rotation.y = deg_to_rad(SKY_SUN - SUN_AZIMUTH)
	ResourceSaver.save(LightmapGIData.new(), OUT + "isik.lmbake")
	var light := LightmapGI.new()
	light.name = "Isik"
	light.quality = LightmapGI.BAKE_QUALITY_LOW if OS.get_cmdline_user_args().has("hizli") else LightmapGI.BAKE_QUALITY_MEDIUM
	light.bounces = 5
	light.bounce_indirect_energy = BOUNCE
	light.max_texture_size = 4096
	light.light_data = load(OUT + "isik.lmbake")
	var city: Node = load(OUT + "sehir.scn").instantiate(PackedScene.GEN_EDIT_STATE_INSTANCE)
	for node in [city, sun, world, light]:
		root.add_child(node)
		node.owner = root
	for spot in _lamps:
		var lamp := OmniLight3D.new()
		lamp.position = spot
		lamp.light_color = Color("ffe0b4")
		lamp.light_energy = 4.2
		lamp.omni_range = 9.0
		lamp.light_bake_mode = Light3D.BAKE_STATIC
		root.add_child(lamp)
		lamp.owner = root
	for spot in _street_air():
		var probe := LightmapProbe.new()
		probe.position = spot
		light.add_child(probe)
		probe.owner = root
	var scene := PackedScene.new()
	scene.pack(root)
	ResourceSaver.save(scene, "res://isik.tscn")

# Askerleri ve eşyayı aydınlatan sondalar: her açık karenin ortası. Dıştaki sekiz köşe bütün kasabayı sarar.
func _street_air() -> PackedVector3Array:
	var out := PackedVector3Array()
	for x in [-66, 66]: for y in [-1, 34]: for z in [-80, 80]: out.append(Vector3(x, y, z))
	for r in _plan.size():
		for c in _plan[0].length():
			if _open(r, c) == "#": continue
			for height: float in ([0.25, 1.5, 3.0] if _open(r, c) == "," else [0.25, 1.5, 4.0, 9.0]): out.append(_corner(r + 0.5, c + 0.5) + Vector3.UP * (height + maxf(_level(r, c), 0.0 if _level(r, c) == 0.0 else RAISED * 0.5)))
	return out
