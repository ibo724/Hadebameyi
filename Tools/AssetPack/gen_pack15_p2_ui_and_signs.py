"""
Pack 15b (Claude Istek Listesi P1+P2):
- 7 New Crisp SDF Anti-Aliased 256x256 RGBA UI Sprites -> Assets/_JamKit/AssetPack/UI/:
    UI_Ikon_Magnum.png
    UI_Ikon_Pompali.png
    UI_Ikon_Sniper.png
    UI_Ikon_Roketatar.png
    UI_Ikon_Bicak.png
    UI_Ikon_BombaUyari.png
    UI_Nisangah_Oldurme.png
- 3 Shooting Range Distance Wall Sign Textures (512x512 RGB) -> Assets/_JamKit/AssetPack/Signs/:
    T_SGN_Mesafe_10m.png
    T_SGN_Mesafe_25m.png
    T_SGN_Mesafe_50m.png

Pure Python standard library — exact same SDF & Maket-Cizgi visual language as gen_ui_icons.py & gen_pack10_signs_crosshairs.py.
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from gen_ui_icons import (
    op_sub,
    op_u,
    render_icon,
    sd_box,
    sd_circle,
    sd_segment,
    sd_triangle,
)
from gen_pack10_signs_crosshairs import (
    digit_0,
    digit_1,
    digit_2,
    render_sign,
    render_ui,
)


# ---------------- 6 NEW WEAPON & GRENADE-WARNING HUD ICONS (256x256 RGBA) ----------------

def icon_magnum(x, y):
    # Heavy six-shot revolver: long ribbed top barrel, chunky drum cylinder, curved grip & spur hammer
    barrel = sd_box(x, y, 0.24, 0.30, 0.56, 0.10, 0.025)
    underlug = sd_box(x, y, 0.22, 0.16, 0.46, 0.065, 0.02)
    sight = sd_triangle(x, y, 0.66, 0.38, 0.78, 0.38, 0.76, 0.50) - 0.015
    frame = sd_box(x, y, -0.18, 0.20, 0.28, 0.17, 0.04)
    drum = sd_box(x, y, -0.06, 0.22, 0.16, 0.18, 0.05)
    drum_cut1 = sd_box(x, y, -0.06, 0.29, 0.10, 0.028, 0.01)
    drum_cut2 = sd_box(x, y, -0.06, 0.15, 0.10, 0.028, 0.01)
    hammer = sd_segment(x, y, -0.42, 0.30, -0.54, 0.44, 0.045)
    grip = sd_segment(x, y, -0.36, 0.08, -0.60, -0.46, 0.125)
    guard = op_sub(sd_box(x, y, -0.14, -0.04, 0.16, 0.14, 0.05), sd_box(x, y, -0.14, -0.04, 0.09, 0.08, 0.03))
    base = op_u(barrel, underlug, sight, frame, drum, hammer, grip, guard)
    return op_sub(base, op_u(drum_cut1, drum_cut2))


def icon_shotgun(x, y):
    # Tactical pump-action shotgun: receiver, long barrel + under mag tube, chunky ribbed pump forend & angled stock
    receiver = sd_box(x, y, -0.14, 0.14, 0.26, 0.12, 0.03)
    barrel = sd_box(x, y, 0.38, 0.21, 0.44, 0.052, 0.015)
    mag_tube = sd_box(x, y, 0.32, 0.09, 0.36, 0.045, 0.015)
    pump = sd_box(x, y, 0.28, 0.07, 0.18, 0.082, 0.025)
    stock = sd_segment(x, y, -0.36, 0.11, -0.78, -0.14, 0.105)
    butt = sd_box(x, y, -0.78, -0.16, 0.06, 0.16, 0.02)
    guard = op_sub(sd_box(x, y, -0.22, -0.02, 0.12, 0.09, 0.03), sd_box(x, y, -0.22, -0.02, 0.06, 0.045, 0.015))
    # Subtle grip grooves on pump
    grooves = op_u(
        sd_box(x, y, 0.20, 0.07, 0.016, 0.06, 0.0),
        sd_box(x, y, 0.28, 0.07, 0.016, 0.06, 0.0),
        sd_box(x, y, 0.36, 0.07, 0.016, 0.06, 0.0),
    )
    return op_sub(op_u(receiver, barrel, mag_tube, pump, stock, butt, guard), grooves)


def icon_sniper(x, y):
    # Long bolt-action sniper rifle with unmistakable high-profile scope, cheek rest, box mag & muzzle brake
    stock = sd_box(x, y, -0.60, 0.02, 0.22, 0.12, 0.03)
    cheek = sd_box(x, y, -0.56, 0.15, 0.13, 0.045, 0.015)
    receiver = sd_box(x, y, -0.14, 0.08, 0.28, 0.095, 0.025)
    handguard = sd_box(x, y, 0.22, 0.08, 0.18, 0.075, 0.02)
    barrel = sd_box(x, y, 0.56, 0.11, 0.26, 0.038, 0.01)
    brake = sd_box(x, y, 0.80, 0.11, 0.065, 0.062, 0.015)
    grip = sd_segment(x, y, -0.32, 0.0, -0.40, -0.26, 0.06)
    mag = sd_box(x, y, -0.04, -0.10, 0.085, 0.11, 0.02)
    # Big sniper scope mounted on twin rings
    mount1 = sd_box(x, y, -0.22, 0.22, 0.032, 0.065, 0.01)
    mount2 = sd_box(x, y, 0.02, 0.22, 0.032, 0.065, 0.01)
    scope_tube = sd_box(x, y, -0.08, 0.31, 0.24, 0.058, 0.02)
    scope_bell = sd_box(x, y, 0.16, 0.31, 0.075, 0.085, 0.02)
    scope_eye = sd_box(x, y, -0.33, 0.31, 0.06, 0.075, 0.02)
    # Folded bipod legs
    bipod = sd_segment(x, y, 0.34, 0.02, 0.50, -0.18, 0.032)
    return op_u(stock, cheek, receiver, handguard, barrel, brake, grip, mag, mount1, mount2, scope_tube, scope_bell, scope_eye, bipod)


def icon_rocket_launcher(x, y):
    # Shoulder-mounted RPG/rocket launcher tube with flared rear exhaust cone, protruding warhead & twin handles
    tube = sd_box(x, y, -0.02, 0.14, 0.56, 0.14, 0.03)
    exhaust = sd_triangle(x, y, -0.52, 0.14, -0.82, 0.34, -0.82, -0.06) - 0.02
    muzzle = sd_box(x, y, 0.56, 0.14, 0.06, 0.18, 0.02)
    warhead = sd_triangle(x, y, 0.60, 0.28, 0.60, 0.00, 0.86, 0.14) - 0.02
    grip_r = sd_segment(x, y, 0.16, 0.0, 0.10, -0.30, 0.065)
    grip_l = sd_segment(x, y, -0.18, 0.0, -0.22, -0.26, 0.060)
    optic = sd_box(x, y, 0.18, 0.34, 0.14, 0.08, 0.02)
    band = op_u(sd_box(x, y, -0.30, 0.14, 0.03, 0.16, 0.01), sd_box(x, y, 0.30, 0.14, 0.03, 0.16, 0.01))
    return op_u(tube, exhaust, muzzle, warhead, grip_r, grip_l, optic, band)


def icon_knife(x, y):
    # Bold diagonal tactical combat knife (rotated 45 deg: handle bottom-left -> sharp clip-point blade top-right!)
    c = math.cos(math.radians(-42.0))
    s = math.sin(math.radians(-42.0))
    u = x * c - y * s
    v = x * s + y * c
    handle = sd_box(u, v, -0.48, 0.0, 0.28, 0.105, 0.04)
    pommel = sd_box(u, v, -0.76, 0.0, 0.055, 0.125, 0.02)
    guard = sd_box(u, v, -0.17, 0.0, 0.055, 0.22, 0.02)
    blade_body = sd_box(u, v, 0.22, 0.02, 0.34, 0.115, 0.015)
    blade_tip = sd_triangle(u, v, 0.44, 0.135, 0.44, -0.095, 0.82, 0.06) - 0.01
    fuller = sd_box(u, v, 0.18, 0.055, 0.20, 0.026, 0.01)
    grip_cuts = op_u(
        sd_box(u, v, -0.60, 0.0, 0.018, 0.09, 0.0),
        sd_box(u, v, -0.48, 0.0, 0.018, 0.09, 0.0),
        sd_box(u, v, -0.36, 0.0, 0.018, 0.09, 0.0),
    )
    return op_sub(op_u(handle, pommel, guard, blade_body, blade_tip), op_u(fuller, grip_cuts))


def icon_grenade_warning(x, y):
    # High-urgency HUD indicator: bold octagonal warning diamond + central grenade silhouette + top danger chevron!
    # Rotated diamond frame ring
    rot = abs(x) + abs(y)
    outer_ring = abs(rot - 0.86) - 0.065
    # Crisp grenade silhouette centered inside
    body = sd_box(x, y, 0.0, -0.10, 0.24, 0.30, 0.14)
    neck = sd_box(x, y, 0.0, 0.26, 0.095, 0.09, 0.02)
    lever = sd_segment(x, y, 0.06, 0.32, 0.30, 0.10, 0.038)
    pin = abs(sd_circle(x, y, -0.18, 0.30, 0.085)) - 0.028
    # Cut an urgent '!' negative-space mark right inside the grenade body so danger reads at 24px!
    excl = sd_box(x, y, 0.0, -0.02, 0.042, 0.125, 0.02)
    dot = sd_circle(x, y, 0.0, -0.24, 0.045)
    gren = op_u(op_sub(body, op_u(excl, dot)), neck, lever, pin)
    return op_u(outer_ring, gren)


# ---------------- 1 NEW KILL-CONFIRM HITMARKER (256x256 RGBA) ----------------

def ch_kill_hitmarker(x, y):
    # Unmistakable dramatic double-flared X + crisp rotated center diamond + outer burst ticks!
    # Clearly escalates beyond UI_Nisangah_Isabet (single X) & UI_Nisangah_KafaIsabet (ring+double ticks).
    diag_inner = op_u(
        sd_segment(x, y, 0.18, 0.18, 0.66, 0.66, 0.052),
        sd_segment(x, y, -0.18, 0.18, -0.66, 0.66, 0.052),
        sd_segment(x, y, 0.18, -0.18, 0.66, -0.66, 0.052),
        sd_segment(x, y, -0.18, -0.18, -0.66, -0.66, 0.052),
    )
    # Cardinal sharp confirmation spikes
    cardinals = op_u(
        sd_triangle(x, y, -0.07, 0.44, 0.07, 0.44, 0.0, 0.78) - 0.01,
        sd_triangle(x, y, -0.07, -0.44, 0.07, -0.44, 0.0, -0.78) - 0.01,
        sd_triangle(x, y, 0.44, -0.07, 0.44, 0.07, 0.78, 0.0) - 0.01,
        sd_triangle(x, y, -0.44, -0.07, -0.44, 0.07, -0.78, 0.0) - 0.01,
    )
    # Hollow crisp center diamond ring
    diamond = abs((abs(x) + abs(y)) - 0.24) - 0.032
    return op_u(diag_inner, cardinals, diamond)


# ---------------- 3 SHOOTING RANGE DISTANCE SIGN TEXTURES (512x512 RGB) ----------------

def digit_5(x, y, ox):
    return op_u(
        sd_box(x, y, ox, 0.40, 0.22, 0.07, 0.02),
        sd_box(x, y, ox - 0.15, 0.23, 0.07, 0.22, 0.02),
        sd_box(x, y, ox, 0.06, 0.22, 0.07, 0.02),
        sd_box(x, y, ox + 0.15, -0.11, 0.07, 0.22, 0.02),
        sd_box(x, y, ox, -0.29, 0.22, 0.07, 0.02),
    )


def letter_m_small(x, y, ox):
    # Compact stylized lowercase/block 'M' suffix for 10M / 25M / 50M
    return op_u(
        sd_box(x, y, ox - 0.14, -0.11, 0.048, 0.24, 0.015),
        sd_box(x, y, ox + 0.14, -0.11, 0.048, 0.24, 0.015),
        sd_box(x, y, ox, -0.11, 0.044, 0.24, 0.015),
        sd_box(x, y, ox, 0.09, 0.18, 0.048, 0.015),
    )


def make_distance_sym(d_fn1, d_fn2):
    def sym(x, y):
        # Scale digits slightly compact so two digits + 'M' fit with generous margin inside the frame!
        sx = x * 1.18
        sy = y * 1.12
        return op_u(d_fn1(sx, sy, -0.52), d_fn2(sx, sy, 0.02), letter_m_small(sx, sy, 0.56))
    return sym


def main():
    for name, fn in [
        ("UI_Ikon_Magnum", icon_magnum),
        ("UI_Ikon_Pompali", icon_shotgun),
        ("UI_Ikon_Sniper", icon_sniper),
        ("UI_Ikon_Roketatar", icon_rocket_launcher),
        ("UI_Ikon_Bicak", icon_knife),
        ("UI_Ikon_BombaUyari", icon_grenade_warning),
    ]:
        render_icon(name, fn)

    render_ui("UI_Nisangah_Oldurme", ch_kill_hitmarker)

    # 3 Shooting Range Distance Wall Signs matching exact 11_Tabela_Isaret visual grammar!
    cream = (234, 226, 206)
    dark = (36, 48, 54)
    gold = (224, 182, 82)
    red = (200, 74, 58)
    olive = (118, 146, 94)

    render_sign("T_SGN_Mesafe_10m", dark, cream, olive, make_distance_sym(digit_1, digit_0), hazard_bar=True)
    render_sign("T_SGN_Mesafe_25m", dark, cream, gold, make_distance_sym(digit_2, digit_5), hazard_bar=True)
    render_sign("T_SGN_Mesafe_50m", dark, cream, red, make_distance_sym(digit_5, digit_0), hazard_bar=True)
    print("PACK 15b (P1+P2 UI & RANGE SIGNS) COMPLETE: 7 UI sprites + 3 distance signs generated.")


if __name__ == "__main__":
    main()
