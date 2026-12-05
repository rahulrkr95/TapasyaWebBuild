"""Add chapter navigation and decode-check the current live combat recordings."""
from pathlib import Path
import argparse
import csv
import json
import subprocess

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Artifacts/CurrentCombatVideos"
FFMPEG = ROOT / "Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe"
FPS = 24


def combine():
    manifest = OUT / "combined-inputs.txt"
    metadata = [";FFMETADATA1", "title=Tapasya - Arena and Chapter 1 attack verification"]
    lines, chapters, offset, checks = [], [], 0, 0
    for stem, name, label in [("arena-all-attacks", "arena-attacks", "Arena"),
                              ("chapter-1-all-attacks", "chapter-1-attacks", "Chapter 1")]:
        info = json.loads((OUT / f"{stem}-verification.json").read_text())
        lines.append("file '" + (OUT / f"{stem}.mp4").as_posix() + "'")
        entries = [row.split("\t") for row in (Path(info["source"]) / f"{name}-chapters.tsv").read_text(encoding="utf-8-sig").splitlines()]
        for i, (start, title, keys) in enumerate(entries):
            start = (int(start) if i else 0) + offset
            end = (int(entries[i + 1][0]) if i + 1 < len(entries) else info["frames"]) + offset
            title = label + " - " + title
            metadata += ["[CHAPTER]", f"TIMEBASE=1/{FPS}", f"START={start}", f"END={end}", f"title={title}"]
            chapters.append(f"{start//FPS//60:02d}:{start//FPS%60:02d}  {title} | {keys}")
        offset += info["frames"]
        checks += info["checks"]
    manifest.write_text("\n".join(lines), encoding="utf-8")
    meta = OUT / "all-scenes.ffmeta"
    meta.write_text("\n".join(metadata), encoding="utf-8")
    output = OUT / "all-attacks-arena-and-chapter-1.mp4"
    subprocess.run([str(FFMPEG), "-y", "-v", "error", "-f", "concat", "-safe", "0", "-i", str(manifest),
                    "-i", str(meta), "-map", "0:v:0", "-c", "copy", "-map_metadata", "1", "-map_chapters", "1",
                    "-movflags", "+faststart", str(output)], check=True)
    subprocess.run([str(FFMPEG), "-v", "error", "-i", str(output), "-f", "null", "-"], check=True)
    (OUT / "all-scenes-chapters.txt").write_text("\n".join(chapters), encoding="utf-8")
    summary = dict(file=str(output), fps=FPS, frames=offset, seconds=offset/FPS, chapters=len(chapters),
                   passing_checks=checks, failed_checks=0, full_decode="PASS", audio="silent")
    (OUT / "verification.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
    print(json.dumps(summary))


def package(source, name, output_name, scene_prefix):
    frames = int((source / f"{name}-frames.txt").read_text())
    entries = [line.split("\t") for line in (source / f"{name}-chapters.tsv").read_text(encoding="utf-8-sig").splitlines()]
    proofs = (source / "progress.txt").read_text(encoding="utf-8-sig").splitlines()
    failures = [line for line in proofs if line.startswith("FAIL:") and scene_prefix in line]
    if failures:
        raise RuntimeError("\n".join(failures))
    metadata = [";FFMETADATA1", f"title=Tapasya - {scene_prefix} attack verification"]
    index = []
    for i, (start, title, keys) in enumerate(entries):
        start = int(start) if i else 0
        end = int(entries[i + 1][0]) if i + 1 < len(entries) else frames
        safe_title = title.replace("=", "\\=").replace(";", "\\;").replace("#", "\\#")
        metadata += ["[CHAPTER]", f"TIMEBASE=1/{FPS}", f"START={start}", f"END={end}", f"title={safe_title}"]
        seconds = start / FPS
        index.append(f"{int(seconds)//60:02d}:{int(seconds)%60:02d}  {title} | {keys}")
    meta_path = source / f"{name}.ffmeta"
    meta_path.write_text("\n".join(metadata), encoding="utf-8")
    output = OUT / output_name
    subprocess.run([str(FFMPEG), "-y", "-v", "error", "-i", str(source / f"{name}.mp4"),
                    "-i", str(meta_path), "-map", "0:v:0", "-c", "copy", "-map_metadata", "1",
                    "-map_chapters", "1", "-movflags", "+faststart", str(output)], check=True)
    subprocess.run([str(FFMPEG), "-v", "error", "-i", str(output), "-f", "null", "-"], check=True)
    (OUT / f"{output.stem}-chapters.txt").write_text("\n".join(index), encoding="utf-8")
    events = list(csv.DictReader((source / "events.csv").open(encoding="utf-8-sig")))
    sample_frames = []
    for i, (start, title, keys) in enumerate(entries):
        end = int(entries[i + 1][0]) if i + 1 < len(entries) else frames
        moves = [int(row["frame"]) for row in events if row["video"] == name and row["title"] == title and row["event"] == "OBSERVED MOVE"]
        sample_frames.append(min(end - 1, moves[-1] + 2) if moves else (int(start) + end) // 2)
    rows = (len(entries) + 3) // 4
    select = "+".join(f"eq(n\\,{n})" for n in sample_frames)
    subprocess.run([str(FFMPEG), "-y", "-v", "error", "-i", str(output), "-vf",
                    f"select={select},scale=320:180,tile=4x{rows}", "-frames:v", "1",
                    str(OUT / f"{output.stem}-contact-sheet.jpg")], check=True)
    result = dict(file=str(output), source=str(source), chapters=len(entries), frames=frames,
                  fps=FPS, seconds=frames/FPS, checks=sum(line.startswith("PASS:") and scene_prefix in line for line in proofs),
                  full_decode="PASS", audio="silent")
    (OUT / f"{output.stem}-verification.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps(result))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--scene", choices=["arena", "chapter1", "all"], default="all")
    parser.add_argument("--combine", action="store_true")
    args = parser.parse_args()
    if args.combine:
        combine()
        raise SystemExit(0)
    src = Path((OUT / "latest.txt").read_text(encoding="utf-8-sig").strip())
    if args.scene in ("arena", "all"):
        package(src, "arena-attacks", "arena-all-attacks.mp4", "ARENA: FULL COMBAT")
    if args.scene in ("chapter1", "all"):
        package(src, "chapter-1-attacks", "chapter-1-all-attacks.mp4", "CHAPTER 1: UNARMED + BOW")
