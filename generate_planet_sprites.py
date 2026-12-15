import math
import os
import struct
import zlib


def make_png(width, height, rgba_bytes):
    raw = bytearray()
    row_bytes = width * 4
    for y in range(height):
        raw.append(0)
        off = y * row_bytes
        raw.extend(rgba_bytes[off : off + row_bytes])
    compressed = zlib.compress(bytes(raw), 9)

    png = bytearray(b"\x89PNG\r\n\x1a\n")
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    png.extend(struct.pack(">I", len(ihdr)) + b"IHDR" + ihdr + struct.pack(">I", zlib.crc32(b"IHDR" + ihdr) & 0xFFFFFFFF))
    png.extend(struct.pack(">I", len(compressed)) + b"IDAT" + compressed + struct.pack(">I", zlib.crc32(b"IDAT" + compressed) & 0xFFFFFFFF))
    png.extend(struct.pack(">I", 0) + b"IEND" + struct.pack(">I", zlib.crc32(b"IEND") & 0xFFFFFFFF))
    return bytes(png)


def clamp(v, lo=0.0, hi=255.0):
    return lo if v < lo else (hi if v > hi else v)


def lerp(a, b, t):
    return a + (b - a) * t


def smoothstep(edge0, edge1, x):
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def hash2d(ix, iy, seed):
    n = (ix * 374761393 + iy * 668265263 + seed * 1442695041) & 0x7FFFFFFF
    n = (n ^ (n >> 13)) * 1274126177
    return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647.0


def value_noise(x, y, seed):
    ix = int(math.floor(x))
    iy = int(math.floor(y))
    fx = x - ix
    fy = y - iy
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)
    a = hash2d(ix, iy, seed)
    b = hash2d(ix + 1, iy, seed)
    c = hash2d(ix, iy + 1, seed)
    d = hash2d(ix + 1, iy + 1, seed)
    return lerp(lerp(a, b, ux), lerp(c, d, ux), uy)


def fbm(x, y, seed, octaves=4):
    val = 0.0
    amp = 0.5
    freq = 1.0
    for o in range(octaves):
        val += amp * value_noise(x * freq, y * freq, seed + o * 31)
        freq *= 2.05
        amp *= 0.5
    return val


