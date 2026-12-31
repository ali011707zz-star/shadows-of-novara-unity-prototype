#!/usr/bin/env python3
"""
Deterministic procedural PBR/emission texture generator for Shadows of Novara (Unity 6.7 URP).
Creates crisp Gulf/Dubai-inspired seamless architectural facade textures, HLOD3 skyline haze texture,
wind-rippled desert sand albedo, and soft RGBA vehicle contact shadow — 100% original (zero external
downloads, zero licensing risk, pure Python + Pillow).
"""
import hashlib
import math
import os
import random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = Path("Assets/_Project/Art/Textures/Procedural")


def make_guid(key: str) -> str:
    return hashlib.sha1(f"novara-procedural-v1:{key}".encode("utf-8")).hexdigest()[:32]


def write_folder_meta(folder_path: Path):
    meta = folder_path.with_suffix(".meta")
    if meta.exists():
        return
    guid = make_guid(str(folder_path))
    meta.write_text(
        f"fileFormatVersion: 2\n"
        f"guid: {guid}\n"
        f"folderAsset: yes\n"
        f"DefaultImporter:\n"
        f"  externalObjects: {{}}\n"
        f"  userData: \n"
        f"  assetBundleName: \n"
        f"  assetBundleVariant: \n"
    )


def write_texture_meta(png_path: Path, max_size: int = 1024, alpha_is_transparency: bool = False):
    meta = png_path.with_suffix(png_path.suffix + ".meta")
    guid = make_guid(str(png_path))
    # Preserve existing GUID if already committed
    if meta.exists():
        for line in meta.read_text().splitlines():
            if line.startswith("guid: "):
                guid = line.split("guid: ", 1)[1].strip()
                break
    alpha_line = "  alphaIsTransparency: 1\n" if alpha_is_transparency else ""
    meta.write_text(
        f"fileFormatVersion: 2\n"
        f"guid: {guid}\n"
        f"TextureImporter:\n"
        f"  internalIDToNameTable: []\n"
        f"  externalObjects: {{}}\n"
        f"  serializedVersion: 13\n"
        f"  mipmapSettings: 0\n"
        f"  maxTextureSize: {max_size}\n"
        f"  textureCompression: 1\n"
        f"{alpha_line}"
        f"  platformSettings:\n"
        f"  - serializedVersion: 3\n"
        f"    buildTarget: Android\n"
        f"    maxTextureSize: {max_size}\n"
        f"    textureCompression: 2\n"
        f"    overridden: 1\n"
        f"  userData: \n"
        f"  assetBundleName: \n"
        f"  assetBundleVariant: \n"
    )


def lerp_rgb(a, b, t):
    t = max(0.0, min(1.0, t))
    return (
        int(a[0] + (b[0] - a[0]) * t),
        int(a[1] + (b[1] - a[1]) * t),
        int(a[2] + (b[2] - a[2]) * t),
    )


def clamp_rgb(r, g, b):
    return (max(0, min(255, int(r))), max(0, min(255, int(g))), max(0, min(255, int(b))))


