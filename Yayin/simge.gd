# Kurulum dosyasının simgesini ve küçük resimlerini oyunun simgesinden (icon.svg) çizer.
# Yayin/hazirla.py çalıştırır; ilk seçenek yazılacak klasördür. Sitenin simgesini de bu çizer (Kaynak/logo/uret.gd).
extends SceneTree

const SIZES: Array[int] = [16, 20, 24, 32, 40, 48, 64, 128, 256]
const BACK := Color("#0f1f2e") # Simgenin alt kenarının rengi


func _init() -> void:
	var folder := OS.get_cmdline_user_args()[0]
	var done := icon(folder.path_join("simge.ico"), SIZES)
	if done == OK:
		done = _draw(256).save_png(folder.path_join("kose.png"))
	if done == OK:
		done = _side().save_png(folder.path_join("yan.png"))
	quit(done)


## 16 pikselde mazgallar bulanır; orada aynı logonun piksellere oturan sade çizimi kullanılır.
static func _draw(size: int) -> Image:
	var image := Image.new()
	image.load_svg_from_string(FileAccess.get_file_as_string("res://icon.svg" if size > 16 else "res://Kaynak/logo/simge-16.svg"), size / 128.0)
	image.convert(Image.FORMAT_RGBA8)
	return image


## Son sayfanın yanındaki dik resim.
func _side() -> Image:
	var image := Image.create_empty(430, 824, false, Image.FORMAT_RGBA8)
	image.fill(BACK)
	image.blend_rect(_draw(256), Rect2i(0, 0, 256, 256), Vector2i(87, 284))
	return image


## .ico: altı baytlık başlık, her boy için on altı baytlık satır, ardından PNG'ler.
static func icon(path: String, sizes: Array[int]) -> Error:
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		return FileAccess.get_open_error()
	var pictures := sizes.map(func(size: int) -> PackedByteArray: return _draw(size).save_png_to_buffer())
	file.store_16(0)
	file.store_16(1)
	file.store_16(sizes.size())
	var at := 6 + 16 * sizes.size()
	for i in sizes.size():
		file.store_8(sizes[i] % 256) # 256, 0 diye yazılır.
		file.store_8(sizes[i] % 256)
		file.store_16(0)
		file.store_16(1)
		file.store_16(32)
		file.store_32(pictures[i].size())
		file.store_32(at)
		at += pictures[i].size()
	for picture: PackedByteArray in pictures:
		file.store_buffer(picture)
	return OK
