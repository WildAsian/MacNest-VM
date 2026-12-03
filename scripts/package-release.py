"""Build a self-extracting installer using the verified upstream v2.3 payload."""

import hashlib
from pathlib import Path
from datetime import date
import shutil
import struct
import sys
from tempfile import TemporaryFile
from zipfile import ZIP_DEFLATED, ZipFile


RELEASE_SHA256 = "2632780dbf8507028cff85f88605b8b3ab86599bfee6d84e86f0de81420e4eff"
SETUP_SHA256 = "9a3a91cebe7a74ef0a2631d977c554cbc7a7becb08632b95cf8730aa93bfc2c1"
MAGIC = b"MVMSFX23"


def verify(file, expected):
    if hashlib.file_digest(file, "sha256").hexdigest() != expected:
        raise ValueError("Upstream v2.3 SHA-256 does not match")
    file.seek(0)


def update_engine(base_path, base_sha256, dist, engine_bin, reims_ctl, build_name, reims_revision, output):
    """Replace the engine in a verified local installer and keep its old build available."""
    if (not build_name or not build_name[0].isalnum()
            or any(char not in "-_.0123456789abcdefghijklmnopqrstuvwxyz" for char in build_name)):
        raise ValueError("Invalid engine build name")
    if output.resolve() == base_path.resolve():
        raise ValueError("Use a separate output for the updated installer")
    if len(reims_revision) != 40 or any(char not in "0123456789abcdef" for char in reims_revision):
        raise ValueError("Expected the full Reims source commit")
    qemu = engine_bin / "qemu-system-x86_64.exe"
    helper = engine_bin / "reims-vgpu-compile.exe"
    app = dist / "MacVMStudio.exe"
    root = Path(__file__).resolve().parent.parent
    prefix = "engine-bundle/qemu/"
    temp = output.with_suffix(".tmp")

    with qemu.open("rb") as file:
        qemu_sha256 = hashlib.file_digest(file, "sha256").hexdigest().upper()
    manifest_path = dist / "engine-manifest.txt"
    manifest = dict(line.split("=", 1) for line in manifest_path.read_text(encoding="utf-8-sig").splitlines() if "=" in line)
    manifest["QEMU_BUILD"] = build_name
    manifest["BUILD_DATE"] = date.today().isoformat()
    manifest["QEMU_SHA256"] = qemu_sha256
    manifest["REIMS_SOURCE"] = reims_revision
    previous_engine_patches = {"blender-f32-metal2vulkan", "hidpi-retina-modes", "mouse-capture-fix", "vulkan-swapchain-smooth"}
    app_patches = [name for name in manifest["PATCHES"].split(",") if name not in previous_engine_patches]
    manifest["PATCHES"] = ",".join((*app_patches, "radeon-dedicated-images", "metal2vulkan-physical-buffer-address-carry"))
    manifest_text = "".join(f"{key}={value}\n" for key, value in manifest.items())
    replacements = {
        "app/MacVMStudio.exe": app,
        "app/src/MacVMStudio.cs": root / "src" / "MacVMStudio.cs",
        "app/uninstall.ps1": dist / "uninstall.ps1",
        "engine-bundle/reims-ctl.exe": reims_ctl,
        "bin/qemu-system-x86_64.exe": qemu,
        "bin/reims-vgpu-compile.exe": helper,
    }
    try:
        with base_path.open("rb") as source, TemporaryFile() as payload:
            verify(source, base_sha256.lower())
            source.seek(-16, 2)
            end = source.tell()
            offset, magic = struct.unpack("<Q8s", source.read(16))
            if magic != MAGIC or not 0 < offset < end:
                raise ValueError("Invalid base installer payload")
            source.seek(0)
            with ZipFile(source) as original, ZipFile(payload, "w", ZIP_DEFLATED, compresslevel=3) as updated:
                builds = {name[len(prefix):].split("/", 1)[0] for name in original.namelist() if name.startswith(prefix) and not name.endswith("/")}
                if len(builds) != 1:
                    raise ValueError("Expected one engine build in the base installer")
                old_prefix = prefix + builds.pop() + "/"
                new_prefix = prefix + build_name + "/"
                replaced = set()
                for item in original.infolist():
                    if item.is_dir():
                        continue
                    name = item.filename
                    key = name
                    if name.startswith(old_prefix):
                        key = name[len(old_prefix):]
                        name = new_prefix + key
                    # The Windows executable resolves its data relative to bin/../share/qemu.
                    if key.startswith("share/"):
                        data = key.removeprefix("share/")
                        if "/" not in data or data.split("/", 1)[0] in {"dtb", "firmware", "keymaps"}:
                            key = "share/qemu/" + data
                            name = new_prefix + key
                    if name == "app/engine-manifest.txt":
                        updated.writestr(name, manifest_text)
                        replaced.add(key)
                    elif name == "engine-bundle/COMMIT.txt":
                        updated.writestr(name, reims_revision + "+macvm-radeon\n")
                    elif key in replacements:
                        updated.write(replacements[key], name)
                        replaced.add(key)
                    else:
                        with original.open(item) as entry, updated.open(name, "w") as target:
                            shutil.copyfileobj(entry, target)
                for rom in ("efi-virtio.rom", "kvmvapic.bin"):
                    if new_prefix + "share/qemu/" + rom not in updated.namelist():
                        raise ValueError(f"Missing QEMU firmware {rom}")
                for required in ("app/MacVMStudio.exe", "app/engine-manifest.txt", "engine-bundle/reims-ctl.exe",
                                 "bin/qemu-system-x86_64.exe", "bin/reims-vgpu-compile.exe"):
                    if required not in replaced:
                        raise ValueError(f"Missing installer entry {required}")
            payload.seek(0)
            with temp.open("wb") as executable, (dist / "SetupStub.exe").open("rb") as stub:
                shutil.copyfileobj(stub, executable)
                offset = executable.tell()
                shutil.copyfileobj(payload, executable)
                executable.write(struct.pack("<Q8s", offset, MAGIC))
        temp.replace(output)
    finally:
        if temp.exists():
            temp.unlink()
    print(output)


