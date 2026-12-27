"""Askerlerin modelini, dokularını ve hareket paketlerini baştan üretir.

    python -X utf8 Kaynak/asker/uret.py <çalışma klasörü> <Godot'nun komut satırı programı>

Önce çalışma klasörüne konacaklar (kaynakları Lisanslar.txt'te):
    indirilen/model/soldier.glb, soldier-rigged.glb          Grab3D "Soldier"
    dok/fbx/HumanM_*.fbx, Human_AssaultRifle.fbx, ...         Kevin Iglesias "Human Soldier Animations FREE"
                                                             (dosya adlarındaki @, [ ve ] yerine _ yazılır)
    dok/fbx/UAL1_Standard.glb, UAL1_Standard_RM.glb           Quaternius "Universal Animation Library"
Ham indirmeler ve hareket.ehr açık depoya konmaz.
Koyuluk tek sayıdır: boya.py içindeki KOYULUK (0 parlak, 1 koyu).
Gerekenler: numpy, opencv-python-headless, .NET SDK.
"""
import os, shutil, subprocess, sys

here = os.path.dirname(os.path.abspath(__file__))
root = os.path.dirname(os.path.dirname(here))
work, godot = os.path.abspath(sys.argv[1]).replace("\\", "/"), sys.argv[2]


def run(*command):
    print(">", os.path.basename(command[-1] if command[0] == "dotnet" else command[1]), *command[2:3], flush=True)
    subprocess.run(command, check=True)


def script(name, *rest):
    run(sys.executable, "-X", "utf8", "-I", f"{here}/{name}.py", work, *rest)


shutil.copytree(here + "/arac", work + "/arac", dirs_exist_ok=True)
run("dotnet", "build", "-c", "Release", "-v", "q", "--nologo", "-o", work + "/arac/cikti", work + "/arac/arac.csproj")
tool = work + "/arac/cikti/arac.exe"
script("cikar")
script("ham")
for step in (["sade", work, "15500"], ["uv", work], ["pisir", work, "2048"]):
    run(tool, *step)
shutil.copy(here + "/oku.gd", work + "/dok/oku.gd")
with open(work + "/dok/project.godot", "w", encoding="utf-8") as f:
    f.write('config_version=5\n[application]\nconfig/name="dok"\n')
run(godot, "--headless", "--path", work + "/dok", "--import")
run(godot, "--headless", "--path", work + "/dok", "--script", "res://oku.gd")
script("boya", "boya")
script("paket")
script("glbyaz", root)
