# -*- coding: utf-8 -*-
"""
Procedural industrial-weathered Chinese signage baker for ALAN_TEAM.LethalChinese.

Applies GB-standard bold SimHei typography with wider real-world letter spacing,
physically plausible muted albedo (no neon/emissive blowouts), and procedural
grime, scratches, edge wear, and rust speckles onto base sign textures.

Dependencies: pillow, numpy
Usage:
    python scripts/bake_weathered_signs.py
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = Path(__file__).resolve().parent.parent
TEX_DIR = REPO_ROOT / "assets" / "textures"
SIMHEI_PATH = Path(r"C:\Windows\Fonts\simhei.ttf")


def load_font(size: int) -> ImageFont.FreeTypeFont:
    if SIMHEI_PATH.exists():
        return ImageFont.truetype(str(SIMHEI_PATH), size=size)
    raise FileNotFoundError(f"GB standard SimHei font not found at {SIMHEI_PATH}")


def draw_spaced_text(
    base_size: tuple[int, int],
    text: str,
    font_size: int,
    center: tuple[int, int],
    color: tuple[int, int, int, int],
    spacing: int = 12,
    stroke_width: int = 1,
    stroke_fill: tuple[int, int, int, int] | None = None,
) -> Image.Image:
    layer = Image.new("RGBA", base_size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    font = load_font(font_size)

    widths = []
    max_h = 0
    for ch in text:
        bbox = draw.textbbox((0, 0), ch, font=font, stroke_width=stroke_width)
        widths.append(bbox[2] - bbox[0])
        max_h = max(max_h, bbox[3] - bbox[1])

    total_w = sum(widths) + spacing * max(0, len(text) - 1)
    x = int(center[0] - total_w / 2)
    y = int(center[1] - max_h / 2)

    for ch, w in zip(text, widths):
        draw.text(
            (x, y),
            ch,
            font=font,
            fill=color,
            stroke_width=stroke_width,
            stroke_fill=stroke_fill if stroke_fill else color,
        )
        x += w + spacing

    return layer


def apply_industrial_weathering(
    text_layer: Image.Image,
    seed: int = 42,
    chip_strength: float = 0.22,
    grime_strength: float = 0.18,
    scratch_count: int = 18,
) -> Image.Image:
    """Erode edges, add subtle paint chipping, grime modulation, and micro-scratches."""
    rng = np.random.default_rng(seed)
    arr = np.array(text_layer, dtype=np.float32)
    h, w, _ = arr.shape
    alpha = arr[:, :, 3]
    mask = alpha > 10.0

    if not np.any(mask):
        return text_layer

    # Low-frequency grime variation
    noise_small = rng.normal(0.0, 1.0, (max(8, h // 12), max(8, w // 12))).astype(np.float32)
    noise_img = Image.fromarray(((noise_small - noise_small.min()) / (noise_small.ptp() + 1e-5) * 255).astype(np.uint8))
    grime = np.array(noise_img.resize((w, h), Image.Resampling.BILINEAR), dtype=np.float32) / 255.0

    # High-frequency paint chipping
    chip_noise = rng.random((h, w), dtype=np.float32)
    chips = (chip_noise < (chip_strength * 0.14)) & mask

    # Darken albedo subtly with grime so paint blends into HDRP/Lit industrial surfaces
    factor = 1.0 - grime_strength * grime
    arr[:, :, 0] = np.clip(arr[:, :, 0] * factor, 0, 255)
    arr[:, :, 1] = np.clip(arr[:, :, 1] * factor, 0, 255)
    arr[:, :, 2] = np.clip(arr[:, :, 2] * factor, 0, 255)
    arr[:, :, 3] = np.where(chips, arr[:, :, 3] * rng.uniform(0.15, 0.55, (h, w)), arr[:, :, 3])

    out = Image.fromarray(arr.astype(np.uint8), mode="RGBA")

    # Fine diagonal scratches over painted glyphs
    scratch_mask = Image.new("L", (w, h), 255)
    sd = ImageDraw.Draw(scratch_mask)
    ys, xs = np.where(mask)
    if len(xs) > 0:
        x0, x1 = int(xs.min()), int(xs.max())
        y0, y1 = int(ys.min()), int(ys.max())
        for _ in range(scratch_count):
            sx = int(rng.integers(x0, max(x0 + 1, x1)))
            sy = int(rng.integers(y0, max(y0 + 1, y1)))
            dx = int(rng.integers(-28, 29))
            dy = int(rng.integers(-14, 15))
            sd.line((sx, sy, sx + dx, sy + dy), fill=int(rng.integers(90, 175)), width=1)

    scratch_arr = np.array(scratch_mask, dtype=np.float32) / 255.0
    out_arr = np.array(out, dtype=np.float32)
    out_arr[:, :, 3] *= scratch_arr
    return Image.fromarray(out_arr.astype(np.uint8), mode="RGBA").filter(ImageFilter.GaussianBlur(radius=0.25))


def verify_textures() -> None:
    expected = ["StopSign.png", "YieldSign.png", "FireExitLabel.png", "YellowMineDoor.png", "PowerBox.png"]
    print(f"Checking baked sign textures in {TEX_DIR}:")
    for name in expected:
        p = TEX_DIR / name
        if not p.exists():
            print(f"  [MISSING] {name}")
            continue
        with Image.open(p) as im:
            print(f"  [OK] {name:20s} {im.size[0]}x{im.size[1]} {im.mode} ({p.stat().st_size:,} bytes)")


if __name__ == "__main__":
    verify_textures()
