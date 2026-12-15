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
    # Width 128, Height 128
    # Seen from rear/top angle, flying forward away from camera into screen
    w, h = 128, 128
    c = Canvas(w, h)
    
    # Center is at (64, 64)
    # If bank_angle != 0, rotate coords around center
    rad = math.radians(bank_angle)
    cos_a = math.cos(rad)
    sin_a = math.sin(rad)
    
    def transform(x, y):
        # Relative to (64, 70)
        cx, cy = 64.0, 70.0
        dx = x - cx
        dy = y - cy
        rx = dx * cos_a - dy * sin_a + cx
        ry = dx * sin_a + dy * cos_a + cy
        return (rx, ry)
    
    def t_poly(pts):
        return [transform(p[0], p[1]) for p in pts]

    # Drop shadow / engine glow
    t_glow1 = transform(46, 100)
    t_glow2 = transform(82, 100)
    c.radial_glow(t_glow1[0], t_glow1[1], 24, 0, 200, 255, 120, 2.0)
    c.radial_glow(t_glow2[0], t_glow2[1], 24, 0, 200, 255, 120, 2.0)

    # 1. Main outer wings (delta shape)
    # Wing points: Nose=(64, 20), Left Tip=(14, 88), Left Engine=(40, 96), Right Engine=(88, 96), Right Tip=(114, 88)
    wing_pts = [(64, 20), (14, 88), (28, 96), (42, 94), (64, 98), (86, 94), (100, 96), (114, 88)]
    c.fill_polygon(t_poly(wing_pts), 28, 40, 62, 255) # Deep navy blue base
    
    # 2. Main fuselage armor plating (lighter blue/white-metallic)
    hull_pts = [(64, 20), (38, 86), (46, 96), (82, 96), (90, 86)]
    c.fill_polygon(t_poly(hull_pts), 210, 225, 245, 255) # Sleek metallic pearl
    
    # 3. Cockpit glass canopy
    canopy_pts = [(64, 30), (52, 65), (64, 72), (76, 65)]
    c.fill_polygon(t_poly(canopy_pts), 0, 210, 255, 230) # Glowing cyan visor
    canopy_highlight = [(64, 34), (58, 55), (64, 60)]
    c.fill_polygon(t_poly(canopy_highlight), 200, 255, 255, 220) # Bright specular reflection
    
    # 4. Wing accent stripes and panels
    left_stripe = [(22, 86), (36, 84), (46, 92), (32, 94)]
    right_stripe = [(106, 86), (92, 84), (82, 92), (96, 94)]
    c.fill_polygon(t_poly(left_stripe), 0, 160, 255, 255)
    c.fill_polygon(t_poly(right_stripe), 0, 160, 255, 255)
    
    # Wingtip stabilizer fins
    left_fin = [(14, 88), (12, 70), (20, 82)]
    right_fin = [(114, 88), (116, 70), (108, 82)]
    c.fill_polygon(t_poly(left_fin), 0, 240, 255, 255)
    c.fill_polygon(t_poly(right_fin), 0, 240, 255, 255)
    
    # 5. Twin tail stabilizer fins (vertical fins viewed from behind)
    vfin_l = [(50, 72), (48, 48), (54, 76)]
    vfin_r = [(78, 72), (80, 48), (74, 76)]
    c.fill_polygon(t_poly(vfin_l), 120, 150, 185, 255)
    c.fill_polygon(t_poly(vfin_r), 160, 190, 220, 255)

    # 6. Twin Rocket Exhaust Thruster Nozzles (Rear)
    for nx, ny in [(46, 96), (82, 96)]:
        tp = transform(nx, ny)
        c.fill_circle(tp[0], tp[1], 10, 40, 45, 55, 255)      # Outer nozzle ring
        c.fill_circle(tp[0], tp[1], 8, 20, 25, 32, 255)       # Inner dark housing
        c.fill_circle(tp[0], tp[1], 6, 255, 120, 0, 255)      # Superheated orange core
        c.fill_circle(tp[0], tp[1], 3, 255, 240, 180, 255)    # White-hot blast center

    # 7. Sleek edge bevels / outlines for 3D depth
    for i in range(len(wing_pts)):
        p1 = t_poly([wing_pts[i]])[0]
        p2 = t_poly([wing_pts[(i + 1) % len(wing_pts)]])[0]
        c.draw_line(int(p1[0]), int(p1[1]), int(p2[0]), int(p2[1]), 0, 220, 255, 180, 2)
        
    return c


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
