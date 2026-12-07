"""
Generates 8 seamless 512x512 stylized grayscale-tintable textures (T_AP_*.png)
for Jam/Matte materials under Assets/_JamKit/AssetPack/Textures/.

Pure Python standard library (zlib + struct + math) - zero external dependencies!
Every texture is strictly tileable (periodic in X and Y) and centered around
0.78..1.00 neutral luminance so Jam/Matte _BaseColor tints them cleanly to any Palette.
"""

import math
import os
import struct
import zlib

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Textures")
)
SIZE = 512


def write_png_rgb(path, width, height, pixels_rgb):
    """Writes an uncompressed-filter RGB PNG file from flat bytearray (width*height*3)."""
    def chunk(tag, data):
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    raw = bytearray()
    stride = width * 3
    for y in range(height):
        raw.append(0)  # filter type 0 (None)
        row_start = y * stride
        raw.extend(pixels_rgb[row_start : row_start + stride])

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", ihdr)
    png += chunk(b"IDAT", zlib.compress(bytes(raw), level=6))
    png += chunk(b"IEND", b"")

    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)
    print(f"TEXTURE: {path} ({width}x{height}, {len(png)} bytes)")


def hash2d(ix, iy, seed=0):
    n = (ix * 374761393 + iy * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFFFF) / float(0x1000000)


def tile_value_noise(u, v, period, seed=0):
    """Bilinear tileable value noise on [0,1) x [0,1) with integer wrap period."""
    fx = u * period
    fy = v * period
    ix = int(math.floor(fx))
    iy = int(math.floor(fy))
    tx = fx - ix
    ty = fy - iy
    tx = tx * tx * (3.0 - 2.0 * tx)
    ty = ty * ty * (3.0 - 2.0 * ty)
    x0 = ix % period
    y0 = iy % period
    x1 = (x0 + 1) % period
    y1 = (y0 + 1) % period
    c00 = hash2d(x0, y0, seed)
    c10 = hash2d(x1, y0, seed)
    c01 = hash2d(x0, y1, seed)
    c11 = hash2d(x1, y1, seed)
    a = c00 + (c10 - c00) * tx
    b = c01 + (c11 - c01) * tx
    return a + (b - a) * ty


def fbm_tile(u, v, base_period=8, octaves=3, seed=1):
    total = 0.0
    amp = 0.55
    norm = 0.0
    p = base_period
    for o in range(octaves):
        total += tile_value_noise(u, v, p, seed + o * 17) * amp
        norm += amp
        amp *= 0.5
        p *= 2
    return total / norm


def render_grayscale(name, fn):
    buf = bytearray(SIZE * SIZE * 3)
    inv = 1.0 / SIZE
    idx = 0
    for y in range(SIZE):
        v = y * inv
        for x in range(SIZE):
            u = x * inv
            val = fn(u, v)
            c = max(0, min(255, int(round(val * 255.0))))
            buf[idx] = c
            buf[idx + 1] = c
            buf[idx + 2] = c
            idx += 3
    write_png_rgb(os.path.join(OUT_DIR, f"{name}.png"), SIZE, SIZE, buf)


def tex_concrete_panel(u, v):
    # 2x2 architectural concrete slabs with subtle recessed seams & tie-rod dots
    n = fbm_tile(u, v, 8, 3, seed=11)
    base = 0.86 + (n - 0.5) * 0.14
    lu = (u * 2.0) % 1.0
    lv = (v * 2.0) % 1.0
    seam = min(lu, 1.0 - lu, lv, 1.0 - lv)
    if seam < 0.018:
        base *= 0.66
    elif seam < 0.032:
        base *= 1.05
    # Tie-rod dimples
    for cx in (0.20, 0.80):
        for cy in (0.22, 0.78):
            d = math.hypot(lu - cx, lv - cy)
            if d < 0.025:
                base *= 0.74
            elif d < 0.035:
                base *= 1.04
    return base


def tex_metal_plate(u, v):
    # Brushed industrial riveted metal panels
    brush = tile_value_noise(u, v * 0.25, 32, seed=21) * 0.07 + tile_value_noise(u, v, 8, seed=22) * 0.06
    base = 0.87 + (brush - 0.065)
    lu = (u * 2.0) % 1.0
    lv = (v * 2.0) % 1.0
    seam = min(lu, 1.0 - lu, lv, 1.0 - lv)
    if seam < 0.015:
        base *= 0.62
    elif seam < 0.035:
        base *= 1.06
    # Corner rivets
    for cx in (0.09, 0.50, 0.91):
        for cy in (0.09, 0.91):
            d = math.hypot(lu - cx, lv - cy)
            if d < 0.022:
                base = min(1.0, base * 1.10)
            elif d < 0.032:
                base *= 0.78
    return base


