# -*- coding: utf-8 -*-
"""
Reproducible procedural texture baker for ALAN_TEAM.LethalChinese.

Applies material-appropriate industrial weathering, aged-paper grain, woven mat wear,
or subtle retro CRT phosphor scanlines to the 27 non-sign localized PNG textures while
preserving our 8 already self-baked sign/prop textures, exact pixel dimensions,
alpha masks, and crisp Chinese text legibility.
"""
import hashlib
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

REPO_ROOT = Path(__file__).resolve().parent.parent
TEX_DIR = REPO_ROOT / "assets" / "textures"

ALREADY_SELF_BAKED = {
    "StopSign.png",
    "YieldSign.png",
    "FireExitLabel.png",
    "YellowMineDoor.png",
    "PowerBox.png",
    "AirhornTexLocalized.png",
    "SodaCanTex1Localized.png",
    "ToiletPaperTexLocalized.png",
}

PAPER_POSTERS = {
    "ClipboardManualPage1.png",
    "ClipboardManualPage2.png",
    "ClipboardManualPage3.png",
    "ClipboardManualPage4.png",
    "StickyNoteLocalized.png",
    "ShipPostersLocalized.png",
    "ShipTipsPosterLocalized.png",
}

FABRIC_MATS = {
    "WelcomeMatTexLocalized.png",
}

INDUSTRIAL_PROPS = {
    "CashRegisterTexLocalized.png",
    "ChemicalBottle1Localized.png",
    "FlashbangBottleTextureLocalized.png",
    "SprayCanTexLocalized.png",
    "TetraChemicalTexLocalized.png",
    "ToothpasteTexLocalized.png",
    "WeedKillerBottleTexLocalized.png",
    "WhoopieCushionTexLocalized.png",
    "PlayerLevelStickersLocalized.png",
    "PlayerVipEmployeeStickerLocalized.png",
}

CRT_UI_OVERLAYS = {
    "EndgameAllPlayersDeadOverlay.png",
    "EndgameStatsBoxesLocalized.png",
    "EndgameStatsDeceased.png",
    "EndgameStatsMissing.png",
    "StartupFlashingLightsWarningLocalized.png",
    "RedUIPanelGlitchBWarningRadiation [FFCC97E055-2C688E6DC8].png",
    "RedUIPanelGlitchBWarningRadiationB [7D4ED37952-95F686DE01].png",
    "RedUIPanelGlitchBWarningRadiationC [7FBAA1AA30-9E2C036778].png",
    "RedUIPanelGlitchBWarningRadiationD [4877939F7B-47E20481B0].png",
}


def seed_for_name(name: str) -> int:
    return int(hashlib.sha256(f"LethalChinese_Bake_v1:{name}".encode("utf-8")).hexdigest()[:8], 16)


