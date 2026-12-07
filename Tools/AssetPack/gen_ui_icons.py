"""
Generates 16 crisp, anti-aliased 256x256 white-on-transparent RGBA UI icons
(UI_Ikon_*.png) under Assets/_JamKit/AssetPack/UI/ for ItemDefinition.icon,
HUD indicators, Objectives, Interaction Prompts and Menus.

White silhouette + subtle dark outer outline so every icon tints cleanly via
Unity UI Image.color (Palette.uiAccent / uiDanger / uiText) and stays readable
on both bright and dark backgrounds!

Pure Python standard library (zlib + struct + math) - zero external dependencies.
"""

import math
import os
import struct
import zlib

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "UI")
)
SIZE = 256


def write_png_rgba(path, width, height, rgba_bytes):
    def chunk(tag, data):
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    raw = bytearray()
    stride = width * 4
    for y in range(height):
        raw.append(0)
        start = y * stride
        raw.extend(rgba_bytes[start : start + stride])

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(bytes(raw), 6)) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)
    print(f"UI ICON: {path} ({width}x{height}, {len(png)} bytes)")


# ---- Signed Distance Field primitives in normalized [-1, +1] space (Y up!) ----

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
        d = math.hypot(wx - ex * t, wy - ey * t)
        s = ex * wy - ey * wx
        return d, s
    d1, s1 = edge(x, y, ax, ay, bx, by)
    d2, s2 = edge(x, y, bx, by, cx, cy)
    d3, s3 = edge(x, y, cx, cy, ax, ay)
    d = min(d1, d2, d3)
    inside = (s1 >= 0 and s2 >= 0 and s3 >= 0) or (s1 <= 0 and s2 <= 0 and s3 <= 0)
    return -d if inside else d


def op_u(*vals):
    return min(vals)


def op_sub(d_base, d_cut):
    return max(d_base, -d_cut)


def render_icon(name, sdf_fn):
    buf = bytearray(SIZE * SIZE * 4)
    aa = 2.4 / SIZE
    outline = 0.045
    idx = 0
    for py in range(SIZE):
        # Flip Y so +Y is up in SDF coordinates
        y = 1.0 - (py + 0.5) * (2.0 / SIZE)
        for px in range(SIZE):
            x = (px + 0.5) * (2.0 / SIZE) - 1.0
            d = sdf_fn(x, y)
            # Crisp white interior + subtle dark shadow rim for readability on any HUD
            fill_a = max(0.0, min(1.0, 0.5 - d / aa))
            rim_a = max(0.0, min(1.0, 0.5 - (d - outline) / aa))
            out_a = max(fill_a, rim_a * 0.55)
            if out_a <= 0.001:
                buf[idx] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0
            else:
                # Blend dark outline (28,32,36) -> crisp white (255,255,255)
                t = fill_a / max(1e-4, out_a)
                t = max(0.0, min(1.0, t))
                r = int(round(28 + (255 - 28) * t))
                g = int(round(32 + (255 - 32) * t))
                b = int(round(36 + (255 - 36) * t))
                a = int(round(out_a * 255.0))
                buf[idx] = r
                buf[idx + 1] = g
                buf[idx + 2] = b
                buf[idx + 3] = a
            idx += 4
    write_png_rgba(os.path.join(OUT_DIR, f"{name}.png"), SIZE, SIZE, buf)


# ---- 16 Stylized Game Jam UI Icons ----

def icon_health(x, y):
    return op_u(sd_box(x, y, 0, 0, 0.68, 0.22, 0.06), sd_box(x, y, 0, 0, 0.22, 0.68, 0.06))


def icon_ammo(x, y):
    # 3 stylized upright cartridges
    d = 10.0
    for cx in (-0.42, 0.0, 0.42):
        body = sd_box(x, y, cx, -0.14, 0.13, 0.44, 0.03)
        tip = sd_circle(x, y, cx, 0.36, 0.13)
        rim = sd_box(x, y, cx, -0.62, 0.15, 0.05, 0.015)
        d = op_u(d, body, tip, rim)
    return d


def icon_shield(x, y):
    top = sd_box(x, y, 0, 0.24, 0.62, 0.44, 0.08)
    bot = sd_triangle(x, y, -0.62, 0.10, 0.62, 0.10, 0.0, -0.76) - 0.04
    base = op_u(top, bot)
    cut = sd_box(x, y, 0, 0.06, 0.44, 0.44, 0.06)
    return op_u(op_sub(base, op_sub(cut, sd_box(x, y, 0, 0.05, 0.12, 0.50, 0.02))), sd_box(x, y, 0, 0.05, 0.34, 0.10, 0.02))


