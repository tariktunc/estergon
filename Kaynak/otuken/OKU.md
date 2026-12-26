# ÖTÜKEN haritasının kaynağı

Harita, `plan.py` içindeki kareli plandan kurulur. Oyunun içindeki hazır hâli `Varliklar/otuken/` klasöründedir; yalnız haritayı değiştirecek olan bu adımlara ihtiyaç duyar.

Duvar parçaları (`ham/*.glb`) Fab'daki "Historic Pakistan Street" koleksiyonundandır ve tek başına dağıtılamadığı için burada yoktur. Fab hesabıyla ücretsiz indirilir.

Ayrı, boş bir Godot 4.8 projesinde:

1. `ham/` klasörüne duvar parçalarını, `Varliklar/otuken/doku/` klasörüne `doku.py`, `resim.py` ve `resim_esya.py` çıktılarını koy. Direk ve klimayı `model_esya.py` hazırlar.
2. `python plan.py` ile `plan.txt` dosyasını yaz. Betikleri ve `plan.txt` dosyasını projenin köküne kopyala.
3. `godot --headless --import`, ardından sırayla `-s res://yuzey.gd`, `-s res://yuzey_esya.gd` ve `-s res://kur.gd` çalıştır. `kur.gd -- hizli` ışığı düşük kalitede hazırlar.
4. `isik_pisir` klasörünü `addons/` içine koyup eklentiyi aç, sonra `godot --editor res://isik.tscn` çalıştır; ışık kendiliğinden pişer (birkaç dakika) ve düzenleyici kapanır. Bittiğinde `isik.lmbake` birkaç yüz bayttan büyük olmalı.
5. `Varliklar/otuken` klasörünü oyunun klasörüne kopyala ve oyunda `--import` çalıştır.

Malzemeleri (`malzeme/*.tres`) silersen aynı adlı `ag/*.res` dosyalarını da sil; yoksa parçalar eksik kurulur.

Siperler, bölgeler ve doğuş yerleri burada değil, `Kod/TownMap.cs` içindedir; plan değişince orası da değişmelidir.
