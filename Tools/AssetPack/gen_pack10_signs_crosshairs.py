"""
Pack 10:
- 8 Stylized SDF Anti-Aliased FPS Crosshair, Hitmarker & Damage-Arc UI Sprites (256x256 RGBA)
  -> Assets/_JamKit/AssetPack/UI/UI_Nisangah_*.png & UI_Hasar_Yon.png
- 12 Bold Graphic-Novel Architectural Wayfinding & Hazard Wall Sign Textures (512x512 RGB)
  -> Assets/_JamKit/AssetPack/Signs/T_SGN_*.png
  (Portal 2 / Mirror's Edge / Signalis inspired architectural stencils — zero sloppy text,
   pure crisp geometric vector SDF graphics that tint cleanly with Jam/Matte or stand out!)

Pure Python standard library (math + struct + zlib) - zero external dependencies.
"""

import math
import os
import struct
import zlib

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
UI_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "UI"))
SIGN_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Signs"))


def write_png(path, w, h, data, rgba=True):
    def chunk(tag, b):
        return struct.pack(">I", len(b)) + tag + b + struct.pack(">I", zlib.crc32(tag + b) & 0xFFFFFFFF)

    channels = 4 if rgba else 3
    color_type = 6 if rgba else 2
    stride = w * channels
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        raw.extend(data[y * stride : (y + 1) * stride])
    ihdr = struct.pack(">IIBBBBB", w, h, 8, color_type, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(bytes(raw), 6)) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)
    print(f"PNG: {path} ({w}x{h}, {len(png)} bytes)")


def sd_circle(x, y, cx, cy, r):
    return math.hypot(x - cx, y - cy) - r


def sd_box(x, y, cx, cy, hx, hy, r=0.0):
    dx = abs(x - cx) - (hx - r)
    dy = abs(y - cy) - (hy - r)
    return math.hypot(max(dx, 0.0), max(dy, 0.0)) + min(max(dx, dy), 0.0) - r


def sd_segment(x, y, ax, ay, bx, by, r):
    pax, pay = x - ax, y - ay
    bax, bay = bx - ax, by - ay
    h = max(0.0, min(1.0, (pax * bax + pay * bay) / max(1e-6, bax * bax + bay * bay)))
    return math.hypot(pax - bax * h, pay - bay * h) - r


def sd_triangle(x, y, ax, ay, bx, by, cx, cy):
    def edge(px, py, x1, y1, x2, y2):
        ex, ey = x2 - x1, y2 - y1
        wx, wy = px - x1, py - y1
        t = max(0.0, min(1.0, (wx * ex + wy * ey) / max(1e-6, ex * ex + ey * ey)))
        return math.hypot(wx - ex * t, wy - ey * t), ex * wy - ey * wx
    d1, s1 = edge(x, y, ax, ay, bx, by)
    d2, s2 = edge(x, y, bx, by, cx, cy)
    d3, s3 = edge(x, y, cx, cy, ax, ay)
    inside = (s1 >= 0 and s2 >= 0 and s3 >= 0) or (s1 <= 0 and s2 <= 0 and s3 <= 0)
    return -min(d1, d2, d3) if inside else min(d1, d2, d3)


def op_u(*vals):
    return min(vals)


def op_sub(a, b):
    return max(a, -b)


# ---------------- 8 FPS CROSSHAIRS, HITMARKERS & DAMAGE ARC (256x256 RGBA) ----------------

def render_ui(name, sdf_fn):
    sz = 256
    buf = bytearray(sz * sz * 4)
    aa = 2.2 / sz
    outline = 0.024
    idx = 0
    for py in range(sz):
        y = 1.0 - (py + 0.5) * (2.0 / sz)
        for px in range(sz):
            x = (px + 0.5) * (2.0 / sz) - 1.0
            d = sdf_fn(x, y)
            fa = max(0.0, min(1.0, 0.5 - d / aa))
            ra = max(0.0, min(1.0, 0.5 - (d - outline) / aa))
            oa = max(fa, ra * 0.60)
            if oa > 0.001:
                t = max(0.0, min(1.0, fa / max(1e-4, oa)))
                c = int(round(20 + 235 * t))
                buf[idx] = c
                buf[idx + 1] = c
                buf[idx + 2] = c
                buf[idx + 3] = int(round(oa * 255.0))
            idx += 4
    write_png(os.path.join(UI_DIR, f"{name}.png"), sz, sz, buf, rgba=True)