def icon_keycard(x, y):
    card = sd_box(x, y, 0, 0, 0.72, 0.46, 0.08)
    stripe = sd_box(x, y, 0, 0.20, 0.74, 0.09, 0.0)
    chip = sd_box(x, y, -0.34, -0.10, 0.16, 0.13, 0.03)
    hole = sd_box(x, y, 0.34, -0.05, 0.18, 0.05, 0.02)
    hole2 = sd_box(x, y, 0.34, -0.20, 0.18, 0.05, 0.02)
    return op_sub(card, op_u(stripe, chip, hole, hole2))


def icon_battery(x, y):
    body = sd_box(x, y, 0, -0.06, 0.40, 0.58, 0.07)
    inner = sd_box(x, y, 0, -0.06, 0.28, 0.46, 0.04)
    nub = sd_box(x, y, 0, 0.58, 0.18, 0.10, 0.03)
    # Lightning bolt inside
    bolt1 = sd_segment(x, y, 0.08, 0.28, -0.12, -0.02, 0.065)
    bolt2 = sd_segment(x, y, -0.12, -0.02, 0.12, -0.02, 0.055)
    bolt3 = sd_segment(x, y, 0.12, -0.02, -0.08, -0.36, 0.065)
    return op_u(op_sub(body, inner), nub, bolt1, bolt2, bolt3)


def icon_flashlight(x, y):
    # Angled tactical torch + light beam rays
    handle = sd_segment(x, y, -0.58, -0.42, 0.06, 0.14, 0.12)
    head = sd_segment(x, y, 0.02, 0.10, 0.24, 0.30, 0.18)
    r1 = sd_segment(x, y, 0.38, 0.42, 0.66, 0.66, 0.045)
    r2 = sd_segment(x, y, 0.44, 0.18, 0.74, 0.24, 0.045)
    r3 = sd_segment(x, y, 0.16, 0.50, 0.24, 0.78, 0.045)
    return op_u(handle, head, r1, r2, r3)


def icon_grenade(x, y):
    body = sd_box(x, y, 0, -0.14, 0.36, 0.48, 0.24)
    neck = sd_box(x, y, 0, 0.42, 0.14, 0.14, 0.03)
    lever = sd_segment(x, y, 0.08, 0.52, 0.44, 0.18, 0.055)
    ring = abs(sd_circle(x, y, -0.26, 0.50, 0.13)) - 0.04
    cut1 = sd_box(x, y, 0, -0.04, 0.42, 0.035, 0.0)
    cut2 = sd_box(x, y, 0, -0.26, 0.42, 0.035, 0.0)
    return op_u(op_sub(body, op_u(cut1, cut2)), neck, lever, ring)


def icon_warning(x, y):
    tri = sd_triangle(x, y, -0.74, -0.58, 0.74, -0.58, 0.0, 0.72) - 0.06
    excl = sd_box(x, y, 0, 0.06, 0.075, 0.26, 0.04)
    dot = sd_circle(x, y, 0, -0.34, 0.08)
    return op_sub(tri, op_u(excl, dot))


def icon_objective(x, y):
    # Target diamond / tactical waypoint reticle
    ring = abs(sd_circle(x, y, 0, 0, 0.54)) - 0.08
    core = sd_circle(x, y, 0, 0, 0.16)
    t1 = sd_box(x, y, 0, 0.62, 0.06, 0.18, 0.02)
    t2 = sd_box(x, y, 0, -0.62, 0.06, 0.18, 0.02)
    t3 = sd_box(x, y, 0.62, 0, 0.18, 0.06, 0.02)
    t4 = sd_box(x, y, -0.62, 0, 0.18, 0.06, 0.02)
    return op_u(ring, core, t1, t2, t3, t4)


def icon_lock(x, y):
    body = sd_box(x, y, 0, -0.22, 0.50, 0.42, 0.09)
    shackle = op_sub(abs(sd_circle(x, y, 0, 0.24, 0.30)) - 0.08, sd_box(x, y, 0, -0.22, 0.50, 0.42, 0.0))
    keyhole = op_u(sd_circle(x, y, 0, -0.14, 0.10), sd_box(x, y, 0, -0.32, 0.055, 0.14, 0.02))
    return op_u(op_sub(body, keyhole), shackle)


def icon_unlock(x, y):
    body = sd_box(x, y, 0, -0.22, 0.50, 0.42, 0.09)
    shackle = op_sub(abs(sd_circle(x, y, 0.20, 0.30, 0.30)) - 0.08, sd_box(x, y, 0.20, -0.12, 0.46, 0.36, 0.0))
    keyhole = op_u(sd_circle(x, y, 0, -0.14, 0.10), sd_box(x, y, 0, -0.32, 0.055, 0.14, 0.02))
    return op_u(op_sub(body, keyhole), shackle)


