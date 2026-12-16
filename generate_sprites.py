import math
import struct
import zlib
import os

class Canvas:
    def __init__(self, width, height):
        self.width = width
        self.height = height
        # Initialize with transparent pixels (R, G, B, A)
        self.pixels = bytearray(width * height * 4)

    def set_pixel(self, x, y, r, g, b, a=255):
        if 0 <= x < self.width and 0 <= y < self.height:
            idx = (int(y) * self.width + int(x)) * 4
            self.pixels[idx] = int(max(0, min(255, r)))
            self.pixels[idx + 1] = int(max(0, min(255, g)))
            self.pixels[idx + 2] = int(max(0, min(255, b)))
            self.pixels[idx + 3] = int(max(0, min(255, a)))

    def blend_pixel(self, x, y, r, g, b, a=255):
        if 0 <= x < self.width and 0 <= y < self.height:
            idx = (int(y) * self.width + int(x)) * 4
            src_a = a / 255.0
            dst_a = self.pixels[idx + 3] / 255.0
            out_a = src_a + dst_a * (1.0 - src_a)
            if out_a > 0.001:
                out_r = (r * src_a + self.pixels[idx] * dst_a * (1.0 - src_a)) / out_a
                out_g = (g * src_a + self.pixels[idx + 1] * dst_a * (1.0 - src_a)) / out_a
                out_b = (b * src_a + self.pixels[idx + 2] * dst_a * (1.0 - src_a)) / out_a
                self.pixels[idx] = int(max(0, min(255, out_r)))
                self.pixels[idx + 1] = int(max(0, min(255, out_g)))
                self.pixels[idx + 2] = int(max(0, min(255, out_b)))
                self.pixels[idx + 3] = int(max(0, min(255, out_a * 255)))

    def fill(self, r, g, b, a=255):
        for i in range(self.width * self.height):
            idx = i * 4
            self.pixels[idx] = r
            self.pixels[idx + 1] = g
            self.pixels[idx + 2] = b
            self.pixels[idx + 3] = a

    def fill_rect(self, x0, y0, w, h, r, g, b, a=255):
        for y in range(int(y0), int(y0 + h)):
            for x in range(int(x0), int(x0 + w)):
                self.blend_pixel(x, y, r, g, b, a)

    def draw_rect(self, x0, y0, w, h, r, g, b, a=255, thickness=1):
        for t in range(thickness):
            for x in range(int(x0), int(x0 + w)):
                self.blend_pixel(x, y0 + t, r, g, b, a)
                self.blend_pixel(x, y0 + h - 1 - t, r, g, b, a)
            for y in range(int(y0), int(y0 + h)):
                self.blend_pixel(x0 + t, y, r, g, b, a)
                self.blend_pixel(x0 + w - 1 - t, y, r, g, b, a)

    def fill_circle(self, cx, cy, radius, r, g, b, a=255):
        r_sq = radius * radius
        for y in range(int(cy - radius - 1), int(cy + radius + 2)):
            for x in range(int(cx - radius - 1), int(cx + radius + 2)):
                dist_sq = (x - cx) ** 2 + (y - cy) ** 2
                if dist_sq <= r_sq:
                    # anti-aliasing edge
                    dist = math.sqrt(dist_sq)
                    alpha = a
                    if dist > radius - 1.0:
                        alpha = int(a * max(0.0, min(1.0, radius - dist)))
                    self.blend_pixel(x, y, r, g, b, alpha)

    def radial_glow(self, cx, cy, radius, r, g, b, max_a=255, power=1.5):
        for y in range(int(cy - radius - 1), int(cy + radius + 2)):
            for x in range(int(cx - radius - 1), int(cx + radius + 2)):
                dist = math.hypot(x - cx, y - cy)
                if dist < radius:
                    norm = 1.0 - (dist / radius)
                    factor = math.pow(norm, power)
                    alpha = int(max_a * factor)
                    self.blend_pixel(x, y, r, g, b, alpha)

    def draw_line(self, x0, y0, x1, y1, r, g, b, a=255, thickness=1):
        dx = abs(x1 - x0)
        dy = -abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx + dy
        cx, cy = x0, y0
        while True:
            for tx in range(-thickness // 2, thickness // 2 + 1):
                for ty in range(-thickness // 2, thickness // 2 + 1):
                    self.blend_pixel(cx + tx, cy + ty, r, g, b, a)
            if cx == x1 and cy == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                cx += sx
            if e2 <= dx:
                err += dx
                cy += sy

    def fill_polygon(self, points, r, g, b, a=255):
        # Scanline polygon fill
        if len(points) < 3:
            return
        min_y = max(0, int(min(p[1] for p in points)))
        max_y = min(self.height - 1, int(max(p[1] for p in points)))
        for y in range(min_y, max_y + 1):
            nodes = []
            j = len(points) - 1
            for i in range(len(points)):
                p1 = points[i]
                p2 = points[j]
                if (p1[1] < y and p2[1] >= y) or (p2[1] < y and p1[1] >= y):
                    x = p1[0] + (y - p1[1]) / (p2[1] - p1[1]) * (p2[0] - p1[0])
                    nodes.append(x)
                j = i
            nodes.sort()
            for k in range(0, len(nodes), 2):
                if k + 1 < len(nodes):
                    x_start = max(0, int(nodes[k]))
                    x_end = min(self.width - 1, int(nodes[k + 1]))
                    for x in range(x_start, x_end + 1):
                        self.blend_pixel(x, y, r, g, b, a)

    def save_png(self, filepath):
        raw = bytearray()
        row_bytes = self.width * 4
        for y in range(self.height):
            raw.append(0)  # filter: None
            offset = y * row_bytes
            raw.extend(self.pixels[offset : offset + row_bytes])
        compressed = zlib.compress(bytes(raw), 9)
        
        png = bytearray(b'\x89PNG\r\n\x1a\n')
        ihdr = struct.pack('>IIBBBBB', self.width, self.height, 8, 6, 0, 0, 0)
        png.extend(struct.pack('>I', len(ihdr)) + b'IHDR' + ihdr + struct.pack('>I', zlib.crc32(b'IHDR' + ihdr) & 0xffffffff))
        png.extend(struct.pack('>I', len(compressed)) + b'IDAT' + compressed + struct.pack('>I', zlib.crc32(b'IDAT' + compressed) & 0xffffffff))
        png.extend(struct.pack('>I', 0) + b'IEND' + struct.pack('>I', zlib.crc32(b'IEND') & 0xffffffff))
        
        os.makedirs(os.path.dirname(os.path.abspath(filepath)), exist_ok=True)
        with open(filepath, 'wb') as f:
            f.write(png)
        print(f"Generated {filepath} ({self.width}x{self.height})")


def generate_spaceship(bank_angle=0.0):
    # Render at 4x (512x512) and downsample to original 128x128 for crisp, anti-aliased front & edges
    S = 4.0
    w, h = 512, 512
    c = Canvas(w, h)
    
    # Center is at (64*S, 70*S)
    rad = math.radians(bank_angle)
    cos_a = math.cos(rad)
    sin_a = math.sin(rad)
    
    def transform(x, y):
        cx, cy = 64.0 * S, 70.0 * S
        dx = x * S - cx
        dy = y * S - cy
        rx = dx * cos_a - dy * sin_a + cx
        ry = dx * sin_a + dy * cos_a + cy
        return (rx, ry)
    
    def t_poly(pts):
        return [transform(p[0], p[1]) for p in pts]

    def draw_poly_outline(pts, r, g, b, a, width=1):
        tpts = t_poly(pts)
        for i in range(len(tpts)):
            p1 = tpts[i]
            p2 = tpts[(i + 1) % len(tpts)]
            c.draw_line(int(round(p1[0])), int(round(p1[1])), int(round(p2[0])), int(round(p2[1])), r, g, b, a, width)

    def draw_seg(p1, p2, r, g, b, a, width=1):
        tp1 = transform(p1[0], p1[1])
        tp2 = transform(p2[0], p2[1])
        c.draw_line(int(round(tp1[0])), int(round(tp1[1])), int(round(tp2[0])), int(round(tp2[1])), r, g, b, a, width)

    # Drop shadow / engine glow
    t_glow1 = transform(46, 100)
    t_glow2 = transform(82, 100)
    c.radial_glow(t_glow1[0], t_glow1[1], int(22 * S), 0, 200, 255, 110, 2.2)
    c.radial_glow(t_glow2[0], t_glow2[1], int(22 * S), 0, 200, 255, 110, 2.2)

    # 1. Stepped 3D swept wings + shadowed underbelly
    # Underbelly shadow beneath wings for 3D depth
    underbelly = [(64, 24), (10, 90), (26, 100), (46, 101), (82, 101), (102, 100), (118, 90)]
    c.fill_polygon(t_poly(underbelly), 10, 15, 26, 230)

    # Main outer wings (stepped starfighter profile, not a plain triangle)
    wing_pts = [
        (64, 16), (56, 36), (42, 50), (12, 84), (20, 95), (38, 90),
        (46, 98), (64, 96), (82, 98),
        (90, 90), (108, 95), (116, 84), (86, 50), (72, 36)
    ]
    c.fill_polygon(t_poly(wing_pts), 28, 42, 68, 255)

    # Recessed wing armor panels with 3D directional shading (lit left, shadowed right)
    wing_panel_l = [(46, 54), (17, 84), (25, 92), (42, 85)]
    wing_panel_r = [(82, 54), (111, 84), (103, 92), (86, 85)]
    c.fill_polygon(t_poly(wing_panel_l), 36, 54, 86, 255)
    c.fill_polygon(t_poly(wing_panel_r), 18, 28, 46, 255)

    # Cast shadow where wings meet the raised fuselage
    wing_ao_l = [(54, 42), (42, 52), (37, 86), (44, 86)]
    wing_ao_r = [(74, 42), (86, 52), (91, 86), (84, 86)]
    c.fill_polygon(t_poly(wing_ao_l), 12, 18, 32, 200)
    c.fill_polygon(t_poly(wing_ao_r), 10, 15, 26, 220)
    
    # 2. Raised 3D fuselage with angled side walls & directional lighting
    hull_pts = [(64, 16), (52, 40), (38, 86), (46, 97), (82, 97), (90, 86), (76, 40)]
    c.fill_polygon(t_poly(hull_pts), 200, 216, 238, 255)
    # Angled side fuselage bevels (darker on right for 3D form)
    side_bevel_l = [(52, 40), (38, 86), (46, 97), (52, 74)]
    side_bevel_r = [(76, 40), (90, 86), (82, 97), (76, 74)]
    c.fill_polygon(t_poly(side_bevel_l), 185, 204, 230, 255)
    c.fill_polygon(t_poly(side_bevel_r), 135, 158, 190, 255)
    # Upper fuselage deck (lit top-left, shaded top-right)
    spine_l = [(64, 16), (52, 74), (64, 97)]
    spine_r = [(64, 16), (76, 74), (64, 97)]
    c.fill_polygon(t_poly(spine_l), 232, 242, 255, 255)
    c.fill_polygon(t_poly(spine_r), 172, 192, 220, 255)
    
    # 3. 3D Cockpit glass canopy with rim & cast shadow
    canopy_shadow = [(64, 29), (49, 67), (64, 76), (79, 67)]
    c.fill_polygon(t_poly(canopy_shadow), 20, 35, 60, 160)
    canopy_pts = [(64, 28), (52, 65), (64, 73), (76, 65)]
    c.fill_polygon(t_poly(canopy_pts), 0, 195, 245, 245)
    # Shaded right half of canopy for 3D curvature
    canopy_dark = [(64, 28), (64, 73), (76, 65)]
    c.fill_polygon(t_poly(canopy_dark), 0, 145, 210, 230)
    canopy_highlight = [(64, 32), (56, 56), (64, 62)]
    c.fill_polygon(t_poly(canopy_highlight), 215, 255, 255, 235)
    draw_poly_outline(canopy_pts, 140, 245, 255, 255, 2)
    
    # 4. Wing accent stripes
    left_stripe = [(20, 85), (34, 82), (43, 90), (29, 93)]
    right_stripe = [(108, 85), (94, 82), (85, 90), (99, 93)]
    c.fill_polygon(t_poly(left_stripe), 0, 175, 255, 255)
    c.fill_polygon(t_poly(right_stripe), 0, 130, 215, 255)
    
    # Wingtip stabilizer fins
    left_fin = [(12, 84), (10, 65), (20, 79)]
    right_fin = [(116, 84), (118, 65), (108, 79)]
    c.fill_polygon(t_poly(left_fin), 0, 240, 255, 255)
    c.fill_polygon(t_poly(right_fin), 0, 195, 235, 255)
    draw_poly_outline(left_fin, 200, 255, 255, 255, 2)
    draw_poly_outline(right_fin, 160, 235, 255, 255, 2)
    
    # 5. Twin tail stabilizer fins + cast shadows onto hull
    vfin_shadow_l = [(49, 73), (44, 52), (52, 78)]
    vfin_shadow_r = [(79, 73), (84, 52), (76, 78)]
    c.fill_polygon(t_poly(vfin_shadow_l), 60, 80, 110, 140)
    c.fill_polygon(t_poly(vfin_shadow_r), 50, 70, 100, 160)
    vfin_l = [(49, 73), (47, 46), (54, 77)]
    vfin_r = [(79, 73), (81, 46), (74, 77)]
    c.fill_polygon(t_poly(vfin_l), 140, 170, 205, 255)
    c.fill_polygon(t_poly(vfin_r), 100, 130, 165, 255)
    draw_poly_outline(vfin_l, 220, 240, 255, 200, 2)
    draw_poly_outline(vfin_r, 180, 205, 235, 200, 2)

    # Crisp fuselage & panel seam lines
    draw_poly_outline(hull_pts, 130, 165, 205, 255, 2)
    draw_seg((64, 16), (64, 28), 255, 255, 255, 220, 2)
    draw_seg((64, 73), (64, 96), 110, 140, 175, 220, 2)

    # 6. Twin Rocket Exhaust Thruster Nozzles (Rear) with 3D shadowed housing
    for nx, ny in [(46, 96), (82, 96)]:
        tp = transform(nx, ny)
        c.fill_circle(tp[0], tp[1], int(10.8 * S), 18, 22, 32, 255)    # Dark 3D outer housing shadow
        c.fill_circle(tp[0], tp[1], int(9.6 * S), 52, 60, 76, 255)     # Metallic nozzle ring
        c.fill_circle(tp[0], tp[1], int(7.8 * S), 16, 20, 26, 255)     # Inner dark housing
        c.fill_circle(tp[0], tp[1], int(6.0 * S), 255, 115, 0, 255)    # Superheated orange core
        c.fill_circle(tp[0], tp[1], int(3.0 * S), 255, 242, 185, 255)  # White-hot blast center

    # 7. Crisp outer edge bevels / cyan rim
    draw_poly_outline(wing_pts, 0, 230, 255, 235, 3)

    # Downsample 512x512 -> 128x128 (4x4 supersampling) for crisp, non-pixelated edges
    out_w, out_h = 128, 128
    out = Canvas(out_w, out_h)
    src_px = c.pixels
    dst_px = out.pixels
    for oy in range(out_h):
        sy0 = oy * 4
        for ox in range(out_w):
            sx0 = ox * 4
            r_sum = g_sum = b_sum = a_sum = 0
            for dy in range(4):
                row_off = (sy0 + dy) * w + sx0
                for dx in range(4):
                    idx = (row_off + dx) * 4
                    a = src_px[idx + 3]
                    r_sum += src_px[idx] * a
                    g_sum += src_px[idx + 1] * a
                    b_sum += src_px[idx + 2] * a
                    a_sum += a
            d_idx = (oy * out_w + ox) * 4
            if a_sum > 0:
                dst_px[d_idx] = min(255, r_sum // a_sum)
                dst_px[d_idx + 1] = min(255, g_sum // a_sum)
                dst_px[d_idx + 2] = min(255, b_sum // a_sum)
                dst_px[d_idx + 3] = min(255, a_sum // 16)
    return out


def generate_thruster_flame():
    w, h = 64, 96
    c = Canvas(w, h)
    # Twin rocket plumes
    for cx in [20, 44]:
        # Outer plasma haze
        c.radial_glow(cx, 20, 18, 0, 150, 255, 180, 1.2)
        # Main flame cone
        flame_outer = [(cx - 10, 4), (cx + 10, 4), (cx + 5, 45), (cx, 80), (cx - 5, 45)]
        c.fill_polygon(flame_outer, 255, 100, 0, 220)
        # Inner hotter yellow core
        flame_mid = [(cx - 6, 4), (cx + 6, 4), (cx + 3, 30), (cx, 55), (cx - 3, 30)]
        c.fill_polygon(flame_mid, 255, 210, 30, 240)
        # Pure white/cyan ignition core
        flame_core = [(cx - 3, 4), (cx + 3, 4), (cx + 1, 16), (cx, 30), (cx - 1, 16)]
        c.fill_polygon(flame_core, 230, 255, 255, 255)
    return c


def generate_road_tile(style="normal"):
    w, h = 128, 128
    c = Canvas(w, h)
    
    if style == "normal":
        # Sci-Fi Cyber Grid Road Tile
        # Base slate dark metallic background
        c.fill(16, 22, 34, 255)
        # Bevel outer border
        c.draw_rect(0, 0, w, h, 0, 180, 240, 255, 4)
        c.draw_rect(4, 4, w - 8, h - 8, 30, 50, 75, 255, 2)
        # Grid lines
        for step in [32, 64, 96]:
            c.draw_line(step, 6, step, h - 6, 0, 140, 200, 140, 1)
            c.draw_line(6, step, w - 6, step, 0, 140, 200, 140, 1)
        # Glowing tech corner bolts
        for cx in [12, w - 12]:
            for cy in [12, h - 12]:
                c.fill_circle(cx, cy, 3, 0, 255, 255, 240)
        # Central glowing circuit accent
        c.fill_rect(58, 20, 12, 88, 0, 200, 255, 180)
        c.fill_rect(62, 24, 4, 80, 220, 255, 255, 240)

    elif style == "dark":
        # Dark Space Slick Road Tile
        c.fill(10, 12, 18, 255)
        c.draw_rect(0, 0, w, h, 80, 40, 140, 255, 3)
        c.draw_rect(3, 3, w - 6, h - 6, 25, 20, 40, 255, 2)
        for step in [32, 64, 96]:
            c.draw_line(step, 8, step, h - 8, 60, 30, 100, 80, 1)
            c.draw_line(8, step, w - 8, step, 60, 30, 100, 80, 1)

    elif style == "boost":
        # Boost / Speed Pad (Bright Neon Gold/Emerald with Chevrons)
        c.fill(18, 28, 20, 255)
        c.draw_rect(0, 0, w, h, 0, 255, 120, 255, 4)
        # Glowing forward Chevrons (>>> pointing forward/upward)
        for y_offset in [25, 60, 95]:
            chevron = [(64, y_offset - 16), (100, y_offset + 10), (84, y_offset + 10), (64, y_offset - 4), (44, y_offset + 10), (28, y_offset + 10)]
            c.fill_polygon(chevron, 0, 255, 140, 240)
            c.draw_line(64, y_offset - 16, 100, y_offset + 10, 255, 255, 200, 255, 2)
            c.draw_line(64, y_offset - 16, 28, y_offset + 10, 255, 255, 200, 255, 2)

    elif style == "hazard":
        # Hazard Warning stripes (Yellow & Black caution stripes)
        c.fill(20, 20, 20, 255)
        c.draw_rect(0, 0, w, h, 255, 180, 0, 255, 4)
        stripe_w = 20
        for i in range(-w, w * 2, stripe_w * 2):
            pts = [(i, 0), (i + stripe_w, 0), (i + stripe_w - h, h), (i - h, h)]
            c.fill_polygon(pts, 255, 190, 0, 240)
        c.draw_rect(4, 4, w - 8, h - 8, 255, 50, 0, 200, 2)

    elif style == "finish":
        # Finish Line Platform (Neon emerald green and cyan checkered victory road)
        c.fill(10, 40, 30, 255)
        c.draw_rect(0, 0, w, h, 0, 255, 180, 255, 5)
        tile_size = 16
        for ty in range(0, h, tile_size):
            for tx in range(0, w, tile_size):
                if ((tx // tile_size) + (ty // tile_size)) % 2 == 0:
                    c.fill_rect(tx + 1, ty + 1, tile_size - 2, tile_size - 2, 0, 240, 160, 230)
                else:
                    c.fill_rect(tx + 1, ty + 1, tile_size - 2, tile_size - 2, 10, 80, 60, 230)
        # Victory glow banner in center
        c.fill_rect(10, 48, w - 20, 32, 0, 255, 180, 160)
        c.draw_rect(10, 48, w - 20, 32, 255, 255, 255, 240, 2)
        # "CLEAR" / Star motif
        c.fill_circle(64, 64, 8, 255, 255, 255, 255)

    return c


def generate_obstacle():
    w, h = 128, 128
    c = Canvas(w, h)
    # Futuristic red/crimson hazard cube
    c.fill_circle(64, 64, 56, 255, 30, 60, 60) # Ambient red glow
    # Barrier diamond/hex shape
    hex_pts = [(64, 14), (110, 40), (110, 88), (64, 114), (18, 88), (18, 40)]
    c.fill_polygon(hex_pts, 40, 10, 20, 255)
    
    # Outer neon crimson border
    for i in range(len(hex_pts)):
        p1 = hex_pts[i]
        p2 = hex_pts[(i + 1) % len(hex_pts)]
        c.draw_line(p1[0], p1[1], p2[0], p2[1], 255, 40, 80, 255, 4)
        
    # Warning exclamation / hazard core
    core_pts = [(64, 28), (96, 48), (96, 80), (64, 100), (32, 80), (32, 48)]
    c.fill_polygon(core_pts, 180, 20, 45, 240)
    
    # Warning triangle in middle
    tri_pts = [(64, 40), (84, 82), (44, 82)]
    c.fill_polygon(tri_pts, 255, 220, 0, 255)
    c.fill_rect(62, 52, 4, 16, 20, 20, 20, 255)
    c.fill_rect(62, 72, 4, 5, 20, 20, 20, 255)
    return c


def generate_finish_arch():
    w, h = 256, 256
    c = Canvas(w, h)
    # Massive futuristic gate spanning the finish line
    # Left pylon
    c.fill_polygon([(20, 240), (45, 240), (40, 60), (15, 60)], 30, 50, 70, 255)
    c.fill_polygon([(25, 240), (40, 240), (36, 65), (21, 65)], 0, 220, 255, 255)
    # Right pylon
    c.fill_polygon([(211, 240), (236, 240), (241, 60), (216, 60)], 30, 50, 70, 255)
    c.fill_polygon([(216, 240), (231, 240), (235, 65), (220, 65)], 0, 220, 255, 255)
    
    # Top Arch crossbeam
    arch_pts = [(15, 60), (241, 60), (220, 20), (36, 20)]
    c.fill_polygon(arch_pts, 20, 40, 60, 255)
    c.draw_rect(24, 26, 208, 28, 0, 255, 200, 255, 3)
    c.fill_rect(28, 30, 200, 20, 0, 180, 140, 200)
    
    # Glowing Energy portal field between pylons
    for y in range(65, 240, 8):
        c.draw_line(42, y, 214, y, 0, 255, 200, 45, 2)
    c.radial_glow(128, 40, 60, 0, 255, 220, 180, 1.5)
    c.fill_circle(128, 40, 12, 255, 255, 255, 255)
    return c


def generate_space_skybox():
    w, h = 512, 512
    c = Canvas(w, h)
    # Deep space gradient
    for y in range(h):
        ratio = y / h
        r = int(6 + 18 * ratio)
        g = int(8 + 14 * ratio)
        b = int(22 + 40 * ratio)
        c.fill_rect(0, y, w, 1, r, g, b, 255)
        
    # Nebula cosmic clouds
    c.radial_glow(140, 160, 140, 70, 20, 120, 90, 1.8)
    c.radial_glow(380, 320, 180, 15, 60, 130, 100, 1.6)
    c.radial_glow(260, 220, 100, 0, 120, 140, 70, 1.5)
    
    # Distant glowing celestial body / moon
    c.radial_glow(420, 90, 45, 0, 200, 255, 160, 1.5)
    c.fill_circle(420, 90, 24, 180, 230, 255, 255)
    c.fill_circle(426, 86, 20, 140, 200, 240, 255)
    
    # Starfield (deterministic pseudo-random stars)
    seed = 1337
    def prng():
        nonlocal seed
        seed = (seed * 1103515245 + 12345) & 0x7fffffff
        return seed / 0x7fffffff

    for _ in range(250):
        sx = int(prng() * w)
        sy = int(prng() * h)
        bright = prng()
        size = 1
        if bright > 0.94:
            size = 2
            c.fill_circle(sx, sy, size, 255, 255, 255, 255)
            c.radial_glow(sx, sy, 6, 180, 220, 255, 140, 1.2)
        elif bright > 0.8:
            c.fill_circle(sx, sy, 1, 220, 240, 255, 220)
        else:
            c.set_pixel(sx, sy, int(150 + 105 * bright), int(160 + 95 * bright), 255, int(160 + 95 * bright))
            
    return c


def generate_ship_shadow():
    w, h = 64, 64
    c = Canvas(w, h)
    # Smooth drop shadow oval
    cx, cy = 32, 32
    rx, ry = 24, 12
    for y in range(int(cy - ry - 2), int(cy + ry + 3)):
        for x in range(int(cx - rx - 2), int(cx + rx + 3)):
            dist = math.hypot((x - cx) / rx, (y - cy) / ry)
            if dist < 1.0:
                alpha = int(160 * math.pow(1.0 - dist, 1.2))
                c.blend_pixel(x, y, 0, 0, 0, alpha)
    return c


def generate_star_particle():
    w, h = 32, 32
    c = Canvas(w, h)
    c.radial_glow(16, 16, 15, 0, 220, 255, 240, 1.8)
    c.fill_circle(16, 16, 4, 255, 255, 255, 255)
    c.draw_line(16, 2, 16, 30, 255, 255, 255, 200, 1)
    c.draw_line(2, 16, 30, 16, 255, 255, 255, 200, 1)
    return c


def generate_ui_speedometer():
    w, h = 256, 64
    c = Canvas(w, h)
    # Sci-Fi speedometer background frame
    c.fill_polygon([(10, 54), (30, 10), (246, 10), (226, 54)], 15, 22, 35, 220)
    c.draw_line(10, 54, 30, 10, 0, 200, 255, 255, 2)
    c.draw_line(30, 10, 246, 10, 0, 200, 255, 255, 2)
    c.draw_line(246, 10, 226, 54, 0, 200, 255, 255, 2)
    c.draw_line(226, 54, 10, 54, 0, 200, 255, 255, 2)
    
    # Gauge ticks
    for i in range(12):
        tx = 40 + i * 15
        ty = 46 - (i * 2)
        c.fill_polygon([(tx, ty), (tx + 10, ty), (tx + 8, ty - 18), (tx - 2, ty - 18)], 0, 220, 255, 180)
    return c


def main():
    base_dir = "Assets/Sprites"
    os.makedirs(base_dir, exist_ok=True)
    
    print("Generating Skylanes Sprites...")
    # 1. Spaceship variants (straight, left banking, right banking)
    generate_spaceship(0.0).save_png(f"{base_dir}/spaceship.png")
    generate_spaceship(-22.0).save_png(f"{base_dir}/spaceship_left.png")
    generate_spaceship(22.0).save_png(f"{base_dir}/spaceship_right.png")
    
    # 2. Thruster Flame
    generate_thruster_flame().save_png(f"{base_dir}/thruster_flame.png")
    
    # 3. Road tiles
    generate_road_tile("normal").save_png(f"{base_dir}/road_tile.png")
    generate_road_tile("dark").save_png(f"{base_dir}/road_tile_dark.png")
    generate_road_tile("boost").save_png(f"{base_dir}/road_tile_boost.png")
    generate_road_tile("hazard").save_png(f"{base_dir}/road_tile_hazard.png")
    generate_road_tile("finish").save_png(f"{base_dir}/road_tile_finish.png")
    
    # 4. Obstacle & Finish Arch
    generate_obstacle().save_png(f"{base_dir}/obstacle.png")
    generate_finish_arch().save_png(f"{base_dir}/finish_arch.png")
    
    # 5. Background & particles & shadow & UI
    generate_space_skybox().save_png(f"{base_dir}/space_nebula.png")
    generate_ship_shadow().save_png(f"{base_dir}/ship_shadow.png")
    generate_star_particle().save_png(f"{base_dir}/star_particle.png")
    generate_ui_speedometer().save_png(f"{base_dir}/ui_speedometer.png")
    
    # Also copy to PlayablePreview for instant in-browser test
    preview_dir = "PlayablePreview/sprites"
    os.makedirs(preview_dir, exist_ok=True)
    for fname in os.listdir(base_dir):
        if fname.endswith(".png"):
            src = os.path.join(base_dir, fname)
            dst = os.path.join(preview_dir, fname)
            with open(src, "rb") as sf, open(dst, "wb") as df:
                df.write(sf.read())
    print("All sprites generated successfully!")

if __name__ == "__main__":
    main()
