"""Run before opening Unity. Pass the directory containing the two original archives."""
from pathlib import Path
from zipfile import ZipFile
import sys

root = Path(__file__).resolve().parents[1]
source = Path(sys.argv[1]) if len(sys.argv) > 1 else root.parent
target = root / "Assets/Resources/LocalArt"
target.mkdir(parents=True, exist_ok=True)

with ZipFile(source / "Gui_Starry_Night_PNG_Ver.zip") as archive:
    for name in ("main_menu", "textbox", "namebox", "line_divider",
                 "button/choice_idle_background", "button/choice_hover_background"):
        (target / (Path(name).name + ".png")).write_bytes(archive.read("png/" + name + ".png"))

with ZipFile(source / "Anime_VN_Backgrounds_FREE_Sample_Pack.zip") as archive:
    for number, name in [(1000229659, "Shop"), (1000229662, "Rail")]:
        entry = next(n for n in archive.namelist() if n.endswith(f"/{number}-upscaled.png"))
        (target / (name + ".png")).write_bytes(archive.read(entry))
