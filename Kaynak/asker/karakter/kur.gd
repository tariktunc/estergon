extends SceneTree
# Üretilen karakter ağını oyunun okuduğu dosyaya çevirir; dokuları yerine koyar.
# Kullanım: godot --headless --path <oyun> --script res://Kaynak/asker/karakter/kur.gd -- <çalışma klasörü> <karakter>...
const KLASOR := "res://Varliklar/asker/"
# Ayrıntı düzeyinin izin verdiği hata (metre): ekranda bir gözden küçük kalınca sade ağ gelir.
const UZAKLIK := [0.017, 0.043]


func _init() -> void:
	var a := OS.get_cmdline_user_args()
	for ad in a.slice(1):
		kur(a[0] + "/" + ad + "/cikti/", ad)
	quit()


func kur(yol: String, ad: String) -> void:
	var f := FileAccess.open(yol + ad + ".ham", FileAccess.READ)
	var n := f.get_32()
	f.get_32()
	f.get_32()
	var p := f.get_buffer(n * 12).to_float32_array()
	var nr := f.get_buffer(n * 12).to_float32_array()
	var t := f.get_buffer(n * 8).to_float32_array()
	var j := f.get_buffer(n * 4)
	var w := f.get_buffer(n * 16).to_float32_array()
	var tg := FileAccess.get_file_as_bytes(yol + ad + "_teget.f4").to_float32_array()
	var yer := PackedVector3Array()
	var normal := PackedVector3Array()
	var doku := PackedVector2Array()
	var kemik := PackedInt32Array()
	yer.resize(n)
	normal.resize(n)
	doku.resize(n)
	kemik.resize(n * 4)
	for i in n:
		yer[i] = Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2])
		normal[i] = Vector3(nr[i * 3], nr[i * 3 + 1], nr[i * 3 + 2])
		doku[i] = Vector2(t[i * 2], t[i * 2 + 1])
	for i in n * 4:
		kemik[i] = j[i]
	var dizi := []
	dizi.resize(Mesh.ARRAY_MAX)
	dizi[Mesh.ARRAY_VERTEX] = yer
	dizi[Mesh.ARRAY_NORMAL] = normal
	dizi[Mesh.ARRAY_TANGENT] = tg
	dizi[Mesh.ARRAY_TEX_UV] = doku
	dizi[Mesh.ARRAY_BONES] = kemik
	dizi[Mesh.ARRAY_WEIGHTS] = w
	dizi[Mesh.ARRAY_INDEX] = ucgen(yol + ad + "_f0.i4")
	var ag := ArrayMesh.new()
	ag.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, dizi, [], {UZAKLIK[0]: ucgen(yol + ad + "_f1.i4"), UZAKLIK[1]: ucgen(yol + ad + "_f2.i4")})
	ag.resource_name = ad
	print(ad, ": ", n, " köşe, ", dizi[Mesh.ARRAY_INDEX].size() / 3, " üçgen, kayıt ", ResourceSaver.save(ag, KLASOR + ad + ".res", ResourceSaver.FLAG_COMPRESS))
	for d in ["renk", "normal", "orm"]:
		var hedef: String = KLASOR + ad + "_" + d + ".jpg"
		DirAccess.copy_absolute(yol + ad + "_" + d + ".jpg", ProjectSettings.globalize_path(hedef))
		if not FileAccess.file_exists(hedef + ".import"): # Ayarlar şimdiki askerin dokularıyla aynı
			var ornek := FileAccess.get_file_as_string(KLASOR + ("mavi_renk" if d == "renk" else "asker_" + d) + ".jpg.import")
			FileAccess.open(hedef + ".import", FileAccess.WRITE).store_string("[remap]\n\nimporter=\"texture\"\ntype=\"CompressedTexture2D\"\n\n[deps]\n\nsource_file=\"" + hedef + "\"\n\n" + ornek.substr(ornek.find("[params]")))


# Godot'da ön yüz saat yönündedir.
func ucgen(yol: String) -> PackedInt32Array:
	var b := FileAccess.get_file_as_bytes(yol).to_int32_array()
	for i in range(0, b.size(), 3):
		var k := b[i + 1]
		b[i + 1] = b[i + 2]
		b[i + 2] = k
	return b
