extends SceneTree
## Logoların oyunda ve sitede kullanılan resimlerini kaynaklarından çizer: Varliklar/ekran/logo_*.webp ve docs/ altındaki simgeler.
##   godot --headless --path . --script res://Kaynak/logo/uret.gd
## Sonra --import gerekir. Kaynakların ne olduğu OKU.md içinde yazar.

const Simge := preload("res://Yayin/simge.gd")
const HERE := "res://Kaynak/logo/"
const SCREEN := "res://Varliklar/ekran/logo_%s.webp"


func _init() -> void:
	_save(_draw("yatay.svg", 4.0), "estergon")
	_save(_draw("blakfy-studio-beyaz.svg", 1.5), "blakfy_studio")
	_save(Image.load_from_file(ProjectSettings.globalize_path(HERE + "blakfy-beyaz.png")), "blakfy")
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://icon.svg"), ProjectSettings.globalize_path("res://docs/favicon.svg"))
	Simge.icon("res://docs/favicon.ico", [16, 32, 48])
	_square(180).save_png("res://docs/simge-180.png")
	quit()


func _draw(file: String, scale: float) -> Image:
	var image := Image.new()
	image.load_svg_from_string(FileAccess.get_file_as_string(HERE + file), scale)
	return image


## Boş kenarlar kırpılır, resme başka bir şey yapılmaz.
func _save(image: Image, name: String) -> void:
	image.convert(Image.FORMAT_RGBA8)
	image = image.get_region(image.get_used_rect())
	image.save_webp(SCREEN % name, false)
	print("logo_%s: %s" % [name, image.get_size()])


## iOS köşeleri kendisi yuvarlar, saydam yeri de siyaha boyar: zemin köşelere kadar dolu çizilir.
func _square(size: int) -> Image:
	var image := Image.new()
	image.load_svg_from_string(FileAccess.get_file_as_string("res://icon.svg").replace(' rx="28"', ""), size / 128.0)
	image.convert(Image.FORMAT_RGB8)
	return image