def tex_brick_wall(u, v):
    # Stylized running-bond masonry bricks (4 cols x 8 rows)
    rows = 8.0
    cols = 4.0
    rv = v * rows
    ri = int(math.floor(rv))
    fv = rv - ri
    offset = 0.5 if (ri % 2 == 1) else 0.0
    ru = (u * cols + offset) % cols
    ci = int(math.floor(ru))
    fu = ru - ci
    # Mortar gap
    if fv < 0.11 or fu < 0.055:
        return 0.62 + (tile_value_noise(u, v, 32, seed=31) - 0.5) * 0.06
    # Per-brick shade + subtle surface grain
    brick_tone = 0.84 + (hash2d(ci, ri, 33) - 0.5) * 0.16
    grain = (fbm_tile(u, v, 16, 2, seed=35) - 0.5) * 0.08
    # Top-left highlight bevel
    bevel = 0.04 if (fv > 0.86 or fu > 0.92) else (-0.03 if (fv < 0.18 or fu < 0.10) else 0.0)
    return brick_tone + grain + bevel


def tex_wood_planks(u, v):
    # Horizontal wooden planks (6 planks high, staggered vertical joints)
    planks = 6.0
    pv = v * planks
    pi = int(math.floor(pv))
    fv = pv - pi
    joint_off = hash2d(pi, 0, 41)
    pu = (u * 2.0 + joint_off) % 1.0
    # Plank seams
    if fv < 0.045 or pu < 0.014:
        return 0.58
    # Wood grain streaks stretched horizontally
    grain = tile_value_noise(u * 0.5, v * 4.0, 16, seed=43) * 0.12 + math.sin((v * 24.0 + tile_value_noise(u, v, 8, seed=44) * 1.8) * math.pi) * 0.03
    plank_shade = 0.85 + (hash2d(pi, int(math.floor((u * 2.0 + joint_off))) % 2, 45) - 0.5) * 0.14
    return plank_shade + (grain - 0.06)


def tex_grate_floor(u, v):
    # Industrial diamond-tread grated floor tiles
    tu = (u * 8.0) % 1.0
    tv = (v * 8.0) % 1.0
    # Alternating diamond ribs
    ci = int(math.floor(u * 8.0)) + int(math.floor(v * 8.0))
    dx = tu - 0.5
    dy = tv - 0.5
    if ci % 2 == 0:
        d1 = abs(dx + dy) * 0.707
        d2 = abs(dx - dy) * 0.707
    else:
        d1 = abs(dx - dy) * 0.707
        d2 = abs(dx + dy) * 0.707
    base = 0.80 + (tile_value_noise(u, v, 16, seed=51) - 0.5) * 0.06
    if d1 < 0.10 and d2 < 0.34:
        base = 0.97
    elif d1 < 0.14 and d2 < 0.37:
        base = 0.68
    # Outer tile seam (2x2)
    lu = (u * 2.0) % 1.0
    lv = (v * 2.0) % 1.0
    if min(lu, 1.0 - lu, lv, 1.0 - lv) < 0.016:
        base *= 0.65
    return base


def tex_hazard_stripes(u, v):
    # Crisp seamless diagonal hazard stripes (4 stripes per tile)
    s = ((u + v) * 4.0) % 1.0
    grain = (tile_value_noise(u, v, 16, seed=61) - 0.5) * 0.06
    if s < 0.48:
        return 0.96 + grain
    elif s < 0.52 or s > 0.96:
        return 0.60 + grain
    else:
        return 0.34 + grain


def tex_corrugated_metal(u, v):
    # Vertical corrugated sheet metal ribs (12 ribs per meter)
    wave = 0.5 + 0.5 * math.sin(u * 12.0 * 2.0 * math.pi)
    noise = (fbm_tile(u, v, 16, 2, seed=71) - 0.5) * 0.08
    base = 0.72 + wave * 0.25 + noise
    # Horizontal lap seam
    lv = (v * 2.0) % 1.0
    if lv < 0.018:
        base *= 0.72
    return base


def tex_floor_tiles(u, v):
    # Clean stylized 4x4 architectural floor tiles
    tu = (u * 4.0) % 1.0
    tv = (v * 4.0) % 1.0
    ci = int(math.floor(u * 4.0))
    ri = int(math.floor(v * 4.0))
    grout = min(tu, 1.0 - tu, tv, 1.0 - tv)
    if grout < 0.032:
        return 0.64
    tone = 0.88 + (hash2d(ci, ri, 81) - 0.5) * 0.09
    speckle = (fbm_tile(u, v, 16, 2, seed=83) - 0.5) * 0.08
    bevel = 0.04 if grout < 0.065 else 0.0
    return tone + speckle + bevel


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    render_grayscale("T_AP_BetonPanel", tex_concrete_panel)
    render_grayscale("T_AP_MetalPlaka", tex_metal_plate)
    render_grayscale("T_AP_TuglaDuvar", tex_brick_wall)
    render_grayscale("T_AP_AhsapTahta", tex_wood_planks)
    render_grayscale("T_AP_IzgaraZemin", tex_grate_floor)
    render_grayscale("T_AP_TehlikeSeridi", tex_hazard_stripes)
    render_grayscale("T_AP_OlukluSac", tex_corrugated_metal)
    render_grayscale("T_AP_ZeminKaro", tex_floor_tiles)
    print("TEXTURES COMPLETE: 8 seamless 512x512 Jam/Matte-ready PNGs generated.")


if __name__ == "__main__":
    main()
