"""
Settlement map icons (parchment ink style) -> Assets/Resources/Map/settlement_icons.png

Atlas layout: three sections side by side, each 8 columns x 6 rows of 128 px cells:
  [ halo | fill | ink ]   (white RGB, coverage in alpha)
The game draws halo (light), then fill tinted with the culture's colour, then ink (dark), so one atlas gives
every culture its own colours. Rows 0-4 are the house silhouette classes of culture.md 5.4
(pitched roof, flat roof, dome/vault, round/conical, tent); columns are the settlement icons:
  0 hamlet, 1 village, 2 village with market, 3 town, 4 walled town, 5 small city, 6 city, 7 great city.
Row 5: 0 ruin, 1 nomad camp (yurt + standard), 2 hunter camp (conical tent), 3 miners' camp, 4 founding party.

Usage: python3 Tools/scripts/make_icons.py [--preview out.png]
"""
import math, os, sys
import cairocffi as cairo
import numpy as np
from PIL import Image

CELL, COLS, ROWS = 128, 8, 6
SECTION_W, H = CELL * COLS, CELL * ROWS
HALO_W, INK_W, DETAIL_W = 20.0, 6.0, 4.0
GROUND = 110.0
SILHOUETTES = ['pitched', 'flat', 'dome', 'round', 'tent']

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Map', 'settlement_icons.png')


class Icon:
    """Collects parts: filled shapes (with an ink outline) and ink-only details."""
    def __init__(self):
        self.parts = []    # (path_fn, roof_shade 0..1)
        self.details = []  # (path_fn, mode) mode: 'stroke' | 'fill'

    def shape(self, fn, shade=0.0):
        self.parts.append((fn, shade))

    def detail(self, fn, mode='stroke'):
        self.details.append((fn, mode))

    def render(self, ctx, layer):
        ctx.set_line_join(cairo.LINE_JOIN_ROUND)
        ctx.set_line_cap(cairo.LINE_CAP_ROUND)
        if layer == 'halo':
            ctx.set_source_rgba(1, 1, 1, 1)
            for fn, _ in self.parts:
                fn(ctx); ctx.fill_preserve(); ctx.set_line_width(HALO_W); ctx.stroke()
            for fn, mode in self.details:
                fn(ctx); ctx.set_line_width(HALO_W * 0.8); ctx.stroke()
        elif layer == 'fill':
            ctx.set_source_rgba(1, 1, 1, 1)
            for fn, _ in self.parts:
                fn(ctx); ctx.fill()
        else:  # ink
            for fn, shade in self.parts:
                if shade > 0:
                    ctx.set_source_rgba(1, 1, 1, shade); fn(ctx); ctx.fill()
                ctx.set_source_rgba(1, 1, 1, 1); fn(ctx); ctx.set_line_width(INK_W); ctx.stroke()
            ctx.set_source_rgba(1, 1, 1, 1)
            for fn, mode in self.details:
                fn(ctx)
                if mode == 'fill': ctx.fill()
                else: ctx.set_line_width(DETAIL_W); ctx.stroke()


# ------------------------------------------------------------------ path helpers

def rect(x, y, w, h):
    def f(c): c.rectangle(x, y, w, h)
    return f

def poly(*pts):
    def f(c):
        c.move_to(*pts[0])
        for p in pts[1:]: c.line_to(*p)
        c.close_path()
    return f

def line(*pts):
    def f(c):
        c.move_to(*pts[0])
        for p in pts[1:]: c.line_to(*p)
    return f

def dome(cx, base, r):
    def f(c):
        c.move_to(cx - r, base); c.arc(cx, base, r, math.pi, 2 * math.pi); c.close_path()
    return f

def crenels(x0, x1, y, n, depth):
    """Ink notches along a wall top."""
    def f(c):
        step = (x1 - x0) / n
        for i in range(n):
            if i % 2 == 1: c.rectangle(x0 + i * step, y, step, depth)
    return f


# ------------------------------------------------------------------ building blocks by silhouette