def multi_octave_noise(h: int, w: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    for scale, weight in ((8, 0.38), (24, 0.32), (64, 0.20), (160, 0.10)):
        gh = max(2, h // scale)
        gw = max(2, w // scale)
        grid = rng.random((gh, gw), dtype=np.float32)
        im = Image.fromarray((grid * 255).astype(np.uint8), mode="L").resize((w, h), Image.Resampling.BILINEAR)
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * weight
    return np.clip(acc, 0.0, 1.0)


def micro_scratches(h: int, w: int, count: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    img = Image.new("L", (w, h), 0)
    draw = ImageDraw.Draw(img)
    for _ in range(count):
        x0 = int(rng.integers(0, w))
        y0 = int(rng.integers(0, h))
        length = float(rng.uniform(w * 0.02, w * 0.12))
        angle = float(rng.uniform(0, 2.0 * np.pi))
        x1 = int(x0 + np.cos(angle) * length)
        y1 = int(y0 + np.sin(angle) * length)
        val = int(rng.integers(60, 150))
        draw.line([(x0, y0), (x1, y1)], fill=val, width=1)
    return np.asarray(img, dtype=np.float32) / 255.0


def bake_paper_poster(im: Image.Image, seed: int) -> Image.Image:
    orig_mode = im.mode
    has_alpha = orig_mode == "RGBA"
    work = im.convert("RGBA") if has_alpha else im.convert("RGB")
    arr = np.asarray(work, dtype=np.float32).copy()
    h, w = arr.shape[:2]

    mask = (arr[:, :, 3] > 16.0).astype(np.float32) if has_alpha else np.ones((h, w), dtype=np.float32)
    noise = multi_octave_noise(h, w, seed)
    rng = np.random.default_rng(seed + 17)
    fiber = rng.normal(0.0, 2.6, size=(h, w, 1)).astype(np.float32)

    # Subtle radial corner/edge aging vignette
    yy = np.linspace(-1.0, 1.0, h, dtype=np.float32)[:, None]
    xx = np.linspace(-1.0, 1.0, w, dtype=np.float32)[None, :]
    edge = np.clip((xx * xx + yy * yy - 0.55) * 0.22, 0.0, 0.14)

    # Gentle industrial paper warmth & grime (keeps dark ink crisp, tones down pure white)
    grime = (np.clip((noise - 0.42) * 1.6, 0.0, 1.0) * 0.11 + edge) * mask
    arr[:, :, 0] = arr[:, :, 0] * (1.0 - grime * 0.72) + 46.0 * (grime * 0.72)
    arr[:, :, 1] = arr[:, :, 1] * (1.0 - grime * 0.80) + 40.0 * (grime * 0.80)
    arr[:, :, 2] = arr[:, :, 2] * (1.0 - grime * 0.95) + 30.0 * (grime * 0.95)

    # Soft highlight compression for HDRP/Lit physical paper albedo
    bright = arr[:, :, :3] > 234.0
    arr[:, :, :3] = np.where(bright, 234.0 + (arr[:, :, :3] - 234.0) * 0.45, arr[:, :, :3])
    arr[:, :, :3] = np.clip(arr[:, :, :3] + fiber * mask[:, :, None], 0.0, 255.0)

    out = Image.fromarray(arr.astype(np.uint8), mode="RGBA" if has_alpha else "RGB")
    return out if out.mode == orig_mode else out.convert(orig_mode)


def bake_fabric_mat(im: Image.Image, seed: int) -> Image.Image:
    work = im.convert("RGBA")
    arr = np.asarray(work, dtype=np.float32).copy()
    h, w = arr.shape[:2]
    mask = (arr[:, :, 3] > 16.0).astype(np.float32)

    noise = multi_octave_noise(h, w, seed)
    rng = np.random.default_rng(seed + 31)
    # Subtle woven fiber texture
    weave_y = (np.sin(np.arange(h, dtype=np.float32) * 1.1)[:, None] * 0.025)
    weave_x = (np.cos(np.arange(w, dtype=np.float32) * 1.1)[None, :] * 0.025)
    weave = (1.0 + (weave_x + weave_y) * mask)
    for c in range(3):
        arr[:, :, c] *= weave

    # Dusty center foot-traffic wear
    grime = np.clip((noise - 0.38) * 1.7, 0.0, 1.0) * 0.16 * mask
    dust_col = (52.0, 46.0, 38.0)
    for c in range(3):
        arr[:, :, c] = arr[:, :, c] * (1.0 - grime) + dust_col[c] * grime

    grain = rng.normal(0.0, 3.2, size=(h, w, 1)).astype(np.float32) * mask[:, :, None]
    arr[:, :, :3] = np.clip(arr[:, :, :3] + grain, 0.0, 255.0)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def bake_industrial_prop(im: Image.Image, seed: int) -> Image.Image:
    work = im.convert("RGBA")
    arr = np.asarray(work, dtype=np.float32).copy()
    h, w = arr.shape[:2]
    mask = (arr[:, :, 3] > 16.0).astype(np.float32)

    noise = multi_octave_noise(h, w, seed)
    sc = micro_scratches(h, w, count=max(24, w // 24), seed=seed + 53) * 0.08 * mask
    rng = np.random.default_rng(seed + 71)

    # Subtle grime modulation
    grime = np.clip((noise - 0.40) * 1.7, 0.0, 1.0) * 0.16 * mask
    for c, dark in enumerate((32.0, 29.0, 24.0)):
        arr[:, :, c] = arr[:, :, c] * (1.0 - grime) + dark * grime

    # Micro wear scratches
    for c in range(3):
        arr[:, :, c] = arr[:, :, c] * (1.0 - sc) + 128.0 * sc

    # Soft highlight compression (avoid plastic/emissive look under HDRP/Lit)
    bright = arr[:, :, :3] > 236.0
    arr[:, :, :3] = np.where(bright, 236.0 + (arr[:, :, :3] - 236.0) * 0.50, arr[:, :, :3])

    grain = rng.normal(0.0, 2.8, size=(h, w, 1)).astype(np.float32) * mask[:, :, None]
    arr[:, :, :3] = np.clip(arr[:, :, :3] + grain, 0.0, 255.0)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def bake_crt_ui(im: Image.Image, seed: int) -> Image.Image:
    work = im.convert("RGBA")
    arr = np.asarray(work, dtype=np.float32).copy()
    h, w = arr.shape[:2]
    mask = (arr[:, :, 3] > 16.0).astype(np.float32)

    # Subtle retro CRT phosphor scanline modulation (preserves sharp alpha & exact dimensions)
    rows = np.arange(h, dtype=np.float32)
    scanline = np.where((rows % 2) == 0, 1.012, 0.958)[:, None]
    factor = 1.0 + (scanline - 1.0) * mask
    for c in range(3):
        arr[:, :, c] *= factor

    rng = np.random.default_rng(seed + 97)
    grain = rng.normal(0.0, 2.2, size=(h, w, 1)).astype(np.float32) * mask[:, :, None]
    arr[:, :, :3] = np.clip(arr[:, :, :3] + grain, 0.0, 255.0)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def main() -> None:
    baked_count = 0
    skipped_count = 0
    for path in sorted(TEX_DIR.glob("*.png")):
        name = path.name
        if name in ALREADY_SELF_BAKED:
            skipped_count += 1
            continue

        seed = seed_for_name(name)
        with Image.open(path) as im:
            orig_size = im.size
            if name in PAPER_POSTERS:
                out = bake_paper_poster(im, seed)
                cat = "paper"
            elif name in FABRIC_MATS:
                out = bake_fabric_mat(im, seed)
                cat = "fabric"
            elif name in INDUSTRIAL_PROPS:
                out = bake_industrial_prop(im, seed)
                cat = "prop"
            elif name in CRT_UI_OVERLAYS:
                out = bake_crt_ui(im, seed)
                cat = "crt_ui"
            else:
                out = bake_industrial_prop(im, seed)
                cat = "prop_default"

            assert out.size == orig_size, f"Dimension mismatch on {name}: {orig_size} -> {out.size}"
            out.save(path, format="PNG", optimize=True)
            baked_count += 1
            print(f"  [{cat:6s}] {name} ({orig_size[0]}x{orig_size[1]})")

    print(f"Done: baked={baked_count}, kept_self_baked={skipped_count}, total={baked_count + skipped_count}")


if __name__ == "__main__":
    main()