def ch_dot(x, y):
    dot = sd_circle(x, y, 0, 0, 0.09)
    l = op_u(sd_box(x, y, -0.34, 0, 0.035, 0.16), sd_box(x, y, -0.29, 0.145, 0.06, 0.03), sd_box(x, y, -0.29, -0.145, 0.06, 0.03))
    r = op_u(sd_box(x, y, 0.34, 0, 0.035, 0.16), sd_box(x, y, 0.29, 0.145, 0.06, 0.03), sd_box(x, y, 0.29, -0.145, 0.06, 0.03))
    return op_u(dot, l, r)


def ch_cross(x, y):
    return op_u(
        sd_circle(x, y, 0, 0, 0.045),
        sd_box(x, y, 0, 0.34, 0.032, 0.16, 0.01),
        sd_box(x, y, 0, -0.34, 0.032, 0.16, 0.01),
        sd_box(x, y, 0.34, 0, 0.16, 0.032, 0.01),
        sd_box(x, y, -0.34, 0, 0.16, 0.032, 0.01),
    )


def ch_shotgun(x, y):
    ring = abs(sd_circle(x, y, 0, 0, 0.52)) - 0.035
    cut = op_u(sd_box(x, y, 0, 0, 0.14, 0.70), sd_box(x, y, 0, 0, 0.70, 0.14))
    return op_u(op_sub(ring, cut), sd_circle(x, y, 0, 0, 0.045))


def ch_sniper(x, y):
    chev = op_u(sd_segment(x, y, -0.16, -0.12, 0.0, 0.02, 0.026), sd_segment(x, y, 0.16, -0.12, 0.0, 0.02, 0.026))
    ticks = op_u(
        sd_box(x, y, -0.52, 0.0, 0.22, 0.018),
        sd_box(x, y, 0.52, 0.0, 0.22, 0.018),
        sd_box(x, y, 0.0, -0.46, 0.018, 0.24),
        sd_box(x, y, 0.0, -0.32, 0.09, 0.016),
        sd_box(x, y, 0.0, -0.50, 0.06, 0.016),
    )
    return op_u(chev, ticks)


def ch_rocket(x, y):
    return op_u(
        sd_circle(x, y, 0, 0, 0.05),
        sd_box(x, y, -0.46, 0, 0.035, 0.24),
        sd_box(x, y, 0.46, 0, 0.035, 0.24),
        sd_box(x, y, -0.38, 0.22, 0.10, 0.03),
        sd_box(x, y, -0.38, -0.22, 0.10, 0.03),
        sd_box(x, y, 0.38, 0.22, 0.10, 0.03),
        sd_box(x, y, 0.38, -0.22, 0.10, 0.03),
        sd_box(x, y, 0, -0.34, 0.18, 0.025),
        sd_box(x, y, 0, -0.52, 0.11, 0.025),
    )


def ch_hitmarker(x, y):
    return op_u(
        sd_segment(x, y, 0.16, 0.16, 0.52, 0.52, 0.042),
        sd_segment(x, y, -0.16, 0.16, -0.52, 0.52, 0.042),
        sd_segment(x, y, 0.16, -0.16, 0.52, -0.52, 0.042),
        sd_segment(x, y, -0.16, -0.16, -0.52, -0.52, 0.042),
    )


def ch_headshot_hitmarker(x, y):
    base = ch_hitmarker(x, y)
    outer = op_u(
        sd_segment(x, y, 0.56, 0.56, 0.74, 0.74, 0.034),
        sd_segment(x, y, -0.56, 0.56, -0.74, 0.74, 0.034),
        sd_segment(x, y, 0.56, -0.56, 0.74, -0.74, 0.034),
        sd_segment(x, y, -0.56, -0.56, -0.74, -0.74, 0.034),
        abs(sd_circle(x, y, 0, 0, 0.26)) - 0.028,
    )
    return op_u(base, outer)


def ch_damage_arc(x, y):
    # Bold curved directional warning chevron arc at top (+Y)
    r = math.hypot(x, y + 0.10)
    ang = abs(math.atan2(x, y + 0.10))
    arc = max(abs(r - 0.72) - 0.075, (ang - 0.62) * 0.72)
    tip = sd_triangle(x, y, -0.14, 0.64, 0.14, 0.64, 0.0, 0.86) - 0.02
    return op_u(arc, tip)


# ---------------- 12 BOLD GRAPHIC-NOVEL WAYFINDING SIGN TEXTURES (512x512 RGB) ----------------