def house(ic, sil, cx, gy, w, h, door=True):
    x = cx - w / 2
    if sil == 'pitched':
        ic.shape(rect(x, gy - h, w, h))
        ov = w * 0.1
        ic.shape(poly((x - ov, gy - h), (x + w + ov, gy - h), (cx, gy - h - w * 0.55)), shade=0.45)
    elif sil == 'flat':
        hh = h * 1.15
        ic.shape(rect(x, gy - hh, w, hh))
        ic.shape(rect(x - w * 0.06, gy - hh - h * 0.16, w * 1.12, h * 0.16), shade=0.45)
        ic.detail(rect(x + w * 0.2, gy - hh * 0.75, w * 0.14, w * 0.14), 'fill')
        ic.detail(rect(x + w * 0.62, gy - hh * 0.75, w * 0.14, w * 0.14), 'fill')
    elif sil == 'dome':
        ic.shape(rect(x, gy - h, w, h))
        ic.shape(dome(cx, gy - h, w * 0.42), shade=0.45)
    elif sil == 'round':
        hh = h * 0.75
        ic.shape(rect(x + w * 0.05, gy - hh, w * 0.9, hh))
        ic.shape(poly((x - w * 0.12, gy - hh), (x + w * 1.12, gy - hh), (cx, gy - hh - w * 0.62)), shade=0.45)
    else:  # tent (mobile peoples)
        ic.shape(poly((x, gy), (x + w, gy), (cx, gy - h - w * 0.45)), shade=0.25)
        ic.detail(line((cx, gy), (cx, gy - h * 0.6)))
        return
    if door:
        ic.detail(rect(cx - w * 0.09, gy - h * 0.48, w * 0.18, h * 0.48), 'fill')


def tower(ic, sil, cx, gy, w, h):
    x = cx - w / 2
    if sil == 'tent':
        ic.detail(line((cx, gy), (cx, gy - h)))
        ic.shape(poly((cx, gy - h), (cx + w * 1.4, gy - h + w * 0.45), (cx, gy - h + w * 0.9)), shade=0.2)
        return
    ic.shape(rect(x, gy - h, w, h))
    if sil == 'pitched':
        ic.shape(poly((x - w * 0.12, gy - h), (x + w * 1.12, gy - h), (cx, gy - h - w * 1.3)), shade=0.45)
    elif sil == 'flat':
        ic.detail(crenels(x, x + w, gy - h, 3, w * 0.22), 'fill')
    elif sil == 'dome':
        ic.shape(dome(cx, gy - h, w * 0.55), shade=0.45)
    else:  # round
        ic.shape(poly((x - w * 0.2, gy - h), (x + w * 1.2, gy - h), (cx, gy - h - w * 1.1)), shade=0.45)
    ic.detail(rect(cx - w * 0.12, gy - h * 0.7, w * 0.24, w * 0.3), 'fill')


def pennant_pole(ic, cx, gy, h):
    ic.detail(line((cx, gy), (cx, gy - h)))
    ic.shape(poly((cx, gy - h), (cx + 22, gy - h + 7), (cx, gy - h + 14)), shade=0.0)


def wall_band(ic, x0, x1, gy, h, gate=True):
    ic.shape(rect(x0, gy - h, x1 - x0, h))
    ic.detail(crenels(x0, x1, gy - h, max(3, int((x1 - x0) / 9)) | 1, h * 0.22), 'fill')
    if gate:
        cx = (x0 + x1) / 2
        def g(c):
            c.move_to(cx - 8, gy); c.line_to(cx - 8, gy - h * 0.55); c.arc(cx, gy - h * 0.55, 8, math.pi, 2 * math.pi)
            c.line_to(cx + 8, gy); c.close_path()
        ic.detail(g, 'fill')


def wall_tower(ic, sil, cx, gy, w, h):
    tower(ic, 'flat' if sil in ('flat', 'tent') else sil, cx, gy, w, h)


# ------------------------------------------------------------------ the icons

def icon_hamlet(sil):
    ic = Icon(); house(ic, sil, 64, GROUND, 58, 36); return ic

def icon_village(sil):
    ic = Icon()
    house(ic, sil, 50, GROUND, 50, 32)
    tower(ic, sil, 92, GROUND, 18, 54)
    return ic

def icon_village_market(sil):
    ic = icon_village(sil)
    pennant_pole(ic, 16, GROUND, 62)
    return ic

