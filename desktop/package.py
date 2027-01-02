"""Build and exercise a native distribution on a clean CI runner."""
import os
from pathlib import Path
import platform
import plistlib
import shutil
import subprocess
import sys
import tarfile
from importlib import metadata

from PIL import Image
from core import VERSION

ROOT = Path(__file__).resolve().parents[1]
os.chdir(ROOT)
mac = sys.platform == "darwin"
arch = {"aarch64": "arm64", "arm64": "arm64", "x86_64": "x64"}[platform.machine()]
target = ("macOS-" if mac else "Linux-") + arch
if os.getenv("TARGET", target) != target:
    raise SystemExit("Unexpected architecture")
assert f'Value="{VERSION}"' in (ROOT / "src/AssemblyInfo.cs").read_text()
assets = ROOT / "build/assets"
assets.mkdir(parents=True, exist_ok=True)
for pattern in ["spritesheet.png", "type?.png", "*.wav", "frame0.png"]:
    for file in Path("assets").glob(pattern):
        shutil.copy2(file, assets)
shutil.copy2("desktop/README.md", assets)
notices = assets / "licenses"
for name in ("PySide6-Essentials", "shiboken6", "pyinstaller"):
    dist = metadata.distribution(name)
    for file in dist.files:
        if any(token in str(file).lower() for token in ("license", "copying", "notice")):
            path = notices / name / str(file).replace("../", "")
            path.parent.mkdir(exist_ok=True, parents=True)
            shutil.copy2(dist.locate_file(file), path)
shutil.copy2(Path(sys.base_prefix) / "lib/python3.12/LICENSE.txt", assets / "Python-LICENSE.txt")
args = [sys.executable, "-m", "PyInstaller", "--clean", "--noconfirm", "--windowed",
        "--onedir", "--name", "Roxy", "--add-data", f"{assets}:assets",
        "--log-level", "WARN", "--exclude-module", "PIL", "--specpath", "build"]
if mac:
    icon = Image.open(assets / "frame0.png").convert("RGBA")
    canvas = Image.new("RGBA", (1024, 1024))
    icon = icon.resize((924, 1000), Image.Resampling.LANCZOS)
    canvas.paste(icon, (50, 12))
    canvas.save("build/Roxy.icns")
    args += ["--icon", str(ROOT / "build/Roxy.icns"),
             "--osx-bundle-identifier", "io.github.anirudhvemula.roxy"]
subprocess.run(args + [str(ROOT / "desktop/roxy.py")], check=True)
out = ROOT / "release"
out.mkdir(exist_ok=True)
if mac:
    bundle = ROOT / "dist/Roxy.app"
    info = bundle / "Contents/Info.plist"
    data = plistlib.loads(info.read_bytes())
    data.update(LSUIElement=True, CFBundleShortVersionString=VERSION, CFBundleVersion=VERSION)
    info.write_bytes(plistlib.dumps(data))
    subprocess.run(["codesign", "--force", "--sign", "-", bundle], check=True)
    subprocess.run(["codesign", "--verify", "--deep", "--strict", bundle], check=True)
    exe = bundle / "Contents/MacOS/Roxy"
else:
    bundle = ROOT / "dist/Roxy"
    exe = bundle / "Roxy"
    shutil.copy2("desktop/README.md", bundle / "README.md")
subprocess.run(["file", exe], check=True)
subprocess.run([exe, "--self-test"], check=True, timeout=60, cwd=out)
if mac:
    stage = ROOT / "build/dmg"
    stage.mkdir(exist_ok=True)
    shutil.copytree(bundle, stage / "Roxy.app", symlinks=True)
    (stage / "Applications").symlink_to("/Applications")
    shutil.copy2("desktop/README.md", stage / "README.md")
    image = out / f"Roxy-{target}.dmg"
    subprocess.run(["hdiutil", "create", "-volname", "Codex Roxy", "-srcfolder", stage,
                    "-ov", "-format", "UDZO", image], check=True)
    subprocess.run(["hdiutil", "verify", image], check=True)
else:
    with tarfile.open(out / f"Roxy-{target}.tar.gz", "w:gz") as archive:
        archive.add(bundle, arcname="Roxy")
