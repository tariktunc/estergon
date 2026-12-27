@tool
extends EditorExportPlugin
## Estergon.app imzalandıktan sonra içine dosya konursa imza bozulur ve macOS "hasarlı" der.
## Bu yüzden yan dosyalar imzadan önce, dışa aktarma sırasında eklenir.

## Buradaki her dosya (epic.cfg, varlik_*.pck, Lisanslar.txt) Estergon.app/Contents/Resources içine girer.
const SIDE_FILES := "res://Dagitim/mac-ek"
const HERE := "res://addons/mac-paketi"
const EPIC := "res://addons/epic-online-services-godot/bin/macos/libeosg.macos.template_release.framework/libEOSSDK-Mac-Shipping.dylib"


func _get_name() -> String:
	return "Mac paketi"


func _export_begin(features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	if not features.has("macos"):
		return
	if not _sign_adhoc(EPIC):
		get_export_platform().add_message(EditorExportPlatform.EXPORT_MESSAGE_ERROR, _get_name(), "Epic kitapliginin imzasi cevrilemedi, paketin imzasi bozuk olur: %s" % EPIC)
	for language: String in ["tr", "en"]:
		add_shared_object("%s/%s.lproj/InfoPlist.strings" % [HERE, language], [], "Contents/Resources/%s.lproj" % language)
	if DirAccess.dir_exists_absolute(SIDE_FILES):
		for file: String in DirAccess.get_files_at(SIDE_FILES):
			add_shared_object(SIDE_FILES.path_join(file), [], "Contents/Resources")
	else:
		push_warning("%s yok: Mac paketine epic.cfg ve varlik paketleri konmadi." % SIDE_FILES)


## Epic'in kitaplığı Apple sertifikasıyla imzalıdır. Godot'nun kendi imzalayıcısı bu imzanın koşulunu paketin mührüne bozuk
## yazar; macOS "hasarlı" der, oyunun dosya doğrulaması da paketi bozuk bulur. Bu yüzden imza dışa aktarmadan önce sertifikasız
## (ad hoc) olana çevrilir. Kod özetleri aynı kalır: yalnız işaretler, koşul ve sertifika değişir. Mac gerekmez.
func _sign_adhoc(path: String) -> bool:
	var file := FileAccess.open(path, FileAccess.READ_WRITE)
	if file == null:
		return false
	file.big_endian = true
	if file.get_32() != 0xcafebabe: # Apple ve Intel işlemci için iki parça
		return false
	var parts: Array[int] = []
	for i in file.get_32():
		file.seek(8 + 20 * i + 8)
		parts.append(file.get_32())
	return not parts.is_empty() and parts.all(func(part: int) -> bool: return _sign_part(file, part))


func _sign_part(file: FileAccess, part: int) -> bool:
	# İmzanın yeri: LC_CODE_SIGNATURE (0x1d) komutu. Mach-O başlığı küçük, imza büyük uçludur.
	file.big_endian = false
	file.seek(part)
	if file.get_32() != 0xfeedfacf:
		return false
	file.seek(part + 16)
	var commands := file.get_32()
	var at := part + 32
	var start := 0
	for i in commands:
		file.seek(at)
		var command := file.get_32()
		var size := file.get_32()
		if command == 0x1d:
			start = part + file.get_32()
		at += size
	file.big_endian = true
	file.seek(start)
	if start == 0 or file.get_32() != 0xfade0cc0:
		return false
	# Beklenen düzen: kod özetleri, koşul, sertifika
	file.seek(start + 8)
	if file.get_32() != 3:
		return false
	var blobs := {}
	for i in 3:
		var slot := file.get_32()
		blobs[slot] = start + file.get_32()
	if not blobs.has_all([0, 2, 0x10000]):
		return false
	var code: int = blobs[0]
	var rule: int = blobs[2]
	var certificate: int = blobs[0x10000]
	file.seek(certificate + 4)
	var old := file.get_32()
	if old == 8: # Daha önce çevrilmiş
		return true
	file.seek(code + 12)
	var flags := file.get_32()
	var hashes := file.get_32()
	file.seek(code + 36)
	if file.get_8() != 32 or file.get_8() != 2: # SHA-256
		return false

	var empty := PackedByteArray([0xfa, 0xde, 0x0c, 0x01, 0, 0, 0, 12, 0, 0, 0, 0])
	var context := HashingContext.new()
	context.start(HashingContext.HASH_SHA256)
	context.update(empty)
	file.seek(code + 12)
	file.store_32(flags | 0x2) # Sertifikasız
	file.seek(code + 48)
	file.store_32(0) # Epic'in takım numarası
	file.seek(code + hashes - 2 * 32)
	file.store_buffer(context.finish())
	file.seek(rule)
	file.store_buffer(empty)
	file.seek(certificate + 8)
	var blank := PackedByteArray()
	blank.resize(old - 8)
	file.store_buffer(blank)
	file.seek(start + 4)
	file.store_32(certificate + 8 - start)
	file.seek(certificate + 4)
	file.store_32(8)
	return file.get_error() == OK