def icon_town(sil):
    ic = Icon()
    house(ic, sil, 36, GROUND - 14, 36, 26, door=False)
    house(ic, sil, 92, GROUND - 12, 36, 26, door=False)
    tower(ic, sil, 64, GROUND - 6, 20, 62)
    house(ic, sil, 30, GROUND, 40, 28)
    house(ic, sil, 96, GROUND, 40, 28)
    return ic

def icon_town_walled(sil):
    ic = Icon()
    house(ic, sil, 38, GROUND - 26, 34, 24, door=False)
    house(ic, sil, 90, GROUND - 26, 34, 24, door=False)
    tower(ic, sil, 64, GROUND - 22, 18, 56)
    wall_band(ic, 10, 118, GROUND, 26)
    return ic

def icon_city(sil, size):
    ic = Icon()
    n_towers = {0: 2, 1: 3, 2: 4}[size]
    wall_h = {0: 26, 1: 28, 2: 30}[size]
    # houses behind
    for i, cx in enumerate(([36, 92], [28, 56, 100], [22, 46, 82, 106])[size]):
        house(ic, sil, cx, GROUND - wall_h + 4, 30 if size < 2 else 26, 22, door=False)
    if size >= 1:
        tower(ic, sil, 64 if size == 1 else 64, GROUND - wall_h + 2, 22, 66 if size == 1 else 72)
    if size == 2:
        tower(ic, sil, 40, GROUND - wall_h + 2, 14, 50)
        tower(ic, sil, 88, GROUND - wall_h + 2, 14, 50)
    wall_band(ic, 8, 120, GROUND, wall_h)
    xs = {2: [12, 116], 3: [12, 64, 116], 4: [12, 47, 81, 116]}[n_towers]
    for x in xs:
        if size >= 1 and x == 64: continue
        wall_tower(ic, sil, x, GROUND, 16, wall_h + 16)
    return ic

def icon_ruin():
    ic = Icon()
    ic.shape(poly((14, GROUND), (14, GROUND - 30), (24, GROUND - 38), (30, GROUND - 26), (40, GROUND - 32), (44, GROUND)))
    ic.shape(poly((56, GROUND), (56, GROUND - 46), (66, GROUND - 52), (72, GROUND - 40), (72, GROUND)))
    ic.shape(poly((86, GROUND), (86, GROUND - 22), (98, GROUND - 28), (112, GROUND - 18), (114, GROUND)))
    ic.detail(line((48, GROUND - 4), (52, GROUND - 8)))
    ic.detail(line((76, GROUND - 3), (82, GROUND - 6)))
    return ic

def icon_camp_nomad():
    ic = Icon()
    for cx, w in ((40, 50), (90, 40)):
        ic.shape(rect(cx - w / 2, GROUND - 20, w, 20))
        ic.shape(dome(cx, GROUND - 20, w * 0.5), shade=0.35)
        ic.detail(rect(cx - 5, GROUND - 14, 10, 14), 'fill')
    # standard: pole with streamers
    ic.detail(line((66, GROUND - 20), (66, GROUND - 84)))
    ic.detail(line((66, GROUND - 84), (80, GROUND - 70)))
    ic.detail(line((66, GROUND - 78), (78, GROUND - 62)))
    ic.shape(dome(66, GROUND - 84, 5))
    return ic

def icon_camp_hunters():
    ic = Icon()
    ic.shape(poly((22, GROUND), (106, GROUND), (64, GROUND - 74)), shade=0.25)
    ic.detail(line((56, GROUND - 82), (72, GROUND - 66)))
    ic.detail(line((72, GROUND - 82), (56, GROUND - 66)))
    ic.detail(poly((58, GROUND), (70, GROUND), (64, GROUND - 26)), 'fill')
    return ic

def icon_camp_miners():
    ic = Icon()
    ic.shape(poly((14, GROUND), (74, GROUND), (44, GROUND - 52)), shade=0.25)
    ic.detail(poly((38, GROUND), (50, GROUND), (44, GROUND - 20)), 'fill')
    # pick
    ic.detail(line((84, GROUND), (108, GROUND - 56)))
    def head(c):
        c.move_to(88, GROUND - 58); c.curve_to(100, GROUND - 68, 114, GROUND - 64, 122, GROUND - 52)
    ic.detail(head)
    return ic