def render_sign(name, bg_rgb, fg_rgb, acc_rgb, symbol_fn, accent_fn=None, hazard_bar=False):
    sz = 512
    buf = bytearray(sz * sz * 3)
    aa = 2.5 / sz
    idx = 0
    for py in range(sz):
        y = 1.0 - (py + 0.5) * (2.0 / sz)
        for px in range(sz):
            x = (px + 0.5) * (2.0 / sz) - 1.0
            # Outer architectural bevel frame border
            border = max(abs(x), abs(y))
            r, g, b = bg_rgb
            if border > 0.91:
                r, g, b = (34, 42, 48)
            elif border > 0.86:
                r, g, b = acc_rgb

            # Optional bottom hazard chevron bar
            if hazard_bar and -0.86 < y < -0.64 and abs(x) < 0.86:
                stripe = ((x + y) * 5.0) % 1.0
                r, g, b = acc_rgb if stripe < 0.5 else (32, 38, 44)

            if accent_fn is not None:
                da = accent_fn(x, y)
                ta = max(0.0, min(1.0, 0.5 - da / aa))
                if ta > 0.0:
                    r = int(round(r + (acc_rgb[0] - r) * ta))
                    g = int(round(g + (acc_rgb[1] - g) * ta))
                    b = int(round(b + (acc_rgb[2] - b) * ta))

            ds = symbol_fn(x, y)
            ts = max(0.0, min(1.0, 0.5 - ds / aa))
            if ts > 0.0:
                r = int(round(r + (fg_rgb[0] - r) * ts))
                g = int(round(g + (fg_rgb[1] - g) * ts))
                b = int(round(b + (fg_rgb[2] - b) * ts))

            buf[idx] = r
            buf[idx + 1] = g
            buf[idx + 2] = b
            idx += 3
    write_png(os.path.join(SIGN_DIR, f"{name}.png"), sz, sz, buf, rgba=False)


def sym_arrow_right(x, y):
    shaft = sd_box(x, y, -0.14, 0.0, 0.44, 0.16, 0.02)
    head = sd_triangle(x, y, 0.12, 0.44, 0.12, -0.44, 0.64, 0.0) - 0.02
    return op_u(shaft, head)


def sym_arrow_left(x, y):
    return sym_arrow_right(-x, y)


def sym_arrow_up(x, y):
    return sym_arrow_right(y, -x)


def sym_exit(x, y):
    # Architectural open doorway + bold exit arrow
    frame = op_sub(sd_box(x, y, -0.26, 0.06, 0.30, 0.46, 0.03), sd_box(x, y, -0.26, -0.02, 0.18, 0.38, 0.02))
    arrow = op_u(sd_box(x, y, 0.14, 0.06, 0.24, 0.10, 0.02), sd_triangle(x, y, 0.26, 0.28, 0.26, -0.16, 0.60, 0.06))
    return op_u(frame, arrow)


def sym_voltage(x, y):
    # Bold lightning bolt inside warning triangle
    b1 = sd_segment(x, y, 0.08, 0.34, -0.14, 0.02, 0.07)
    b2 = sd_segment(x, y, -0.14, 0.02, 0.12, 0.02, 0.06)
    b3 = sd_segment(x, y, 0.12, 0.02, -0.10, -0.34, 0.07)
    return op_u(b1, b2, b3)


def acc_warn_triangle(x, y):
    outer = sd_triangle(x, y, -0.68, -0.46, 0.68, -0.46, 0.0, 0.68) - 0.05
    inner = sd_triangle(x, y, -0.48, -0.34, 0.48, -0.34, 0.0, 0.46) - 0.03
    return op_sub(outer, inner)


def sym_restricted(x, y):
    ring = abs(sd_circle(x, y, 0, 0.08, 0.52)) - 0.09
    slash = sd_segment(x, y, -0.38, 0.46, 0.38, -0.30, 0.085)
    return op_u(ring, slash)


def sym_medkit(x, y):
    return op_u(sd_box(x, y, 0, 0.04, 0.48, 0.16, 0.04), sd_box(x, y, 0, 0.04, 0.16, 0.48, 0.04))


def sym_ammo(x, y):
    d = 10.0
    for cx in (-0.34, 0.0, 0.34):
        d = op_u(d, sd_box(x, y, cx, -0.06, 0.10, 0.34, 0.02), sd_circle(x, y, cx, 0.32, 0.10), sd_box(x, y, cx, -0.44, 0.12, 0.04, 0.01))
    return d


def digit_0(x, y, ox):
    return op_sub(sd_box(x, y, ox, 0.06, 0.24, 0.42, 0.08), sd_box(x, y, ox, 0.06, 0.10, 0.28, 0.03))