def render_planet(planet_name, size=512):
    pixels = bytearray(size * size * 4)
    cx = size * 0.5
    cy = size * 0.5
    radius = size * 0.39  # Leaves clean margin for atmospheric halo
    halo_radius = size * 0.48

    # Light direction from upper-left-front for dramatic crescent/3D shading
    lx, ly, lz = -0.55, -0.40, 0.73
    l_len = math.sqrt(lx * lx + ly * ly + lz * lz)
    lx, ly, lz = lx / l_len, ly / l_len, lz / l_len

    # Pre-generate deterministic craters for Mercury/Mars
    craters = []
    if planet_name in ("mercury", "mars"):
        seed = 101 if planet_name == "mercury" else 202
        count = 42 if planet_name == "mercury" else 18
        for i in range(count):
            ang = hash2d(i, 1, seed) * math.tau
            dist = math.sqrt(hash2d(i, 2, seed)) * 0.85
            cr_x = math.cos(ang) * dist
            cr_y = math.sin(ang) * dist
            cr_r = 0.04 + hash2d(i, 3, seed) * (0.14 if planet_name == "mercury" else 0.10)
            craters.append((cr_x, cr_y, cr_r))

    # Atmosphere / rim colors
    halo_colors = {
        "mercury": (255, 165, 80),
        "venus": (255, 215, 100),
        "earth": (70, 195, 255),
        "mars": (255, 110, 65),
        "jupiter": (220, 145, 255),
    }
    hr, hg, hb = halo_colors[planet_name]

    for py in range(size):
        dy = (py - cy) / radius
        for px in range(size):
            dx = (px - cx) / radius
            r2 = dx * dx + dy * dy
            r_norm = math.sqrt(r2)
            idx = (py * size + px) * 4

            if r_norm > (halo_radius / radius):
                continue

            if r_norm >= 1.0:
                # Outer atmospheric halo glow
                max_halo = halo_radius / radius
                t = 1.0 - (r_norm - 1.0) / (max_halo - 1.0)
                glow = math.pow(max(0.0, t), 2.4)
                # Stronger on sunlit side
                sun_bias = max(0.25, 0.65 + 0.35 * (dx * lx + dy * ly))
                alpha = int(clamp(glow * 155.0 * sun_bias))
                pixels[idx] = hr
                pixels[idx + 1] = hg
                pixels[idx + 2] = hb
                pixels[idx + 3] = alpha
                continue

            # Inside sphere: compute 3D normal
            nz = math.sqrt(max(0.0, 1.0 - r2))
            nx, ny = dx, dy

            # Spherical UV distortion for 3D curvature feel
            u = math.atan2(nx, nz) * 1.4
            v = math.asin(max(-1.0, min(1.0, ny))) * 1.6

            # Illumination
            ndotl = nx * lx + ny * ly + nz * lz
            diffuse = max(0.03, ndotl)
            # Soft terminator + ambient fill so dark side still shows silhouette subtly
            shade = 0.08 + 0.92 * math.pow(diffuse, 0.85)
            rim = math.pow(1.0 - nz, 3.0) * max(0.15, ndotl + 0.4)

            if planet_name == "mercury":
                n = fbm(u * 2.5 + 3.0, v * 2.5 + 1.0, 11, 4)
                base_r = lerp(118, 198, n)
                base_g = lerp(104, 174, n)
                base_b = lerp(95, 152, n)
                # Crater relief
                for crx, cry, crr in craters:
                    cd = math.hypot(dx - crx, dy - cry)
                    if cd < crr:
                        ct = cd / crr
                        if ct > 0.78:
                            # Bright crater rim
                            rim_boost = (1.0 - abs(ct - 0.89) / 0.11) * 35.0
                            base_r += rim_boost
                            base_g += rim_boost * 0.9
                            base_b += rim_boost * 0.8
                        else:
                            # Darkened crater bowl
                            bowl = (1.0 - ct / 0.78) * 38.0
                            base_r -= bowl
                            base_g -= bowl
                            base_b -= bowl
                r_col = base_r * shade + hr * rim * 0.55
                g_col = base_g * shade + hg * rim * 0.45
                b_col = base_b * shade + hb * rim * 0.30

            elif planet_name == "venus":
                swirl = fbm(u * 1.8, v * 3.2, 29, 4)
                band = 0.5 + 0.5 * math.sin(v * 7.0 + swirl * 4.2)
                detail = fbm(u * 3.8 + swirl * 2.0, v * 5.0, 37, 3)
                mix = band * 0.65 + detail * 0.35
                base_r = lerp(205, 255, mix)
                base_g = lerp(148, 228, mix)
                base_b = lerp(65, 145, mix)
                r_col = base_r * shade + hr * rim * 0.75
                g_col = base_g * shade + hg * rim * 0.65
                b_col = base_b * shade + hb * rim * 0.45

            elif planet_name == "earth":
                land_noise = fbm(u * 2.2 + 4.5, v * 2.2 + 2.2, 53, 5)
                cloud_noise = fbm(u * 3.2 + 1.1, v * 3.6 + 6.4, 71, 4)
                polar = smoothstep(0.72, 0.92, abs(ny))
                if land_noise > 0.53:
                    # Continents (green -> tan mountains)
                    elev = (land_noise - 0.53) / 0.47
                    base_r = lerp(42, 165, elev)
                    base_g = lerp(138, 145, elev)
                    base_b = lerp(58, 95, elev)
                else:
                    # Deep -> coastal ocean
                    depth = land_noise / 0.53
                    base_r = lerp(12, 32, depth)
                    base_g = lerp(52, 132, depth)
                    base_b = lerp(148, 225, depth)
                # Polar ice
                base_r = lerp(base_r, 240, polar)
                base_g = lerp(base_g, 248, polar)
                base_b = lerp(base_b, 255, polar)
                # Clouds
                cloud = smoothstep(0.52, 0.76, cloud_noise) * 0.85
                base_r = lerp(base_r, 250, cloud)
                base_g = lerp(base_g, 252, cloud)
                base_b = lerp(base_b, 255, cloud)
                r_col = base_r * shade + hr * rim * 0.85
                g_col = base_g * shade + hg * rim * 0.90
                b_col = base_b * shade + hb * rim * 1.05

            elif planet_name == "mars":
                dust = fbm(u * 2.4 + 2.0, v * 2.4 + 5.0, 89, 5)
                polar = smoothstep(0.80, 0.95, -ny)
                base_r = lerp(145, 232, dust)
                base_g = lerp(52, 108, dust)
                base_b = lerp(32, 64, dust)
                for crx, cry, crr in craters:
                    cd = math.hypot(dx - crx, dy - cry)
                    if cd < crr:
                        bowl = (1.0 - cd / crr) * 24.0
                        base_r -= bowl
                        base_g -= bowl * 0.7
                        base_b -= bowl * 0.5
                base_r = lerp(base_r, 245, polar)
                base_g = lerp(base_g, 238, polar)
                base_b = lerp(base_b, 235, polar)
                r_col = base_r * shade + hr * rim * 0.75
                g_col = base_g * shade + hg * rim * 0.45
                b_col = base_b * shade + hb * rim * 0.35

            else:  # jupiter
                turb = fbm(u * 2.6, v * 5.2, 113, 4)
                bands = 0.5 + 0.5 * math.sin(v * 14.0 + turb * 2.8)
                fine = 0.5 + 0.5 * math.cos(v * 26.0 + turb * 3.5)
                mix = bands * 0.7 + fine * 0.3
                base_r = lerp(168, 244, mix)
                base_g = lerp(108, 212, mix)
                base_b = lerp(76, 170, mix)

                # Great Red Spot at lower-right quadrant
                spot_dx = (dx - 0.24) / 0.22
                spot_dy = (dy - 0.26) / 0.13
                spot_d = math.hypot(spot_dx, spot_dy)
                if spot_d < 1.0:
                    st = smoothstep(1.0, 0.15, spot_d)
                    swirl_ring = 0.5 + 0.5 * math.sin(spot_d * 10.0)
                    spot_r = lerp(215, 245, swirl_ring)
                    spot_g = lerp(65, 110, swirl_ring)
                    spot_b = lerp(45, 72, swirl_ring)
                    base_r = lerp(base_r, spot_r, st * 0.92)
                    base_g = lerp(base_g, spot_g, st * 0.92)
                    base_b = lerp(base_b, spot_b, st * 0.92)

                r_col = base_r * shade + hr * rim * 0.65
                g_col = base_g * shade + hg * rim * 0.45
                b_col = base_b * shade + hb * rim * 0.85

            # Anti-aliased planet edge
            edge_alpha = int(clamp(smoothstep(1.0, 0.985, r_norm) * 255.0))
            pixels[idx] = int(clamp(r_col))
            pixels[idx + 1] = int(clamp(g_col))
            pixels[idx + 2] = int(clamp(b_col))
            pixels[idx + 3] = edge_alpha

    return make_png(size, size, pixels)


def main():
    os.makedirs("Assets/Sprites", exist_ok=True)
    for name in ("mercury", "venus", "earth", "mars", "jupiter"):
        out_path = f"Assets/Sprites/planet_{name}.png"
        data = render_planet(name, 512)
        with open(out_path, "wb") as f:
            f.write(data)
        print(f"Generated {out_path} ({len(data)} bytes)")


if __name__ == "__main__":
    main()
