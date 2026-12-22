"""Reproduce the installer's graphics manifest with Python 3.8+.

Usage: python tools/graphics_manifest.py <directory containing the three original downloads>
Use --check to compare with the committed manifest instead of regenerating it.
This tool does not launch, install or redistribute any vendor package.
"""
import argparse
import hashlib
import io
from pathlib import Path
import zipfile


ASSETS = Path(__file__).resolve().parents[1] / "assets"
IM_PREFIX = "iMMERSE-f57d3afa1ebe5d1fd6152d4f6fb9a2e75bd1d1cb/"


def pinned(file, length, sha256):
    if file.stat().st_size != length:
        raise ValueError(f"{file.name}: unexpected file size")
    data = file.read_bytes()
    if len(data) != length or hashlib.sha256(data).hexdigest() != sha256:
        raise ValueError(f"{file.name}: SHA-256 mismatch")
    return data


def collect(folder):
    entries = {}

    def add(name, data):
        relative = name.replace("/", "\\")
        if relative.lower() in entries:
            raise ValueError(f"duplicate target {name}")
        digest = hashlib.sha256(data).hexdigest().upper()
        entries[relative.lower()] = f"{digest}\t{relative}\n"

    # https://github.com/Capt-Hunter/HSF/releases/download/v0.13/HSF-0.13.zip
    hsf = pinned(folder / "HSF-0.13.zip", 20959771,
                 "16a26a0d9eca20694b22618125ef9f7f97a1f3fc1ae9331c5c733d3834349243")
    with zipfile.ZipFile(io.BytesIO(hsf)) as archive:
        for item in archive.infolist():
            if not item.is_dir() and item.filename != "hsf.addon32":
                add(item.filename, archive.read(item))

    # https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe
    setup = pinned(folder / "ReShade_Setup_6.8.0_Addon.exe", 4318424,
                   "afe4c8f13048306307983b8b3d41d5bf00a86820440b0e57dea10950e1176445")
    with zipfile.ZipFile(io.BytesIO(setup[153088:])) as archive:
        add("dxgi.dll", archive.read("ReShade64.dll"))
    # https://raw.githubusercontent.com/crosire/reshade/v6.8.0/LICENSE.md
    add("licenses/ReShade-LICENSE.md", pinned(ASSETS / "ReShade-LICENSE.md", 1481,
        "237ded5b8344f820113efab1e65e91e1f159d9202c5b4856606a0590d3ffdab0"))

    # https://codeload.github.com/martymcmodding/iMMERSE/zip/f57d3afa1ebe5d1fd6152d4f6fb9a2e75bd1d1cb
    launchpad = pinned(folder / "iMMERSE.zip", 1075075,
                       "f9b0c851c4f184743561aa90d1ce503260cf1e7b5c0e8c34ad5cdcee3c151a6a")
    with zipfile.ZipFile(io.BytesIO(launchpad)) as archive:
        for item in archive.infolist():
            if not item.filename.startswith(IM_PREFIX):
                raise ValueError("unexpected iMMERSE revision")
            name = item.filename[len(IM_PREFIX):]
            if name == "LICENSE":
                add("licenses/iMMERSE-LICENSE.txt", archive.read(item))
            elif (name == "Shaders/MartysMods_LAUNCHPAD.fx"
                  or (name.startswith("Shaders/MartysMods/") and name.endswith(".fxh"))
                  or name in ("Textures/iMMERSE_bluenoise_opt.png", "Textures/iMMERSE_bluenoise_temporal.png")):
                add("reshade-shaders/" + name, archive.read(item))
    if len(entries) != 53:
        raise ValueError("unexpected graphics manifest size")
    return "".join(entries[key] for key in sorted(entries)).encode("utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    result = collect(args.folder)
    manifest = ASSETS / "graphics.tsv"
    if args.check:
        if manifest.read_bytes() != result:
            raise SystemExit("graphics.tsv mismatch")
    else:
        manifest.write_bytes(result)
    print("Verified 53 Win64 graphics files")


if __name__ == "__main__":
    main()