def package(release_path, dist):
    root = Path(__file__).resolve().parent.parent
    output = dist / "MacVMStudio-Glass-Setup.exe"
    temporary_output = output.with_suffix(".tmp")
    replacements = {f"app/{name}": dist / name for name in (
        "MacVMStudio.exe", "MacVMDrop.exe", "engine-manifest.txt", "macvm.ps1",
        "MacVM.cmd", "Uninstall.cmd", "uninstall.ps1",
    )}
    for folder in ("guest", "src"):
        for source in (root / folder).iterdir():
            if source.is_file():
                replacements[f"app/{folder}/{source.name}"] = source
    tools_iso = dist / "macvm-tools-clipboard.iso"
    if tools_iso.exists():
        replacements["app/macvm-tools-clipboard.iso"] = tools_iso

    try:
        with release_path.open("rb") as release, TemporaryFile() as setup, TemporaryFile() as payload:
            verify(release, RELEASE_SHA256)
            with ZipFile(release) as archive, archive.open("MacVMStudio by HauTranVN Setup.exe") as installer:
                shutil.copyfileobj(installer, setup)
            setup.seek(0)
            verify(setup, SETUP_SHA256)
            setup.seek(-16, 2)
            payload_end = setup.tell()
            offset, magic = struct.unpack("<Q8s", setup.read(16))
            if magic != MAGIC or not 0 < offset < payload_end:
                raise ValueError("Invalid upstream installer payload")
            setup.seek(offset)
            remaining = payload_end - offset
            while remaining:
                chunk = setup.read(min(remaining, 1024 * 1024))
                if not chunk:
                    raise ValueError("Truncated upstream installer payload")
                payload.write(chunk)
                remaining -= len(chunk)

            with TemporaryFile() as rebuilt_payload:
                with ZipFile(payload) as original, ZipFile(rebuilt_payload, "w", ZIP_DEFLATED, compresslevel=3) as rebuilt:
                    for entry in original.infolist():
                        if entry.is_dir() or entry.filename in replacements or entry.filename == "app/macvm-studio.cfg":
                            continue
                        with original.open(entry) as source, rebuilt.open(entry.filename, "w") as target:
                            shutil.copyfileobj(source, target)
                    for name, source in replacements.items():
                        rebuilt.write(source, name)
                rebuilt_payload.seek(0)
                with temporary_output.open("wb") as executable, (dist / "SetupStub.exe").open("rb") as stub:
                    shutil.copyfileobj(stub, executable)
                    new_offset = executable.tell()
                    shutil.copyfileobj(rebuilt_payload, executable)
                    executable.write(struct.pack("<Q8s", new_offset, MAGIC))
        temporary_output.replace(output)
    finally:
        if temporary_output.exists():
            temporary_output.unlink()
    print(output)


if __name__ == "__main__":
    if sys.argv[1:2] == ["--update-engine"]:
        if len(sys.argv) != 10:
            raise SystemExit("usage: package-release.py --update-engine BASE_SETUP SHA256 DIST ENGINE_BIN REIMS_CTL BUILD_NAME REIMS_REVISION OUTPUT")
        _, _, base, digest, dist, engine, control, build, revision, output = sys.argv
        update_engine(Path(base), digest, Path(dist), Path(engine), Path(control), build, revision, Path(output))
    else:
        package(Path(sys.argv[1]), Path(sys.argv[2]))
