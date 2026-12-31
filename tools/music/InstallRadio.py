"""Install the local Side Roads and optional Night Service mission recordings."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[2]
MUSIC = ROOT / "assets/music"
DEST = MUSIC / "GrindRadio"
LONGPLAY = ROOT / "docs/music/PressureLockLongplay/Installation.json"
LONGPLAY_HASH = "1309917bc9b7f722b57a9c061effd3160104c2a0af8debff7d5d578058d8940b"
NIGHT_MIX = ROOT / "docs/music/PressureLockNightMix/Installation.json"
NIGHT_MIX_HASH = "392f7e0df9368b07a04ac0fa24f575acd31232c3ddf490e019aa632f11884ad0"
BASS_MIX = ROOT / "docs/music/PressureLockBassMix/Installation.json"
BASS_MIX_HASH = "78b8b8cf40b406d7403c8566ef16a4291a01339e2f56437285736fd6501c6dbf"
EDITIONS = {
    14: "1201364ab3f37067e463857e14b0541fe61b982b2e4e9f2b66d39e759a83b180",
    15: "4165d5c883eb47742c0e9263680568df3bbfeec91026e2bfeed08f2d5c01fcc1",
}


def verified(path, digest):
    with path.open("rb") as f:
        if hashlib.file_digest(f, "sha256").hexdigest() != digest:
            raise ValueError(f"Changed file: {path}")
    return path


def library(edition):
    folder = ROOT / f"docs/music/PressureLockRadio{edition}"
    manifest = folder / "SHA256.txt"
    hashes = {}
    for row in verified(manifest, EDITIONS[edition]).read_text("utf8").splitlines():
        digest, name = row.split("  ", 1)
        hashes[name] = digest

    def source(name):
        return verified(folder / name, hashes[name])

    catalog = source("catalog.js").read_text("utf8")
    tracks = json.loads(catalog.removeprefix("const catalog=").strip().removesuffix(";"))
    # Relay.flac is an alternate timing edit. The approved performance is Wire.
    return {t["code"]: (t["title"].replace("·", "-"),
                        source("Wire.flac" if t["code"] == "Relay" else t["code"] + ".flac"))
            for t in tracks}


def selection(longplay_only, first_mix=False, second_mix=False):
    if first_mix and second_mix:
        raise ValueError("Choose one Night Service mix")
    tracks = []
    if not longplay_only:
        base = library(14)
        base.update(library(15))
        if len(base) != 25:
            raise ValueError("Expected 25 Side Roads songs")
        tracks.extend((title, source, []) for title, source in base.values())
    # All mixes have the same filenames and durations. Pick one recording
    # per chart so a shuffle never contains two versions of the same song.
    if first_mix:
        inventory, digest = LONGPLAY, LONGPLAY_HASH
    elif second_mix:
        inventory, digest = NIGHT_MIX, NIGHT_MIX_HASH
    elif BASS_MIX.exists():
        inventory, digest = BASS_MIX, BASS_MIX_HASH
    elif NIGHT_MIX.exists():
        inventory, digest = NIGHT_MIX, NIGHT_MIX_HASH
    else:
        inventory, digest = LONGPLAY, LONGPLAY_HASH
    if longplay_only or first_mix or second_mix or inventory.exists():
        # The installation list deliberately omits the ten story cues.
        songs = json.loads(verified(inventory, digest).read_text("utf8"))
        if len(songs) != 80:
            raise ValueError("Expected 80 Night Service songs")
        for song in songs:
            source = verified(inventory.parent / song["file"], song["sha256"])
            tags = ["-metadata", "album=Night Service", "-metadata", "genre=" + song["genre"]]
            tracks.append((song["title"], source, tags))
    if len({title.casefold() for title, _, _ in tracks}) != len(tracks):
        raise ValueError("Duplicate radio title")
    return tracks


def install(longplay_only=False, first_mix=False, second_mix=False):
    tracks = selection(longplay_only, first_mix, second_mix)
    # Only replace a runtime copy after FFmpeg finishes. Keep intermediates out
    # of Godot's file watcher and preserve import settings on subsequent runs.
    staging = MUSIC / "_staging"
    staging.mkdir(parents=True, exist_ok=True)
    if not (staging / ".gdignore").exists():
        (staging / ".gdignore").touch()
    with tempfile.TemporaryDirectory(dir=staging) as temp:
        for title, source, tags in tracks:
            output = Path(temp) / (title + ".ogg")
            subprocess.run(["ffmpeg", "-v", "error", "-xerror", "-i", source,
                            "-map", "0:a:0", "-map_metadata", "-1", "-c:a", "libvorbis",
                            "-q:a", "8", "-metadata", "title=" + title, *tags, output], check=True)
            print(title, source.relative_to(ROOT), flush=True)
        DEST.mkdir(exist_ok=True)
        for output in Path(temp).glob("*.ogg"):
            output.replace(DEST / output.name)
    print(f"Installed {len(tracks)} tracks in {DEST}. Run the Godot import.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--longplay-only", action="store_true",
                        help="Install Night Service without touching the Side Roads tracks.")
    versions = parser.add_mutually_exclusive_group()
    versions.add_argument("--first-mix", action="store_true",
                          help="Use the first Night Service recordings.")
    versions.add_argument("--second-mix", action="store_true",
                          help="Use Mix 2, before the new bass performances.")
    args = parser.parse_args()
    install(args.longplay_only, args.first_mix, args.second_mix)
