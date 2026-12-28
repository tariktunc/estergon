extends SceneTree
# Oyundaki karakter ağını (Varliklar/asker/<ad>.res) robot.py'nin okuduğu dosyalara döker; düzeni kur.gd'nin okuduğununkidir.
# Kullanım: godot --headless --path <oyun> --script res://Kaynak/asker/karakter/dok.gd -- <klasör> <karakter>...


func _init() -> void:
	var a := OS.get_cmdline_user_args()
	for ad in a.slice(1):
		dok(a[0] + "/" + ad, load("res://Varliklar/asker/" + ad + ".res") as ArrayMesh)
	quit()


func dok(yol: String, ag: ArrayMesh) -> void:
	var d := ag.surface_get_arrays(0)
	var n: int = d[Mesh.ARRAY_VERTEX].size()
	var ucgen: PackedInt32Array = d[Mesh.ARRAY_INDEX]
	var f := FileAccess.open(yol + ".ham", FileAccess.WRITE)
	f.store_32(n)
	f.store_32(ucgen.size() / 3)
	f.store_32(1)
	f.store_buffer((d[Mesh.ARRAY_VERTEX] as PackedVector3Array).to_byte_array())
	f.store_buffer((d[Mesh.ARRAY_NORMAL] as PackedVector3Array).to_byte_array())
	f.store_buffer((d[Mesh.ARRAY_TEX_UV] as PackedVector2Array).to_byte_array())
	f.store_buffer(PackedByteArray(Array(d[Mesh.ARRAY_BONES])))
	f.store_buffer((d[Mesh.ARRAY_WEIGHTS] as PackedFloat32Array).to_byte_array())
	f.store_buffer(cevir(ucgen))
	FileAccess.open(yol + "_teget.f4", FileAccess.WRITE).store_buffer((d[Mesh.ARRAY_TANGENT] as PackedFloat32Array).to_byte_array())
	FileAccess.open(yol + "_f0.i4", FileAccess.WRITE).store_buffer(cevir(ucgen))
	var uzak: Array = ag.get("_surfaces")[0]["lods"]
	for i in range(1, uzak.size(), 2):
		var b: PackedByteArray = uzak[i]
		var u := PackedInt32Array()
		if n <= 65536:
			for k in range(0, b.size(), 2):
				u.append(b.decode_u16(k))
		else:
			u = b.to_int32_array()
		FileAccess.open(yol + "_f%d.i4" % [(i + 1) / 2], FileAccess.WRITE).store_buffer(cevir(u))
	print(ad_(yol), ": ", n, " köşe, ", ucgen.size() / 3, " üçgen, uzak düzey ", uzak.size() / 2)


func ad_(yol: String) -> String:
	return yol.get_file()


# Godot'da ön yüz saat yönündedir; dosyalarda tersi yazılır. Dizi başvuruyla gelir: kopyası çevrilir, yoksa ikinci yazış yüzleri ters bırakır.
func cevir(kaynak: PackedInt32Array) -> PackedByteArray:
	var u := kaynak.duplicate()
	for i in range(0, u.size(), 3):
		var k := u[i + 1]
		u[i + 1] = u[i + 2]
		u[i + 2] = k
	return u.to_byte_array()
