#!/usr/bin/env python3
"""Turn the frames written by `AgentPad.Tests -- preview <dir>` into GIFs and a contact sheet.

Text is drawn the way the Logi SDK's DrawText does it: one line, centred in its box.
Usage: python3 tools/preview.py <frames-dir> <out-dir>
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

KEY, GAP, PAD = 116, 29, 22
FONT_CANDIDATES = [
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
    "/System/Library/Fonts/Supplemental/Arial.ttf",
    "/System/Library/Fonts/SFNS.ttf",
    "/System/Library/Fonts/Helvetica.ttc",
    "C:/Windows/Fonts/segoeui.ttf",
    "C:/Windows/Fonts/arial.ttf",
]
BOLD_CANDIDATES = [
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
    "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf",
    "/System/Library/Fonts/Helvetica.ttc",
    "C:/Windows/Fonts/segoeuib.ttf",
    "C:/Windows/Fonts/arialbd.ttf",
]
_fonts = {}


def _pick_font(candidates):
    for p in candidates:
        if Path(p).exists():
            return p
    return None


FONT = _pick_font(FONT_CANDIDATES)
BOLD = _pick_font(BOLD_CANDIDATES) or FONT


def font(size, bold):
    k = (size, bold)
    if k not in _fonts:
        chosen = BOLD if bold else FONT
        _fonts[k] = ImageFont.truetype(chosen, size) if chosen else ImageFont.load_default()
    return _fonts[k]


def draw_key(frames_dir, key):
    img = Image.open(frames_dir / key["png"]).convert("RGBA")
    d = ImageDraw.Draw(img)
    for t in key["texts"]:
        f = font(t["FontSize"], t["FontSize"] >= 14)
        l, top, r, b = d.textbbox((0, 0), t["Text"], font=f)
        x = t["X"] + (t["W"] - (r - l)) / 2 - l
        y = t["Y"] + (t["H"] - (b - top)) / 2 - top
        d.text((x, y), t["Text"], font=f, fill=tuple(t["color"]))
    if key.get("overlay"):
        img.alpha_composite(Image.open(frames_dir / key["overlay"]).convert("RGBA"))
    return img


def draw_pad(frames_dir, frame):
    size = PAD * 2 + KEY * 3 + GAP * 2
    pad = Image.new("RGBA", (size, size), (26, 26, 26, 255))
    for i, key in enumerate(frame["keys"]):
        x = PAD + (i % 3) * (KEY + GAP)
        y = PAD + (i // 3) * (KEY + GAP)
        pad.alpha_composite(draw_key(frames_dir, key), (x, y))
    return pad


def main():
    frames_dir, out = Path(sys.argv[1]), Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    frames = json.loads((frames_dir / "frames.json").read_text())
    scenes = {}
    for f in frames:
        scenes.setdefault(f["scene"], []).append(f)

    stills = []
    for name, fs in scenes.items():
        imgs = [draw_pad(frames_dir, f).convert("RGB") for f in fs]
        if len(imgs) == 1:
            imgs[0].save(out / f"{name}.png")
            stills.append((name, imgs[0]))
            print(f"{name}.png: 1 frame")
            continue
        dt = (fs[1]["t"] - fs[0]["t"]) if len(fs) > 1 else 0.1
        imgs[0].save(out / f"{name}.gif", save_all=True, append_images=imgs[1:], duration=int(dt * 1000), loop=0)
        for pick in (0.15, 0.5, 0.8):
            stills.append((name, imgs[int(pick * (len(imgs) - 1))]))
        print(f"{name}.gif: {len(imgs)} frames")

    w, h = stills[0][1].size
    cols = 3
    rows = (len(stills) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * w, rows * h), (255, 255, 255))
    for i, (_, im) in enumerate(stills):
        sheet.paste(im, ((i % cols) * w, (i // cols) * h))
    sheet.save(out / "contact-sheet.png")


if __name__ == "__main__":
    main()
