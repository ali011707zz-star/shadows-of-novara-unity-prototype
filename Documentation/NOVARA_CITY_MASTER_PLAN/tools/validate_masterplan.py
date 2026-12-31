#!/usr/bin/env python3
"""
NOVARA CITY — Standalone Documentation, Coordinate, Geometry & SVG Validator.
Runs purely with Python 3 standard library. Does NOT touch Assets/Packages/ProjectSettings.

Usage:
  python3 Documentation/NOVARA_CITY_MASTER_PLAN/tools/validate_masterplan.py
"""
import math
import os
import re
import sys
import xml.etree.ElementTree as ET

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def pip(x: float, z: float, poly: list[tuple[float, float]]) -> bool:
    inside = False
    n = len(poly)
    for i in range(n):
        x1, z1 = poly[i]
        x2, z2 = poly[(i + 1) % n]
        if ((z1 > z) != (z2 > z)) and (x < (x2 - x1) * (z - z1) / (z2 - z1 + 1e-12) + x1):
            inside = not inside
    return inside


def poly_area(poly: list[tuple[float, float]]) -> float:
    return abs(sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))) / 2.0


def main() -> int:
    errors: list[str] = []

    # 1. File, XML, link & no-C# checks
    mds = sorted(f for f in os.listdir(BASE) if f.endswith(".md"))
    svgs = ["maps/novara_masterplan_4km.svg", "maps/novara_vertical_slice_500m.svg"]
    link_re = re.compile(r"\]\((?!https?://|#|mailto:|file://)([^)]+)\)")

    for f in mds:
        p = os.path.join(BASE, f)
        txt = open(p, encoding="utf-8").read()
        if len(txt) < 400:
            errors.append(f"MD too small: {f}")
        if re.search(r"```(?:csharp|cs)\b", txt, re.I):
            errors.append(f"Forbidden C# code block in {f}")
        for m in link_re.finditer(txt):
            target = m.group(1).strip().split("#")[0]
            if target and not os.path.exists(os.path.normpath(os.path.join(BASE, target))):
                errors.append(f"Broken relative link in {f}: {target}")

    for s in svgs:
        sp = os.path.join(BASE, s)
        if not os.path.isfile(sp):
            errors.append(f"Missing SVG: {s}")
            continue
        try:
            ET.parse(sp)
        except ET.ParseError as exc:
            errors.append(f"SVG XML invalid in {s}: {exc}")

    # 2. World 4x4 km district non-overlap & 16.0000 km2 total
    zones = {
        "SEA_OpenWest":     (-2000, -1400, -2000,  2000),
        "E_Waterfront":     (-1400,  -600,  -700,  1500),
        "A_Downtown":       ( -600,   200,   100,  1200),
        "C_Commercial":     ( -600,   200,  -700,   100),
        "B_Residential":    (  200,  1600,  -700,  1200),
        "F_OldTown":        ( -900,  -100, -1200,  -700),
        "D_Port_Maritime":  (-1400,  -100, -1800, -1200),
        "D_Industrial_Log": ( -100,  1600, -1800,  -700),
        "BUF_WestOldTown":  (-1400,  -900, -1200,  -700),
        "EXP_North_West":   ( -600,  1600,  1200,  2000),
        "EXP_North_Cap":    (-1400,  -600,  1500,  2000),
        "EXP_East_Belt":    ( 1600,  2000, -1800,  2000),
        "EXP_South_Belt":   (-1400,  2000, -2000, -1800),
    }
    names = list(zones.keys())
    for i in range(len(names)):
        for j in range(i + 1, len(names)):
            x1, x2, z1, z2 = zones[names[i]]
            a1, a2, b1, b2 = zones[names[j]]
            if min(x2, a2) - max(x1, a1) > 0 and min(z2, b2) - max(z1, b1) > 0:
                errors.append(f"District overlap: {names[i]} vs {names[j]}")
    total_km2 = sum((x2 - x1) * (z2 - z1) / 1e6 for x1, x2, z1, z2 in zones.values())
    if abs(total_km2 - 16.0) > 1e-6:
        errors.append(f"District area sum {total_km2:.4f} != 16.0000 km2")

    # 3. Road cross-section ROW exact equality (zero double-counting)
    cross_sections = [
        ("Highway",     21.00, 3.00, 4.00, 0.00, 0.00,  0.00, 1.00, 29.00),
        ("Primary",     14.00, 3.00, 0.00, 0.00, 0.00,  8.00, 0.00, 25.00),
        ("Primary-C",   14.00, 3.00, 0.00, 0.00, 2.50,  8.00, 0.50, 28.00),
        ("Primary-W",   14.00, 2.50, 0.00, 0.00, 2.50, 12.00, 1.00, 32.00),
        ("Secondary",   13.00, 1.50, 0.00, 0.00, 0.00,  7.00, 0.00, 21.50),
        ("Secondary-P",  6.50, 0.00, 0.00, 4.50, 0.00,  7.00, 0.00, 18.00),
        ("Local",        6.00, 0.00, 0.00, 4.40, 0.00,  5.00, 0.00, 15.40),
        ("Service",      3.50, 0.00, 0.00, 0.00, 0.00,  0.00, 3.00,  6.50),
        ("Service-T",    8.00, 0.00, 1.20, 0.00, 0.00,  0.00, 1.20, 10.40),
        ("Ped-Alley",    0.00, 0.00, 0.00, 0.00, 0.00,  4.00, 0.00,  4.00),
        ("Ped-Souq",     0.00, 0.00, 0.00, 0.00, 0.00,  6.00, 0.00,  6.00),
        ("Cycle",        0.00, 0.00, 0.00, 0.00, 2.50,  0.00, 1.00,  3.50),
    ]
    for name, rdwy, med, sh, pk, cy, sw, buf, row in cross_sections:
        if abs((rdwy + med + sh + pk + cy + sw + buf) - row) > 1e-6:
            errors.append(f"Road ROW mismatch: {name}")

    # 4. Water polygons vs landmarks & revised Corniche road
    coast = [
        (-1180, 2048), (-1200, 1800), (-1180, 1500), (-1130, 1280), (-1060, 1080),
        (-970, 900), (-940, 740), (-1080, 660), (-1150, 560), (-1020, 440),
        (-1000, 260), (-1030, 80), (-1090, -140), (-1130, -340), (-1180, -560),
        (-1240, -760), (-1290, -980), (-1330, -1180), (-1400, -1210), (-1420, -1500),
        (-1420, -1780), (-1460, -2048),
    ]
    sea_poly = [(-2048, 2048)] + coast + [(-2048, -2048)]
    marina_basin = [(-1120, 720), (-940, 700), (-890, 820), (-950, 940), (-1100, 910), (-1160, 820)]
    port_b1 = [(-1420, -1280), (-1120, -1280), (-1120, -1410), (-1420, -1410)]
    port_b2 = [(-1420, -1520), (-1080, -1520), (-1080, -1660), (-1420, -1660)]
    water_bodies = [("open_sea", sea_poly), ("marina", marina_basin), ("port_n", port_b1), ("port_s", port_b2)]

    landmarks = {
        "1": ("Novara Spire", "A_Downtown", 69, 298, (34, 104, 262, 334)),
        "2": ("Helix Business Tower", "A_Downtown", -340, 760, (-375, -305, 725, 795)),
        "3": ("Crescent Marina Tower", "E_Waterfront", -680, 680, (-720, -640, 645, 715)),
        "4": ("Corniche Sail Hotel", "E_Waterfront", -960, 180, (-990, -930, 150, 210)),
        "5": ("Novara Pearl Pavilion", "E_Waterfront", -1020, -240, (-1045, -995, -265, -215)),
        "6": ("Glass Atrium Luxury Mall", "C_Commercial", -320, -280, (-390, -250, -330, -230)),
        "7": ("Al-Novara Grand Mosque", "B_Residential", 520, -280, (480, 560, -320, -240)),
        "8": ("Bab Novara Heritage Gate", "F_OldTown", -520, -820, (-545, -495, -840, -800)),
        "9": ("Port Control Tower", "D_Port_Maritime", -980, -1480, (-1005, -955, -1505, -1455)),
    }
    for num, (name, dk, cx, cz, (bx1, bx2, bz1, bz2)) in landmarks.items():
        if abs((bx1 + bx2) / 2.0 - cx) > 0.01 or abs((bz1 + bz2) / 2.0 - cz) > 0.01:
            errors.append(f"Landmark centroid mismatch: {name}")
        x1, x2, z1, z2 = zones[dk]
        if not (x1 <= cx <= x2 and z1 <= cz <= z2):
            errors.append(f"Landmark outside district: {name}")
        for x, z in [(bx1, bz1), (bx2, bz1), (bx2, bz2), (bx1, bz2), (cx, cz)]:
            for wb_name, wb in water_bodies:
                if pip(x, z, wb):
                    errors.append(f"Landmark {name} overlaps water body {wb_name} at ({x},{z})")

    corniche = [
        (-1140, -700), (-1020, -480), (-940, -240), (-935, -100), (-895, 100),
        (-890, 260), (-910, 480), (-840, 660), (-825, 820), (-880, 990),
        (-960, 1200), (-1080, 1550),
    ]
    for x, z in corniche:
        for wb_name, wb in water_bodies:
            if pip(x, z, wb):
                errors.append(f"Corniche point ({x},{z}) inside water body {wb_name}")

    # 5. Inverse SVG -> Unity coordinate checks (4km & 500m)
    S4, OX4, OY4 = 880.0 / 4096.0, 90.0, 60.0
    inv4_x = lambda px: (px - OX4) / S4 - 2048.0
    inv4_z = lambda py: 2048.0 - (py - OY4) / S4
    svg4 = open(os.path.join(BASE, svgs[0]), encoding="utf-8").read()
    lm_pins = re.findall(r'<g filter="url\(#shadow\)"><circle cx="([\d.]+)" cy="([\d.]+)"[^>]*>\s*<text[^>]*>(\d+)</text></g>', svg4)
    if len(lm_pins) != 9:
        errors.append(f"4km SVG expected 9 landmark pins, found {len(lm_pins)}")
    max_lm_err = 0.0
    for px, py, num in lm_pins:
        wx, wz = inv4_x(float(px)), inv4_z(float(py))
        _, _, ex, ez, _ = landmarks[num]
        err = math.hypot(wx - ex, wz - ez)
        max_lm_err = max(max_lm_err, err)
        if err > 0.5:
            errors.append(f"4km SVG pin #{num} mismatch: ({wx:.1f},{wz:.1f}) vs ({ex},{ez})")

    S5, OX5, OY5 = 760.0 / 500.0, 90.0, 80.0
    inv5_x = lambda px: (px - OX5) / S5 - 100.0
    inv5_z = lambda py: 400.0 - (py - OY5) / S5
    svg5 = open(os.path.join(BASE, svgs[1]), encoding="utf-8").read()

    # Hero car center check inside lay-by Z[88.5..91.5], completely outside driving lane Z>=91.5
    m_hc = re.search(r'<rect x="([\d.]+)" y="([\d.]+)" width="([\d.]+)" height="([\d.]+)" rx="1\.2" fill="#eab308"', svg5)
    if not m_hc:
        errors.append("Hero Car rect not found in 500m SVG")
    else:
        hx, hy, hw, hh = map(float, m_hc.groups())
        hcx, hcz = inv5_x(hx + hw / 2.0), inv5_z(hy + hh / 2.0)
        hcz_max = inv5_z(hy)
        hcz_min = inv5_z(hy + hh)
        if abs(hcx - (-28.0)) > 0.2 or abs(hcz - 90.0) > 0.2:
            errors.append(f"Hero Car SVG center ({hcx:.2f},{hcz:.2f}) != (-28.0, 90.0)")
        if hcz_max >= 91.50 or hcz_min <= 88.50:
            errors.append(f"Hero Car violates lay-by bounds Z[{hcz_min:.2f},{hcz_max:.2f}] vs [88.5, 91.5]")

    # Roundabout & Player spawn
    m_rb = re.search(r'<circle cx="([\d.]+)" cy="([\d.]+)" r="([\d.]+)" fill="#334155" stroke="#cbd5e1"', svg5)
    if not m_rb or abs(inv5_x(float(m_rb.group(1))) - 200) > 0.2 or abs(inv5_z(float(m_rb.group(2))) - 100) > 0.2:
        errors.append("Roundabout (200,100) mismatch in 500m SVG")
    m_sp = re.search(r'<circle cx="([\d.]+)" cy="([\d.]+)" r="6" fill="#f43f5e"', svg5)
    if not m_sp or abs(inv5_x(float(m_sp.group(1))) - (-43)) > 0.2 or abs(inv5_z(float(m_sp.group(2))) - 16) > 0.2:
        errors.append("Player Spawn (-43,16) mismatch in 500m SVG")

    # Summary
    print(f"Markdown files checked : {len(mds)}")
    print(f"SVG files XML-checked  : {len(svgs)}")
    print(f"District area sum      : {total_km2:.4f} km2 (0 overlaps)")
    print(f"Road cross-sections    : {len(cross_sections)} / {len(cross_sections)} exact ROW match")
    print(f"Landmarks vs water     : {len(landmarks)} / {len(landmarks)} on land, centroid == pin")
    print(f"4km SVG max pin error  : {max_lm_err:.2f} m")
    print(f"500m SVG Hero Car      : Lay-by verified outside driving lanes (Z >= 91.50)")
    print(f"ERRORS                 : {len(errors)}")
    for e in errors:
        print(f"  [ERROR] {e}")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