def icon_founding_party():
    ic = Icon()
    for cx, w, h in ((36, 46, 34), (84, 40, 28)):
        ic.shape(poly((cx - w / 2, GROUND), (cx + w / 2, GROUND), (cx, GROUND - h - 14)), shade=0.25)
    ic.detail(line((110, GROUND), (110, GROUND - 60)))
    ic.shape(poly((110, GROUND - 60), (126, GROUND - 54), (110, GROUND - 48)))
    return ic


def icon_at(row, col):
    if row < 5:
        sil = SILHOUETTES[row]
        return [icon_hamlet, icon_village, icon_village_market, icon_town, icon_town_walled,
                lambda s: icon_city(s, 0), lambda s: icon_city(s, 1), lambda s: icon_city(s, 2)][col](sil)
    return [icon_ruin, icon_camp_nomad, icon_camp_hunters, icon_camp_miners, icon_founding_party,
            None, None, None][col]() if col < 5 else None


def build():
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, SECTION_W * 3, H)
    ctx = cairo.Context(surf)
    for s, layer in enumerate(('halo', 'fill', 'ink')):
        for row in range(ROWS):
            for col in range(COLS):
                ic = icon_at(row, col)
                if ic is None: continue
                ctx.save()
                ctx.translate(s * SECTION_W + col * CELL, row * CELL)
                ctx.rectangle(0, 0, CELL, CELL); ctx.clip()
                ic.render(ctx, layer)
                ctx.restore()
    surf.flush()
    buf = np.frombuffer(surf.get_data(), dtype=np.uint8).reshape(H, SECTION_W * 3, 4)
    alpha = buf[:, :, 3].copy()
    rgba = np.empty((H, SECTION_W * 3, 4), np.uint8)
    rgba[:, :, :3] = 255           # white everywhere: no dark fringes when filtered
    rgba[:, :, 3] = alpha
    return Image.fromarray(rgba, 'RGBA')


def preview(atlas, path):
    """Icons tinted on parchment at in-game sizes, for a quick look."""
    a = np.asarray(atlas).astype(np.float32) / 255.0
    bg = np.array([0.93, 0.87, 0.73])
    tints = [np.array(c) for c in ((0.78, 0.36, 0.30), (0.32, 0.50, 0.70), (0.45, 0.62, 0.35), (0.70, 0.55, 0.25), (0.55, 0.42, 0.65))]
    ink = np.array([0.22, 0.16, 0.10]); halo = np.array([0.98, 0.95, 0.86])
    sizes = [20, 28, 40, 64]
    rows_out = []
    for row in range(ROWS):
        line_imgs = []
        for size in sizes:
            for col in range(COLS):
                if icon_at(row, col) is None: continue
                cell = []
                for s in range(3):
                    x0 = s * SECTION_W + col * CELL; y0 = row * CELL
                    im = Image.fromarray((a[y0:y0 + CELL, x0:x0 + CELL, 3] * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)
                    cell.append(np.asarray(im).astype(np.float32) / 255.0)
                tint = tints[row % len(tints)] if row < 5 else np.array([0.6, 0.6, 0.6])
                img = np.ones((size, size, 3)) * bg
                for m, col_c, k in ((cell[0], halo, 0.85), (cell[1], tint, 1.0), (cell[2], ink, 1.0)):
                    img = img * (1 - m[..., None] * k) + col_c * (m[..., None] * k)
                pad = np.ones((max(sizes), size + 6, 3)) * bg
                pad[:size, 3:3 + size] = img
                line_imgs.append(pad)
            line_imgs.append(np.ones((max(sizes), 16, 3)) * bg)
        rows_out.append(np.concatenate(line_imgs, axis=1))
    w = max(r.shape[1] for r in rows_out)
    rows_out = [np.concatenate([r, np.ones((r.shape[0], w - r.shape[1], 3)) * bg], axis=1) for r in rows_out]
    out = np.concatenate(rows_out, axis=0)
    Image.fromarray((out * 255).astype(np.uint8)).save(path)


if __name__ == '__main__':
    atlas = build()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    atlas.save(OUT)
    print('wrote', OUT, atlas.size)
    if '--preview' in sys.argv:
        p = sys.argv[sys.argv.index('--preview') + 1]
        preview(atlas, p); print('preview', p)