def add_subtle_grain(img: Image.Image, seed: int, amount: int = 5):
    rng = random.Random(seed)
    w, h = img.size
    px = img.load()
    # Tileable micro-noise block upscaled softly for speed & organic plaster/glass variation
    nw, nh = max(64, w // 4), max(64, h // 4)
    noise = Image.new("L", (nw, nh))
    npx = noise.load()
    for y in range(nh):
        for x in range(nw):
            npx[x, y] = 128 + rng.randint(-amount * 2, amount * 2)
    noise = noise.resize((w, h), Image.Resampling.BILINEAR)
    nload = noise.load()
    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            d = (nload[x, y] - 128) // 2
            px[x, y] = clamp_rgb(r + d, g + d, b + d)


def draw_vertical_gradient(draw: ImageDraw.ImageDraw, x0, y0, x1, y1, top_col, bot_col):
    h = max(1, y1 - y0)
    for y in range(y0, y1):
        t = (y - y0) / float(h)
        draw.line([(x0, y), (x1 - 1, y)], fill=lerp_rgb(top_col, bot_col, t))


def gen_glass_tower():
    """1024x1024 = 4 cols x 6 floors (16m x 24m tile, 4m/floor). Sleek Dubai curtain wall."""
    w, h = 1024, 1024
    rng = random.Random(101)
    albedo = Image.new("RGB", (w, h), (38, 66, 92))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    cols, rows = 8, 6
    cw, rh = w // cols, h // rows

    for r in range(rows):
        y0 = r * rh
        y1 = (r + 1) * rh if r < rows - 1 else h
        floor_lit_prob = rng.choice([0.15, 0.35, 0.55, 0.25, 0.45, 0.12])
        is_mech = (r == 0)

        # Dark spandrel glass band at floor slab (top & bottom lip)
        sp_h = int((y1 - y0) * 0.24)
        for c in range(cols):
            x0 = c * cw
            x1 = (c + 1) * cw if c < cols - 1 else w
            # Slight pane-to-pane Fresnel tint variation (steel blue, teal, slate sky)
            tint = rng.randint(-12, 16)
            top_sky = clamp_rgb(66 + tint, 114 + tint, 152 + tint * 1.1)
            bot_city = clamp_rgb(28 + tint * 0.6, 56 + tint * 0.7, 84 + tint * 0.8)
            pane_y0 = y0 + sp_h
            pane_y1 = y1 - 8
            draw_vertical_gradient(ad, x0 + 5, pane_y0, x1 - 5, pane_y1, top_sky, bot_city)

            # Diagonal soft sky sheen inside glass pane
            sheen = rng.random()
            if sheen > 0.35:
                ad.polygon(
                    [(x0 + 6, pane_y0), (x0 + int(cw * 0.52), pane_y0),
                     (x0 + int(cw * 0.22), pane_y1), (x0 + 6, pane_y1)],
                    fill=clamp_rgb(top_sky[0] + 18, top_sky[1] + 22, top_sky[2] + 24),
                )

            # Subtle recessed office interior silhouettes & blinds (gives real fake-depth!)
            if rng.random() < 0.70:
                blind_h = int((pane_y1 - pane_y0) * rng.uniform(0.18, 0.55))
                ad.rectangle([x0 + 7, pane_y0, x1 - 7, pane_y0 + blind_h],
                             fill=clamp_rgb(50 + tint, 78 + tint, 102 + tint))
                for ly in range(pane_y0 + 5, pane_y0 + blind_h, 6):
                    ad.line([(x0 + 7, ly), (x1 - 7, ly)], fill=(38, 60, 82), width=1)

            # Ceiling / desk dark interior band near lower third
            desk_y = pane_y1 - int((pane_y1 - pane_y0) * 0.26)
            ad.rectangle([x0 + 6, desk_y, x1 - 6, pane_y1],
                         fill=clamp_rgb(22 + tint * 0.4, 38 + tint * 0.5, 56 + tint * 0.5))

            # Subtle warm interior lit room (emission map only!)
            if not is_mech and rng.random() < floor_lit_prob:
                warm = rng.random() < 0.68
                ec = (rng.randint(205, 250), rng.randint(168, 212), rng.randint(105, 148)) if warm else (
                    rng.randint(140, 185), rng.randint(185, 225), rng.randint(235, 255))
                # Soft ceiling-lit strip grading downward
                draw_vertical_gradient(ed, x0 + 9, pane_y0 + 4, x1 - 9, pane_y1 - 8,
                                       ec, clamp_rgb(ec[0] * 0.35, ec[1] * 0.35, ec[2] * 0.38))
                # Silhouette divider inside lit room
                if rng.random() < 0.5:
                    mx = (x0 + x1) // 2 + rng.randint(-12, 12)
                    ed.rectangle([mx - 5, pane_y0 + 18, mx + 5, pane_y1], fill=(15, 14, 14))

            # Spandrel cladding panel
            ad.rectangle([x0 + 4, y0 + 2, x1 - 4, pane_y0 - 2], fill=(29, 44, 60))
            ad.line([(x0 + 4, pane_y0 - 2), (x1 - 4, pane_y0 - 2)], fill=(142, 158, 174), width=2)
            # Subtle aluminum bevel highlight under slab
            ad.line([(x0 + 4, y0 + 3), (x1 - 4, y0 + 3)], fill=(16, 26, 38), width=2)

            # Vertical anodized aluminum mullions
            mullion_w = 10 if c % 2 == 0 else 6
            mullion_col = (146, 160, 172) if c % 2 == 0 else (98, 114, 128)
            ad.rectangle([x0, y0, x0 + mullion_w // 2, y1], fill=mullion_col)
            ad.rectangle([x1 - mullion_w // 2, y0, x1, y1], fill=mullion_col)
            ad.line([(x0 + mullion_w // 2 + 1, pane_y0), (x0 + mullion_w // 2 + 1, pane_y1)],
                    fill=(20, 34, 48), width=2)

        # Horizontal floor cap beam
        ad.rectangle([0, y1 - 8, w, y1], fill=(112, 126, 138))
        ad.rectangle([0, y1 - 2, w, y1], fill=(32, 42, 54))

    add_subtle_grain(albedo, 102, 3)
    albedo.save(OUT_DIR / "facade_glass_tower_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(1.2)).save(OUT_DIR / "facade_glass_tower_emission.png")


def gen_residential_gulf():
    """1024x1024 = 4 cols x 5 floors (16m x 20m tile). Dubai limestone apartments + recessed balconies."""
    w, h = 1024, 1024
    rng = random.Random(202)
    albedo = Image.new("RGB", (w, h), (222, 208, 184))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    cols, rows = 4, 5
    cw, rh = w // cols, h // rows

    for r in range(rows):
        y0 = r * rh
        y1 = (r + 1) * rh if r < rows - 1 else h
        # Alternating subtle sandstone tones across stories
        stone = (224, 211, 187) if r % 2 == 0 else (215, 201, 177)
        ad.rectangle([0, y0, w, y1], fill=stone)

        # Slab cornice overhang + soft AO drop shadow below
        ad.rectangle([0, y0, w, y0 + 18], fill=(238, 229, 212))
        ad.line([(0, y0 + 18), (w, y0 + 18)], fill=(154, 140, 118), width=3)
        draw_vertical_gradient(ad, 0, y0 + 21, w, y0 + 46, (162, 148, 126), stone)

        for c in range(cols):
            x0 = c * cw
            x1 = (c + 1) * cw if c < cols - 1 else w
            # Architectural pilaster column between bays
            ad.rectangle([x0, y0, x0 + 20, y1], fill=(231, 220, 198))
            ad.rectangle([x0 + 20, y0, x0 + 26, y1], fill=(176, 162, 140))

            # Recessed balcony alcove (middle-to-right of bay)
            ax0, ax1 = x0 + 38, x1 - 24
            ay0, ay1 = y0 + 36, y1 - 20
            ad.rectangle([ax0, ay0, ax1, ay1], fill=(122, 112, 98))  # shaded interior wall
            draw_vertical_gradient(ad, ax0, ay0, ax1, ay0 + 26, (88, 80, 70), (122, 112, 98))

            # Sliding glass doors inside balcony
            dx0, dx1 = ax0 + 18, ax1 - 18
            dy0, dy1 = ay0 + 18, ay1 - 4
            draw_vertical_gradient(ad, dx0, dy0, dx1, dy1, (54, 82, 104), (30, 48, 66))
            # Dark bronze window frame + center mullion
            ad.rectangle([dx0, dy0, dx1, dy1], outline=(58, 48, 40), width=5)
            mx = (dx0 + dx1) // 2
            ad.line([(mx, dy0), (mx, dy1)], fill=(58, 48, 40), width=5)
            # Subtle curtain folds
            ad.rectangle([dx0 + 6, dy0 + 5, dx0 + 24, dy1 - 5], fill=(172, 162, 146))
            ad.rectangle([dx1 - 22, dy0 + 5, dx1 - 6, dy1 - 5], fill=(166, 156, 140))

            # Cozy night window illumination
            if rng.random() < 0.34:
                ec = (rng.randint(235, 255), rng.randint(182, 212), rng.randint(112, 144))
                ed.rectangle([dx0 + 24, dy0 + 8, dx1 - 22, dy1 - 12], fill=ec)
                ed.line([(mx, dy0 + 6), (mx, dy1 - 6)], fill=(18, 12, 8), width=6)

            # Balcony concrete parapet & translucent teal glass rail
            by0 = y1 - 66
            ad.rectangle([ax0 - 8, by0 + 34, ax1 + 8, y1 - 2], fill=(228, 218, 200))
            ad.rectangle([ax0 - 8, by0 + 34, ax1 + 8, by0 + 40], fill=(190, 178, 158))
            ad.rectangle([ax0 - 4, by0, ax1 + 4, by0 + 34], fill=(92, 124, 134))
            ad.rectangle([ax0 - 4, by0, ax1 + 4, by0 + 34], outline=(62, 54, 48), width=3)
            # Glass handrail vertical posts
            for px in range(ax0 + 24, ax1, 44):
                ad.line([(px, by0), (px, by0 + 34)], fill=(64, 56, 48), width=3)
            ad.line([(ax0 - 6, by0), (ax1 + 6, by0)], fill=(48, 42, 38), width=4)

        # Horizontal accent groove between floors
        ad.rectangle([0, y1 - 6, w, y1], fill=(176, 162, 138))

    add_subtle_grain(albedo, 203, 5)
    albedo.save(OUT_DIR / "facade_residential_gulf_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(1.4)).save(OUT_DIR / "facade_residential_gulf_emission.png")


def gen_villa_stucco():
    """1024x1024 = 2 villas wide x 2 stories (16m x 8.5m tile). Cream Gulf stucco + wood louvers."""
    w, h = 1024, 1024
    rng = random.Random(303)
    albedo = Image.new("RGB", (w, h), (236, 227, 210))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    # Top stone coping & warm plaster base skirt
    ad.rectangle([0, 0, w, 36], fill=(208, 194, 170))
    ad.rectangle([0, 36, w, 46], fill=(166, 152, 130))
    ad.rectangle([0, h - 96, w, h], fill=(188, 172, 148))
    ad.line([(0, h - 96), (w, h - 96)], fill=(142, 128, 106), width=4)
    # Mid-floor architectural belt
    ad.rectangle([0, h // 2 - 18, w, h // 2 + 12], fill=(214, 200, 178))
    ad.line([(0, h // 2 + 12), (w, h // 2 + 12)], fill=(154, 138, 114), width=4)

    # Vertical cedar wood louver screen accent panels
    for sx in (64, 576):
        ad.rectangle([sx, 86, sx + 96, h // 2 - 28], fill=(138, 92, 54))
        for lx in range(sx + 8, sx + 92, 12):
            ad.rectangle([lx, 86, lx + 5, h // 2 - 28], fill=(168, 116, 70))
            ad.line([(lx + 6, 86), (lx + 6, h // 2 - 28)], fill=(86, 56, 32), width=2)

    # Arched upper & tall ground windows
    win_specs = [
        (210, 118, 410, 420, True),
        (710, 118, 910, 420, True),
        (110, 580, 310, 880, False),
        (360, 580, 465, 928, False),  # warm wooden entry door
        (610, 580, 810, 880, False),
        (850, 620, 960, 860, False),
    ]
    for idx, (x0, y0, x1, y1, arched) in enumerate(win_specs):
        if idx == 3:
            # Carved dark walnut entrance door with limestone surround
            ad.rectangle([x0 - 12, y0 - 10, x1 + 12, y1 + 8], fill=(208, 195, 174))
            ad.rectangle([x0, y0, x1, y1], fill=(92, 58, 34))
            ad.rectangle([x0 + 12, y0 + 18, x1 - 12, y1 - 14], outline=(62, 38, 22), width=5)
            ad.ellipse([x1 - 24, (y0 + y1) // 2 - 6, x1 - 14, (y0 + y1) // 2 + 4], fill=(214, 178, 96))
            continue
        if arched:
            r = (x1 - x0) // 2
            arch_cy = y0 + r // 2
            # Clean curved surround + recessed glass arch
            ad.rectangle([x0 - 12, arch_cy, x1 + 12, y1 + 8], fill=(208, 195, 174))
            ad.pieslice([x0 - 12, y0 - 12, x1 + 12, y0 + 2 * r - 12], 180, 360, fill=(208, 195, 174))
            draw_vertical_gradient(ad, x0, arch_cy, x1, y1, (48, 72, 92), (24, 38, 52))
            ad.pieslice([x0, y0, x1, y0 + 2 * r], 180, 360, fill=(52, 78, 98))
            ad.arc([x0, y0, x1, y0 + 2 * r], 180, 360, fill=(58, 48, 38), width=7)
            ad.line([(x0, arch_cy), (x0, y1)], fill=(58, 48, 38), width=7)
            ad.line([(x1, arch_cy), (x1, y1)], fill=(58, 48, 38), width=7)
            ad.line([(x0, y1), (x1, y1)], fill=(58, 48, 38), width=7)
        else:
            ad.rectangle([x0 - 12, y0 - 10, x1 + 12, y1 + 8], fill=(208, 195, 174))
            draw_vertical_gradient(ad, x0, y0, x1, y1, (48, 72, 92), (24, 38, 52))
            ad.rectangle([x0, y0, x1, y1], outline=(58, 48, 38), width=7)
        mx = (x0 + x1) // 2
        ad.line([(mx, y0 + (4 if arched else 0)), (mx, y1)], fill=(58, 48, 38), width=6)
        ad.line([(x0, (y0 + y1) // 2), (x1, (y0 + y1) // 2)], fill=(58, 48, 38), width=5)

        if rng.random() < 0.48:
            ec = (248, 200, 128)
            ed.rectangle([x0 + 10, (y0 + (x1 - x0) // 4) if arched else y0 + 10, x1 - 10, y1 - 10], fill=ec)
            ed.line([(mx, y0 + 6), (mx, y1 - 6)], fill=(15, 10, 6), width=6)

    add_subtle_grain(albedo, 304, 6)
    albedo.save(OUT_DIR / "facade_villa_stucco_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(1.5)).save(OUT_DIR / "facade_villa_stucco_emission.png")


def gen_retail_shopfront():
    """1024x512 = 16m x 6m ground-floor luxury retail arcade & cafe storefronts."""
    w, h = 1024, 512
    rng = random.Random(404)
    albedo = Image.new("RGB", (w, h), (218, 208, 190))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    # Upper stone fascia + granite plinth base
    ad.rectangle([0, 0, w, 120], fill=(224, 214, 196))
    ad.rectangle([0, 120, w, 134], fill=(70, 62, 54))
    ad.rectangle([0, h - 42, w, h], fill=(120, 116, 110))

    shops = [
        (32, 316, (28, 62, 78), (242, 202, 132)),     # Navy boutique
        (356, 668, (32, 74, 56), (248, 206, 136)),    # Emerald cafe
        (708, 992, (112, 54, 44), (246, 194, 122)),   # Terracotta bistro
    ]
    for x0, x1, awning, glow in shops:
        # Stone columns flanking storefront
        ad.rectangle([x0 - 32, 0, x0, h], fill=(214, 202, 182))
        ad.rectangle([x1, 0, x1 + 32, h], fill=(214, 202, 182))
        # Subtle signage band (clean geometric bar, zero messy text)
        ad.rectangle([x0 + 18, 42, x1 - 18, 98], fill=awning)
        ad.rectangle([x0 + 18, 42, x1 - 18, 98], outline=(196, 174, 118), width=3)
        ad.rectangle([x0 + 68, 64, x1 - 68, 76], fill=(238, 224, 190))
        ed.rectangle([x0 + 68, 64, x1 - 68, 76], fill=(244, 220, 168))

        # Fabric awning overhang
        ad.polygon([(x0 - 6, 134), (x1 + 6, 134), (x1 + 14, 196), (x0 - 14, 196)], fill=awning)
        for sx in range(x0, x1, 32):
            ad.line([(sx, 134), (sx, 196)], fill=clamp_rgb(awning[0] + 18, awning[1] + 18, awning[2] + 18), width=4)
        # Soft drop shadow below awning
        draw_vertical_gradient(ad, x0, 196, x1, 228, (30, 34, 40), (68, 74, 80))

        # Large display glass window with warm backlit interior
        wy0, wy1 = 198, h - 46
        draw_vertical_gradient(ad, x0 + 6, wy0, x1 - 6, wy1, (168, 138, 96), (62, 54, 46))
        # Shelving / display hints inside shopfront
        ad.rectangle([x0 + 36, wy0 + 70, x1 - 36, wy1 - 24], fill=(92, 78, 60))
        ad.rectangle([x0 + 52, wy0 + 96, x1 - 52, wy0 + 108], fill=(224, 206, 168))
        ad.rectangle([x0 + 52, wy0 + 148, x1 - 52, wy0 + 160], fill=(214, 196, 158))
        # Glass mullions & door frame
        ad.rectangle([x0 + 6, wy0, x1 - 6, wy1], outline=(46, 42, 38), width=7)
        for mx in (x0 + (x1 - x0) // 3, x0 + 2 * (x1 - x0) // 3):
            ad.line([(mx, wy0), (mx, wy1)], fill=(46, 42, 38), width=6)
        # Warm evening glow inside shop
        draw_vertical_gradient(ed, x0 + 12, wy0 + 12, x1 - 12, wy1 - 12, glow, (92, 68, 42))
        ed.line([(x0 + (x1 - x0) // 3, wy0), (x0 + (x1 - x0) // 3, wy1)], fill=(0, 0, 0), width=7)
        ed.line([(x0 + 2 * (x1 - x0) // 3, wy0), (x0 + 2 * (x1 - x0) // 3, wy1)], fill=(0, 0, 0), width=7)

    add_subtle_grain(albedo, 405, 4)
    albedo.save(OUT_DIR / "facade_retail_shopfront_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(1.2)).save(OUT_DIR / "facade_retail_shopfront_emission.png")


def gen_parking_deck():
    """1024x512 multi-story architectural concrete parking deck."""
    w, h = 1024, 512
    albedo = Image.new("RGB", (w, h), (168, 166, 160))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    floors = 4
    fh = h // floors
    for f in range(floors):
        y0 = f * fh
        y1 = (f + 1) * fh
        # Concrete slab parapet
        ad.rectangle([0, y0, w, y0 + 54], fill=(192, 188, 178))
        ad.line([(0, y0 + 54), (w, y0 + 54)], fill=(120, 116, 108), width=3)
        # Recessed shaded parking interior bay
        draw_vertical_gradient(ad, 0, y0 + 54, w, y1, (48, 52, 58), (84, 86, 88))
        # Structural concrete columns
        for cx in range(0, w, 128):
            ad.rectangle([cx, y0, cx + 22, y1], fill=(182, 178, 170))
            ad.line([(cx + 22, y0), (cx + 22, y1)], fill=(102, 100, 96), width=2)
        # Safety wire cables
        for cy in (y0 + 78, y0 + 96, y0 + 114):
            ad.line([(0, cy), (w, cy)], fill=(138, 140, 142), width=2)
        # Subtle warm interior fluorescent light strips
        for cx in range(44, w, 128):
            ad.rectangle([cx, y0 + 58, cx + 56, y0 + 65], fill=(224, 210, 176))
            ed.rectangle([cx, y0 + 58, cx + 56, y0 + 65], fill=(238, 206, 148))

    add_subtle_grain(albedo, 505, 5)
    albedo.save(OUT_DIR / "facade_parking_deck_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(2.0)).save(OUT_DIR / "facade_parking_deck_emission.png")


def gen_skyline_hlod3():
    """512x1024 distant skyscraper glass grid blended into warm desert atmospheric haze at bottom."""
    w, h = 512, 1024
    rng = random.Random(606)
    albedo = Image.new("RGB", (w, h), (132, 152, 176))
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    ad = ImageDraw.Draw(albedo)
    ed = ImageDraw.Draw(emit)

    haze_bot = (196, 204, 214)  # matches sunlit horizon haze
    draw_vertical_gradient(ad, 0, 0, w, h, (92, 118, 148), haze_bot)

    cols, rows = 16, 48
    cw, rh = w // cols, h // rows
    for r in range(rows):
        y0 = r * rh
        y1 = y0 + rh - 3
        fade = r / float(rows)  # 0 top -> 1 bottom (more hazy near ground)
        floor_lit = rng.random() < 0.35
        for c in range(cols):
            x0 = c * cw + 3
            x1 = x0 + cw - 6
            pane = lerp_rgb((66, 92, 120), haze_bot, fade * 0.72)
            ad.rectangle([x0, y0 + 2, x1, y1], fill=pane)
            if floor_lit and fade < 0.85 and rng.random() < 0.45:
                k = 1.0 - fade * 0.85
                warm = rng.random() < 0.72
                ec = (int(240 * k), int(202 * k), int(136 * k)) if warm else (int(165 * k), int(204 * k), int(242 * k))
                ed.rectangle([x0 + 1, y0 + 3, x1 - 1, y1 - 1], fill=ec)

    albedo.save(OUT_DIR / "skyline_hlod3_albedo.png")
    emit.filter(ImageFilter.GaussianBlur(0.8)).save(OUT_DIR / "skyline_hlod3_emission.png")


def gen_desert_sand():
    """512x512 seamless wind-rippled Arabian desert sand micro-detail."""
    w, h = 512, 512
    rng = random.Random(707)
    img = Image.new("RGB", (w, h))
    px = img.load()
    # Two periodic sine wave families -> guaranteed seamless across 0..512!
    for y in range(h):
        vy = y / float(h)
        for x in range(w):
            vx = x / float(w)
            rip1 = math.sin((vx * 6.0 + vy * 2.0) * math.tau + math.sin(vy * 3.0 * math.tau) * 0.5)
            rip2 = math.sin((vx * 14.0 - vy * 4.0) * math.tau) * 0.35
            macro = math.sin((vx * 2.0 + vy * 2.0) * math.tau) * 0.4
            val = (rip1 * 0.65 + rip2 + macro) * 8.0 + rng.uniform(-3.0, 3.0)
            px[x, y] = clamp_rgb(206 + val, 186 + val * 0.92, 154 + val * 0.80)
    img = img.filter(ImageFilter.GaussianBlur(0.6))
    img.save(OUT_DIR / "desert_sand_albedo.png")


def gen_contact_shadow():
    """256x256 RGBA soft feathered vehicle/player contact shadow."""
    w, h = 256, 256
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        ny = (y - h * 0.5) / (h * 0.46)
        for x in range(w):
            nx = (x - w * 0.5) / (w * 0.42)
            # Rounded-rectangle-like squircle distance matches car footprint nicely
            d = (abs(nx) ** 2.6 + abs(ny) ** 2.4) ** (1.0 / 2.5)
            a = max(0.0, 1.0 - d)
            alpha = int(min(255, (a ** 1.65) * 165))
            px[x, y] = (14, 16, 22, alpha)
    img = img.filter(ImageFilter.GaussianBlur(3.0))
    img.save(OUT_DIR / "contact_shadow.png")


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    write_folder_meta(OUT_DIR)

    gen_glass_tower()
    gen_residential_gulf()
    gen_villa_stucco()
    gen_retail_shopfront()
    gen_parking_deck()
    gen_skyline_hlod3()
    gen_desert_sand()
    gen_contact_shadow()

    specs = [
        ("facade_glass_tower_albedo.png", 1024, False),
        ("facade_glass_tower_emission.png", 1024, False),
        ("facade_residential_gulf_albedo.png", 1024, False),
        ("facade_residential_gulf_emission.png", 1024, False),
        ("facade_villa_stucco_albedo.png", 1024, False),
        ("facade_villa_stucco_emission.png", 1024, False),
        ("facade_retail_shopfront_albedo.png", 1024, False),
        ("facade_retail_shopfront_emission.png", 1024, False),
        ("facade_parking_deck_albedo.png", 1024, False),
        ("facade_parking_deck_emission.png", 1024, False),
        ("skyline_hlod3_albedo.png", 512, False),
        ("skyline_hlod3_emission.png", 512, False),
        ("desert_sand_albedo.png", 512, False),
        ("contact_shadow.png", 256, True),
    ]
    for fn, sz, alpha in specs:
        p = OUT_DIR / fn
        assert p.exists(), f"Missing {p}"
        write_texture_meta(p, max_size=sz, alpha_is_transparency=alpha)
        print(f"OK {p} ({p.stat().st_size // 1024} KB)")


if __name__ == "__main__":
    main()