def digit_1(x, y, ox):
    return op_u(sd_box(x, y, ox + 0.04, 0.06, 0.08, 0.42, 0.02), sd_box(x, y, ox - 0.06, 0.36, 0.12, 0.07, 0.02), sd_box(x, y, ox, -0.30, 0.20, 0.07, 0.02))


def digit_2(x, y, ox):
    return op_u(
        sd_box(x, y, ox, 0.40, 0.22, 0.07, 0.02),
        sd_box(x, y, ox + 0.15, 0.23, 0.07, 0.22, 0.02),
        sd_box(x, y, ox, 0.06, 0.22, 0.07, 0.02),
        sd_box(x, y, ox - 0.15, -0.11, 0.07, 0.22, 0.02),
        sd_box(x, y, ox, -0.29, 0.22, 0.07, 0.02),
    )


def digit_3(x, y, ox):
    return op_u(
        sd_box(x, y, ox, 0.40, 0.22, 0.07, 0.02),
        sd_box(x, y, ox + 0.15, 0.06, 0.07, 0.41, 0.02),
        sd_box(x, y, ox + 0.02, 0.06, 0.18, 0.07, 0.02),
        sd_box(x, y, ox, -0.29, 0.22, 0.07, 0.02),
    )


def sym_target(x, y):
    return op_u(
        abs(sd_circle(x, y, 0, 0.06, 0.44)) - 0.065,
        sd_circle(x, y, 0, 0.06, 0.14),
        sd_box(x, y, 0, 0.56, 0.05, 0.14, 0.01),
        sd_box(x, y, 0, -0.44, 0.05, 0.14, 0.01),
        sd_box(x, y, 0.50, 0.06, 0.14, 0.05, 0.01),
        sd_box(x, y, -0.50, 0.06, 0.14, 0.05, 0.01),
    )


def main():
    os.makedirs(UI_DIR, exist_ok=True)
    os.makedirs(SIGN_DIR, exist_ok=True)

    # 8 Crosshairs & HUD reticles
    for name, fn in [
        ("UI_Nisangah_Nokta", ch_dot),
        ("UI_Nisangah_Arti", ch_cross),
        ("UI_Nisangah_Pompali", ch_shotgun),
        ("UI_Nisangah_Keskin", ch_sniper),
        ("UI_Nisangah_Roket", ch_rocket),
        ("UI_Nisangah_Isabet", ch_hitmarker),
        ("UI_Nisangah_KafaIsabet", ch_headshot_hitmarker),
        ("UI_Hasar_Yon", ch_damage_arc),
    ]:
        render_ui(name, fn)

    # 12 Bold Maket-Cizgi Wayfinding & Hazard Wall Sign Textures (clean harmonious tones!)
    cream = (234, 226, 206)
    dark = (36, 48, 54)
    gold = (224, 182, 82)
    red = (200, 74, 58)
    olive = (118, 146, 94)

    render_sign("T_SGN_Cikis_Ok", dark, cream, olive, sym_exit, hazard_bar=False)
    render_sign("T_SGN_Ok_Sag", cream, dark, gold, sym_arrow_right)
    render_sign("T_SGN_Ok_Sol", cream, dark, gold, sym_arrow_left)
    render_sign("T_SGN_Ok_Yukari", cream, dark, gold, sym_arrow_up)
    render_sign("T_SGN_Tehlike_Voltaj", dark, gold, red, sym_voltage, accent_fn=acc_warn_triangle, hazard_bar=True)
    render_sign("T_SGN_YasakBolge", cream, red, dark, sym_restricted, hazard_bar=True)
    render_sign("T_SGN_Ilkyardim", cream, red, dark, sym_medkit)
    render_sign("T_SGN_Cephane", dark, gold, olive, sym_ammo, hazard_bar=True)
    render_sign("T_SGN_Sektor_01", dark, cream, gold, lambda x, y: op_u(digit_0(x, y, -0.32), digit_1(x, y, 0.30)), hazard_bar=True)
    render_sign("T_SGN_Sektor_02", dark, cream, gold, lambda x, y: op_u(digit_0(x, y, -0.32), digit_2(x, y, 0.30)), hazard_bar=True)
    render_sign("T_SGN_Sektor_03", dark, cream, gold, lambda x, y: op_u(digit_0(x, y, -0.32), digit_3(x, y, 0.30)), hazard_bar=True)
    render_sign("T_SGN_Hedef_Merkez", dark, gold, red, sym_target, hazard_bar=True)
    print("PACK 10 COMPLETE: 8 FPS crosshairs/hitmarkers + 12 bold wayfinding signs generated.")


if __name__ == "__main__":
    main()
