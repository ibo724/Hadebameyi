"""
Pack 14 (Claude Istek Listesi P1): Gameplay Pickups, Button Column, Practice Target,
Info Boards (3 sizes x standing/wall) & Shooting Range Bench.
Exports to Assets/_JamKit/AssetPack/Models/12_Oynanis_Poligon/

Models:
  1. SM_EQP_ElBombasi          (~0.12 m frag grenade with safety spoon & pin ring)
  2. SM_EQP_ElBombasi_Paket    (2-grenade pickup pack in compact tactical rack)
  3. SM_EQP_Roket              (~0.50 m rocket projectile along +Z, hollow exhaust at -Z)
  4. SM_EQP_Belge              (0.30 x 0.025 x 0.40 m classified dossier folder)
  5. SM_EQP_FenerToplanabilir  (~0.30 m tactical flashlight pickup resting along +Z)
  6. SM_ETK_DugmeKolonu        (multipart: Base 1.06m + separate Dugme push button at Y=1.07m)
  7. SM_PRP_HedefManken        (multipart: Taban + Mentese-pivoted Govde 0.6x1.3 + Kafa 0.35 weakpoint)
  8-13. SM_PRP_BilgiPanosu_{2x1.2, 3x1.5, 4x2}_{Ayakli, Duvar} (clean light-colored board face Mat_PanoYuz!)
 14. SM_PRP_AtisTezgahi        (exact 0.50 x 0.90 x 3.00 m firing range bench)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder, export_multipart_fbx

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "12_Oynanis_Poligon")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def add_grenade_geo(mb, ox=0.0, oy=0.0, oz=0.0, yaw=0.0):
    """Adds a crisp 0.125 m tall Maket-Cizgi frag grenade with base at oy."""
    # Faceted pineapple frag body (Y: oy+0.00..0.092, radius 0.042)
    mb.cylinder(ox, oy + 0.046, oz, 0.036, 0.082, axis="Y", segs=10, role="Mat_Tehlike", radius_top=0.034, bevel_caps=0.014)
    # Chunky horizontal grip ribs
    for ry in (0.026, 0.046, 0.066):
        mb.cylinder(ox, oy + ry, oz, 0.042, 0.011, axis="Y", segs=10, role="Mat_Tehlike", bevel_caps=0.003)
    # Dark tactical waist belt
    mb.cylinder(ox, oy + 0.046, oz, 0.043, 0.014, axis="Y", segs=10, role="Mat_Koyu")
    # Fuse neck collar + striker head (Y: 0.088..0.118)
    mb.cylinder(ox, oy + 0.098, oz, 0.018, 0.024, axis="Y", segs=8, role="Mat_Metal", bevel_caps=0.003)
    mb.box(ox, oy + 0.114, oz, 0.028, 0.016, 0.026, role="Mat_Koyu", rot_euler_deg=(0, yaw, 0), bevel=0.003)
    # Safety spoon lever curving down the +X side
    rad = math.radians(yaw)
    ca, sa = math.cos(rad), math.sin(rad)
    sx, sz = ox + 0.040 * ca, oz + 0.040 * sa
    mb.box(sx, oy + 0.076, sz, 0.012, 0.068, 0.018, role="Mat_Metal", rot_euler_deg=(0, yaw, -14.0), bevel=0.002)
    # High-visibility yellow pull-pin ring on the -X side!
    px, pz = ox - 0.032 * ca, oz - 0.032 * sa
    mb.cylinder(px, oy + 0.112, pz, 0.016, 0.005, axis="Z", segs=10, role="Mat_Vurgu")


def make_grenade_single():
    """SM_EQP_ElBombasi: ~0.125 m single throwable/held frag grenade (bottom-center pivot)."""
    mb = MeshBuilder("SM_EQP_ElBombasi")
    add_grenade_geo(mb, 0.0, 0.0, 0.0, yaw=0.0)
    mb.build_and_export(p("SM_EQP_ElBombasi"))


def make_grenade_pack_2x():
    """SM_EQP_ElBombasi_Paket: 2-grenade pickup pouch/rack (~0.24 x 0.15 x 0.14 m)."""
    mb = MeshBuilder("SM_EQP_ElBombasi_Paket")
    # Rugged tactical dual-cell polymer pickup tray
    mb.tapered_box(0.0, 0.025, 0.0, 0.24, 0.14, 0.22, 0.12, 0.05, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(-0.105, 0.045, -0.055, 0.105, 0.072, 0.055, role="Mat_Metal", bevel=0.005)
    # High-visibility yellow pickup handle arch + front badge
    mb.box_ab(-0.07, 0.035, 0.058, 0.07, 0.065, 0.068, role="Mat_Vurgu", bevel=0.003)
    # Two upright grenades side-by-side in the carrier
    add_grenade_geo(mb, -0.052, 0.030, 0.0, yaw=18.0)
    add_grenade_geo(mb, 0.052, 0.030, 0.0, yaw=-18.0)
    mb.build_and_export(p("SM_EQP_ElBombasi_Paket"))


def make_rocket_projectile():
    """SM_EQP_Roket: 0.50 m flying rocket along +Z (centered on flight axis, hollow exhaust nozzle at -Z)."""
    mb = MeshBuilder("SM_EQP_Roket")
    # Main cylindrical rocket fuselage (Z: -0.20..+0.14)
    mb.cylinder(0.0, 0.0, -0.03, 0.034, 0.34, axis="Z", segs=12, role="Mat_Metal")
    # Bold crimson conical warhead nose tip (Z: +0.14..+0.28 -> total length 0.50m!)
    mb.cylinder(0.0, 0.0, 0.195, 0.038, 0.11, axis="Z", segs=12, role="Mat_Tehlike", radius_top=0.016, bevel_caps=0.004)
    mb.cylinder(0.0, 0.0, 0.265, 0.016, 0.032, axis="Z", segs=10, role="Mat_Vurgu", radius_top=0.004)
    # Arming collar & yellow warning stripe
    mb.cylinder(0.0, 0.0, 0.132, 0.039, 0.022, axis="Z", segs=12, role="Mat_Koyu")
    mb.cylinder(0.0, 0.0, 0.095, 0.036, 0.028, axis="Z", segs=12, role="Mat_Vurgu")
    # 4 swept tail stabilizer fins near -Z
    for ang in (0.0, 90.0, 180.0, 270.0):
        rad = math.radians(ang)
        ca, sa = math.cos(rad), math.sin(rad)
        fx, fy = ca * 0.056, sa * 0.056
        mb.box(fx, fy, -0.165, 0.058, 0.008, 0.095, role="Mat_Koyu", rot_euler_deg=(0, 0, ang), bevel=0.002)
    # Hollow open exhaust nozzle ring at -Z (-0.22..-0.18) using 8 perimeter ring segments so rear center is open for flame VFX!
    for i in range(8):
        a = math.radians(i * 45.0)
        nx, ny = math.cos(a) * 0.028, math.sin(a) * 0.028
        mb.box(nx, ny, -0.205, 0.018, 0.010, 0.042, role="Mat_Koyu", rot_euler_deg=(0, 0, i * 45.0 + 90.0))
    mb.build_and_export(p("SM_EQP_Roket"))


def make_dossier_document():
    """SM_EQP_Belge: Exact 0.30 x 0.025 x 0.40 m classified mission dossier folder (bottom-center pivot)."""
    mb = MeshBuilder("SM_EQP_Belge")
    # Bottom hardcover backing board
    mb.box_ab(-0.15, 0.0, -0.20, 0.15, 0.006, 0.20, role="Mat_Siper", bevel=0.002)
    # Crisp white stacked paper pages inset slightly
    mb.box_ab(-0.135, 0.006, -0.185, 0.138, 0.018, 0.185, role="Mat_Duvar", bevel=0.001)
    # Top angled folder cover + iconic right-side file index tab
    mb.box_ab(-0.15, 0.018, -0.20, 0.145, 0.024, 0.20, role="Mat_Siper", bevel=0.002)
    mb.box_ab(0.140, 0.006, 0.04, 0.165, 0.022, 0.16, role="Mat_Vurgu", bevel=0.002)
    # Dark binding spine along -X edge + crimson TOP SECRET seal bar + brass paperclip
    mb.box_ab(-0.155, 0.0, -0.202, -0.128, 0.026, 0.202, role="Mat_Koyu", bevel=0.003)
    mb.box_ab(-0.07, 0.023, 0.03, 0.09, 0.026, 0.095, role="Mat_Tehlike", bevel=0.001)
    mb.box_ab(-0.08, 0.023, -0.10, 0.06, 0.025, -0.075, role="Mat_Koyu")
    mb.box_ab(-0.08, 0.023, -0.14, 0.02, 0.025, -0.120, role="Mat_Koyu")
    mb.build_and_export(p("SM_EQP_Belge"))


def make_flashlight_pickup():
    """SM_EQP_FenerToplanabilir: ~0.30 m tactical flashlight resting horizontally on ground along +Z."""
    mb = MeshBuilder("SM_EQP_FenerToplanabilir")
    cy = 0.042  # bezel radius 0.042 sits flush on Y=0!
    # Knurled cylindrical grip handle (Z: -0.15..+0.05)
    mb.cylinder(0.0, cy, -0.05, 0.024, 0.20, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.004)
    for rz in (-0.11, -0.07, -0.03, 0.01):
        mb.cylinder(0.0, cy, rz, 0.027, 0.014, axis="Z", segs=12, role="Mat_Metal")
    # Tail endcap with lanyard ring
    mb.cylinder(0.0, cy, -0.152, 0.026, 0.018, axis="Z", segs=10, role="Mat_Metal", bevel_caps=0.003)
    # Tactile top thumb switch button (red/yellow accent)
    mb.box(0.0, cy + 0.028, 0.025, 0.016, 0.012, 0.028, role="Mat_Tehlike", bevel=0.003)
    # Flared octagonal anti-roll lamp head bezel (Z: +0.05..+0.145 -> total 0.30m!)
    mb.cylinder(0.0, cy, 0.098, 0.042, 0.094, axis="Z", segs=8, role="Mat_Metal", radius_top=0.042, bevel_caps=0.005)
    mb.cylinder(0.0, cy, 0.058, 0.032, 0.024, axis="Z", segs=10, role="Mat_Koyu")
    # Glowing emitter lens at +Z front
    mb.cylinder(0.0, cy, 0.144, 0.034, 0.008, axis="Z", segs=12, role="Mat_Vurgu")
    mb.build_and_export(p("SM_EQP_FenerToplanabilir"))


def make_button_column():
    """
    SM_ETK_DugmeKolonu: 1.10 m standing push-button pedestal.
    Multi-part: Base (Y: 0..1.055) + separate Dugme child (local pivot at (0, 1.06, 0), depresses -3cm on press!).
    """
    base = MeshBuilder("Base")
    # Bolted octagonal base plinth
    base.tapered_box(0.0, 0.08, 0.0, 0.44, 0.44, 0.34, 0.34, 0.16, role="Mat_Koyu", bevel=0.016)
    # Tapered brutalist column shaft
    base.tapered_box(0.0, 0.54, 0.0, 0.26, 0.26, 0.22, 0.22, 0.78, role="Mat_Metal", bevel=0.018)
    # High-visibility hazard collar stripes on front & back
    base.box_ab(-0.12, 0.62, -0.132, 0.12, 0.76, 0.132, role="Mat_Vurgu", bevel=0.006)
    # Top heavy switch console head + raised protective button collar (leaves center cup for Dugme!)
    base.tapered_box(0.0, 0.99, 0.0, 0.30, 0.30, 0.34, 0.34, 0.14, role="Mat_Koyu", bevel=0.016)
    base.cylinder(0.0, 1.065, 0.0, 0.125, 0.035, axis="Y", segs=12, role="Mat_Vurgu", bevel_caps=0.006)

    # Separate pressable big red mushroom button (`Dugme`, pivot at Y=1.06)
    btn = MeshBuilder("Dugme")
    btn.cylinder(0.0, 0.020, 0.0, 0.082, 0.044, axis="Y", segs=12, role="Mat_Metal")
    btn.cylinder(0.0, 0.052, 0.0, 0.102, 0.038, axis="Y", segs=12, role="Mat_Tehlike", radius_top=0.088, bevel_caps=0.012)

    export_multipart_fbx(p("SM_ETK_DugmeKolonu"), [(base, 0.0), (btn, 1.06)], world_y_range=(0.0, 1.15))


def make_target_dummy():
    """
    SM_PRP_HedefManken: Shooting range hinged practice target!
    Multi-part matching VitrinRooms_Combat exact metrics:
      - Taban (stationary heavy steel base plate & hinge brackets at Y=0)
      - Govde (under Mentese at (0,0,0): torso board 0.60 x 1.30 x 0.18 centered at Y=0.85, stem down to hinge)
      - Kafa  (under Mentese at (0,0,0): separate crimson headshot weakpoint 0.35 x 0.35 x 0.18 centered at Y=1.75)
    """
    taban = MeshBuilder("Taban")
    taban.tapered_box(0.0, 0.04, 0.0, 0.86, 0.64, 0.78, 0.56, 0.08, role="Mat_Koyu", bevel=0.014)
    # Twin upright hinge clevis ears framing pivot (0, 0.08, 0)
    for sx in (-0.16, 0.16):
        taban.box(sx, 0.10, 0.0, 0.06, 0.14, 0.18, role="Mat_Metal", bevel=0.008)
    taban.cylinder(0.0, 0.10, 0.0, 0.025, 0.42, axis="X", segs=10, role="Mat_Vurgu")

    # Torso panel (exported in Mentese local space with pivot at (0,0,0)!)
    govde = MeshBuilder("Govde")
    # Heavy steel spring arm rising from hinge up into torso
    govde.box(0.0, 0.18, 0.0, 0.12, 0.24, 0.10, role="Mat_Metal", bevel=0.008)
    # Armored torso silhouette board (exact 0.60 x 1.30 x 0.16 centered around Y=0.85 -> Y: 0.20..1.50!)
    govde.tapered_box(0.0, 0.85, 0.0, 0.52, 0.16, 0.62, 0.16, 1.26, role="Mat_Siper", bevel=0.018)
    # Dark outer silhouette border frame + bright center-mass bullseye target rings on BOTH +Z & -Z!
    govde.box(0.0, 0.92, 0.0, 0.44, 0.68, 0.175, role="Mat_Duvar", bevel=0.010)
    govde.cylinder(0.0, 0.96, 0.0, 0.16, 0.186, axis="Z", segs=14, role="Mat_Koyu")
    govde.cylinder(0.0, 0.96, 0.0, 0.09, 0.194, axis="Z", segs=12, role="Mat_Vurgu")
    # Neck steel post bridging up to head
    govde.cylinder(0.0, 1.54, 0.0, 0.042, 0.14, axis="Y", segs=8, role="Mat_Metal")

    # Separate Head weakpoint target (exact 0.35 x 0.35 x 0.18 centered at Y=1.75 in Mentese local space!)
    kafa = MeshBuilder("Kafa")
    kafa.tapered_box(0.0, 1.75, 0.0, 0.32, 0.17, 0.35, 0.17, 0.35, role="Mat_Tehlike", bevel=0.022)
    # Bright crisp bullseye dot on BOTH front & back of crimson headshot plate
    kafa.cylinder(0.0, 1.76, 0.0, 0.085, 0.185, axis="Z", segs=12, role="Mat_Vurgu")
    kafa.cylinder(0.0, 1.76, 0.0, 0.035, 0.194, axis="Z", segs=10, role="Mat_Koyu")

    export_multipart_fbx(p("SM_PRP_HedefManken"), [(taban, 0.0), (govde, 0.0), (kafa, 0.0)], world_y_range=(0.0, 1.95))


def make_info_board(width, height, standing, name):
    """
    SM_PRP_BilgiPanosu_{W}x{H}_{Ayakli|Duvar}:
    Clean light-colored flat writing board (`Mat_PanoYuz`) framed in crisp Maket-Cizgi dark steel.
    - Standing (`Ayakli`): bottom-center pivot (0,0,0), sturdy twin legs lifting board cleanly off ground!
    - Wall (`Duvar`): back flush at Z=0, bottom-center of board at Y=0, flat front face at +Z!
    """
    mb = MeshBuilder(name)
    hw = width * 0.5
    thick = 0.06
    border = 0.075

    if standing:
        leg_h = 0.72 if height < 1.8 else 0.50
        y0 = leg_h
        zc = 0.0
        # Twin industrial steel stand posts + heavy floor foot pads
        lx = max(0.55, hw - 0.32)
        for sx in (-lx, lx):
            mb.tapered_box(sx, 0.035, 0.0, 0.24, 0.52, 0.18, 0.42, 0.07, role="Mat_Koyu", bevel=0.010)
            mb.box(sx, leg_h * 0.5 + 0.04, 0.0, 0.09, leg_h + 0.04, 0.09, role="Mat_Metal", bevel=0.008)
        # Cross tie bar between legs
        mb.box(0.0, 0.24, 0.0, lx * 2.0, 0.06, 0.06, role="Mat_Koyu", bevel=0.006)
    else:
        y0 = 0.0
        zc = thick * 0.5  # back flush at Z=0, front at +thick (+Z)!

    y1 = y0 + height
    yc = (y0 + y1) * 0.5

    # Clean flat light-colored writing surface (`Mat_PanoYuz`) cleanly readable from front (+Z) & back (-Z)!
    mb.box_ab(-hw + border * 0.6, y0 + border * 0.6, zc - thick * 0.48, hw - border * 0.6, y1 - border * 0.6, zc + thick * 0.48, role="Mat_PanoYuz")
    # Crisp dark architectural perimeter frame rails (top, bottom, left, right)
    mb.box_ab(-hw, y1 - border, zc - thick * 0.65, hw, y1, zc + thick * 0.65, role="Mat_Koyu", bevel=0.010)
    mb.box_ab(-hw, y0, zc - thick * 0.65, hw, y0 + border, zc + thick * 0.65, role="Mat_Koyu", bevel=0.010)
    mb.box_ab(-hw, y0, zc - thick * 0.65, -hw + border, y1, zc + thick * 0.65, role="Mat_Koyu", bevel=0.010)
    mb.box_ab(hw - border, y0, zc - thick * 0.65, hw, y1, zc + thick * 0.65, role="Mat_Koyu", bevel=0.010)
    # Subtle top header accent strip along very top edge
    mb.box_ab(-hw + border, y1 - 0.025, zc - thick * 0.72, hw - border, y1 + 0.015, zc + thick * 0.72, role="Mat_Vurgu", bevel=0.005)

    mb.build_and_export(p(name))


def make_shooting_bench():
    """SM_PRP_AtisTezgahi: Exact 0.50 (X) x 0.90 (Y) x 3.00 (Z) m firing range bench (bottom-center pivot)."""
    mb = MeshBuilder("SM_PRP_AtisTezgahi")
    # Heavy bolted leg frames at Z = -1.30, 0.0, +1.30 (fit cleanly within X: -0.25..0.25, Z: -1.50..1.50)
    for lz in (-1.32, 0.0, 1.32):
        mb.box(0.0, 0.04, lz, 0.48, 0.08, 0.14, role="Mat_Koyu", bevel=0.008)
        for sx in (-0.18, 0.18):
            mb.box(sx, 0.44, lz, 0.08, 0.78, 0.10, role="Mat_Metal", bevel=0.008)
        mb.box(0.0, 0.42, lz, 0.36, 0.06, 0.08, role="Mat_Koyu")
    # Lower full-length ammunition shelf (Y: 0.26..0.32)
    mb.box_ab(-0.20, 0.26, -1.36, 0.20, 0.32, 1.36, role="Mat_Koyu", bevel=0.008)
    # Solid reinforced tabletop slab touching exact Y=0.90, X=-0.25..0.25, Z=-1.50..1.50!
    mb.box_ab(-0.25, 0.81, -1.50, 0.25, 0.895, 1.50, role="Mat_Siper", bevel=0.012)
    # 3 distinct firing-bay rubber rest mats + ammo tray lips along the 3m length
    for bz in (-0.95, 0.0, 0.95):
        mb.box_ab(-0.21, 0.892, bz - 0.34, 0.21, 0.900, bz + 0.34, role="Mat_Koyu", bevel=0.003)
    # Front firing-line yellow safety stripe along +X and -X edge
    mb.box_ab(-0.252, 0.825, -1.46, 0.252, 0.865, 1.46, role="Mat_Vurgu", bevel=0.004)
    mb.build_and_export(p("SM_PRP_AtisTezgahi"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_grenade_single()
    make_grenade_pack_2x()
    make_rocket_projectile()
    make_dossier_document()
    make_flashlight_pickup()
    make_button_column()
    make_target_dummy()
    make_info_board(2.0, 1.2, True, "SM_PRP_BilgiPanosu_2x1.2_Ayakli")
    make_info_board(3.0, 1.5, True, "SM_PRP_BilgiPanosu_3x1.5_Ayakli")
    make_info_board(4.0, 2.0, True, "SM_PRP_BilgiPanosu_4x2_Ayakli")
    make_info_board(2.0, 1.2, False, "SM_PRP_BilgiPanosu_2x1.2_Duvar")
    make_info_board(3.0, 1.5, False, "SM_PRP_BilgiPanosu_3x1.5_Duvar")
    make_info_board(4.0, 2.0, False, "SM_PRP_BilgiPanosu_4x2_Duvar")
    make_shooting_bench()
    print("PACK 14 (P1) COMPLETE: 14 gameplay, button, target, board & range FBXs exported.")


if __name__ == "__main__":
    main()