def icon_door(x, y):
    frame = op_sub(sd_box(x, y, 0, 0, 0.50, 0.74, 0.05), sd_box(x, y, 0, -0.06, 0.36, 0.64, 0.03))
    leaf = sd_box(x, y, -0.06, -0.04, 0.26, 0.58, 0.03)
    knob = sd_circle(x, y, 0.12, -0.06, 0.06)
    return op_u(frame, op_sub(leaf, knob))


def icon_skull(x, y):
    cranium = sd_circle(x, y, 0, 0.16, 0.52)
    jaw = sd_box(x, y, 0, -0.36, 0.30, 0.28, 0.09)
    base = op_u(cranium, jaw)
    eye_l = sd_circle(x, y, -0.20, 0.12, 0.13)
    eye_r = sd_circle(x, y, 0.20, 0.12, 0.13)
    nose = sd_triangle(x, y, -0.08, -0.18, 0.08, -0.18, 0.0, 0.0)
    t1 = sd_box(x, y, -0.12, -0.54, 0.035, 0.14, 0.0)
    t2 = sd_box(x, y, 0.0, -0.54, 0.035, 0.14, 0.0)
    t3 = sd_box(x, y, 0.12, -0.54, 0.035, 0.14, 0.0)
    return op_sub(base, op_u(eye_l, eye_r, nose, t1, t2, t3))


def icon_interact(x, y):
    # Bold stylized hand / gear-ring action indicator
    outer = abs(sd_circle(x, y, 0, 0, 0.62)) - 0.08
    # Bold letter 'E' inside
    vbar = sd_box(x, y, -0.20, 0, 0.085, 0.36, 0.03)
    tbar = sd_box(x, y, 0.04, 0.28, 0.26, 0.08, 0.03)
    mbar = sd_box(x, y, 0.00, 0.00, 0.22, 0.075, 0.03)
    bbar = sd_box(x, y, 0.04, -0.28, 0.26, 0.08, 0.03)
    return op_u(outer, vbar, tbar, mbar, bbar)


def icon_pistol(x, y):
    slide = sd_box(x, y, 0.06, 0.24, 0.62, 0.16, 0.04)
    grip = sd_segment(x, y, -0.34, 0.12, -0.48, -0.46, 0.13)
    guard = op_sub(sd_box(x, y, -0.06, -0.02, 0.18, 0.14, 0.04), sd_box(x, y, -0.06, -0.02, 0.10, 0.07, 0.02))
    sight = sd_box(x, y, 0.60, 0.44, 0.05, 0.06, 0.01)
    return op_u(slide, grip, guard, sight)


def icon_rifle(x, y):
    body = sd_box(x, y, -0.06, 0.12, 0.44, 0.12, 0.03)
    barrel = sd_box(x, y, 0.56, 0.14, 0.28, 0.055, 0.015)
    stock = sd_box(x, y, -0.62, 0.06, 0.20, 0.14, 0.03)
    mag = sd_segment(x, y, 0.10, 0.02, 0.18, -0.36, 0.075)
    grip = sd_segment(x, y, -0.22, 0.02, -0.30, -0.28, 0.065)
    optic = sd_box(x, y, -0.06, 0.30, 0.14, 0.075, 0.02)
    return op_u(body, barrel, stock, mag, grip, optic)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    icons = [
        ("UI_Ikon_Can", icon_health),
        ("UI_Ikon_Cephane", icon_ammo),
        ("UI_Ikon_Kalkan", icon_shield),
        ("UI_Ikon_AnahtarKarti", icon_keycard),
        ("UI_Ikon_EnerjiPili", icon_battery),
        ("UI_Ikon_Fener", icon_flashlight),
        ("UI_Ikon_Bomba", icon_grenade),
        ("UI_Ikon_Uyari", icon_warning),
        ("UI_Ikon_Hedef", icon_objective),
        ("UI_Ikon_Kilitli", icon_lock),
        ("UI_Ikon_AcikKilit", icon_unlock),
        ("UI_Ikon_Kapi", icon_door),
        ("UI_Ikon_Tehlike", icon_skull),
        ("UI_Ikon_Etkilesim", icon_interact),
        ("UI_Ikon_Tabanca", icon_pistol),
        ("UI_Ikon_Tufek", icon_rifle),
    ]
    for name, fn in icons:
        render_icon(name, fn)
    print(f"UI ICONS COMPLETE: {len(icons)} anti-aliased 256x256 RGBA icons generated.")


if __name__ == "__main__":
    main()
