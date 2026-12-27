extends SceneTree
# Dosyası tek başına dağıtılamayan karakterin ağını ve üç dokusunu oyunun okuduğu tek dosyaya (<ad>.ehr) koyar, düz hâllerini siler.
# Önce kur.gd çalışmış ve dokular içe aktarılmış olmalı. Okuyan: Kod/SealedModel.cs
# Kullanım: godot --headless --path <oyun> --script res://Kaynak/asker/karakter/kapat.gd -- <karakter>...
const KLASOR := "res://Varliklar/asker/"


func _init() -> void:
	for ad in OS.get_cmdline_user_args():
		kapat(ad)
	quit()


func kapat(ad: String) -> void:
	var parca := [(load(KLASOR + ad + ".res") as ArrayMesh).get("_surfaces")]
	for d in ["renk", "normal", "orm"]:
		var r: Image = (load(KLASOR + ad + "_" + d + ".jpg") as Texture2D).get_image()
		assert(r.is_compressed() and r.has_mipmaps())
		parca.append([r.get_width(), r.get_height(), r.get_format(), r.get_data()])
	var duz := var_to_bytes(parca)
	var veri := duz.compress(FileAccess.COMPRESSION_GZIP)
	var ek := 16 - veri.size() % 16
	for i in ek:
		veri.append(ek)
	var anahtar := ("ESTERGON " + ad).sha256_buffer()
	var aes := AESContext.new()
	aes.start(AESContext.MODE_CBC_ENCRYPT, anahtar, anahtar.slice(0, 16))
	var f := FileAccess.open(KLASOR + ad + ".ehr", FileAccess.WRITE)
	f.store_buffer("EHR2".to_ascii_buffer())
	f.store_buffer(aes.update(veri))
	f.close()
	print(ad, ": ", duz.size() / 1024, " KB, dosyada ", FileAccess.get_file_as_bytes(KLASOR + ad + ".ehr").size() / 1024, " KB")
	for son in [".res", "_renk.jpg", "_normal.jpg", "_orm.jpg"]:
		for uzanti in ["", ".import"]:
			if FileAccess.file_exists(KLASOR + ad + son + uzanti):
				DirAccess.remove_absolute(ProjectSettings.globalize_path(KLASOR + ad + son + uzanti))
