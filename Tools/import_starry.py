"""Import licensed V0.52 artwork before opening Unity, without replacing existing files."""
import hashlib
import sys
from pathlib import Path
from zipfile import ZipFile

root = Path(__file__).resolve().parents[1]
manifest = root / "Tools/art-v052.sha256"
target = root / "Assets/Resources/LocalArt"


def collect(source, names):
    if (source / "Shop.png").is_file():
        return {name: (source / name).read_bytes() for name in names}
    data = {}
    with ZipFile(source / "Gui_Starry_Night_PNG_Ver.zip") as archive:
        for name in names - {"Shop.png", "Rail.png"}:
            prefix = "png/button/" if name.startswith("choice_") else "png/"
            data[name] = archive.read(prefix + name)
    with ZipFile(source / "Anime_VN_Backgrounds_FREE_Sample_Pack.zip") as archive:
        for number, name in [(1000229659, "Shop.png"), (1000229662, "Rail.png")]:
            entry, = [n for n in archive.namelist() if n.endswith(f"/{number}-upscaled.png")]
            data[name] = archive.read(entry)
    return data


def install(source, destination):
    expected = {}
    for line in manifest.read_text(encoding="utf-8").splitlines():
        digest, path = line.split("  ", 1)
        if path.startswith("LocalArt/"):
            expected[Path(path).name] = digest
    if len(expected) != 8:
        raise ValueError("Expected eight LocalArt files")
    data = collect(source, set(expected))
    for name, blob in data.items():
        if hashlib.sha256(blob).hexdigest() != expected[name]:
            raise ValueError(f"V0.52 source mismatch: {name}")
        out = destination / name
        if out.exists() and out.read_bytes() != blob:
            raise FileExistsError(f"Preserving different local file: {out}")
    destination.mkdir(parents=True, exist_ok=True)
    for name, blob in data.items():
        out = destination / name
        if not out.exists():
            with out.open("xb") as stream:
                stream.write(blob)
    print(f"Verified all {len(data)} LocalArt files in {destination}")


if __name__ == "__main__":
    install(Path(sys.argv[1]) if len(sys.argv) > 1 else root.parent, target)
