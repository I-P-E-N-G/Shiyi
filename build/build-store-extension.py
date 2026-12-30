import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile


def build_store_extension(dist):
    # Keep the public key in the offline package so unpacked installs retain their ID.
    offline = dist / "Shiyi-BrowserExtension.zip"
    store = dist / "Shiyi-ChromeWebStore.zip"
    with ZipFile(offline) as source:
        manifest = json.loads(source.read("manifest.json"))
        if not manifest.pop("key", None):
            raise ValueError("The offline extension must contain its public key.")
        with ZipFile(store, "w", ZIP_DEFLATED) as target:
            for entry in source.infolist():
                name = entry.filename.replace("\\", "/")
                if name == "manifest.json":
                    target.writestr(name, json.dumps(manifest, ensure_ascii=False, indent=2) + "\n")
                else:
                    target.writestr(name, source.read(entry))
    return store


if __name__ == "__main__":
    print(build_store_extension(Path(__file__).resolve().parents[1] / "dist"))
