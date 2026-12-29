"""Small modelling kit for the One Arm Open fighters. Runs inside Blender.

Every shape is original and made from code. Coordinates are Unity's: x to the
fighter's right, y up, z forward. Blender gets the same points with y and z swapped.
"""
import math

TEAM = {
    "blue":  {"team": (38, 142, 232), "teamDark": (24, 50, 112), "teamLight": (120, 218, 250)},
    "coral": {"team": (242, 84, 60), "teamDark": (122, 28, 48), "teamLight": (255, 170, 112)},
}
COMMON = {
    "skin": (244, 184, 138), "skinDark": (222, 146, 106), "hair": (70, 42, 38),
    "cream": (252, 242, 216), "white": (255, 255, 250), "ink": (27, 25, 38),
    "gold": (255, 198, 58), "mouth": (122, 30, 44), "tongue": (242, 112, 122),
    "sole": (44, 44, 60), "goldDark": (214, 142, 34),
    "blue": (34, 112, 224), "blueDark": (22, 74, 164), "red": (226, 48, 44), "redDark": (160, 26, 36),
    "brown": (128, 80, 54), "tee": (236, 224, 196), "jeans": (46, 48, 60), "braid": (34, 26, 28),
    "alien": (112, 214, 74), "suit": (176, 184, 204), "suitDark": (120, 128, 156),
}
NAMES = ["team", "teamDark", "teamLight"] + list(COMMON)
SIDE = 8


def uv(name):
    i = NAMES.index(name)
    return ((i % SIDE + .5) / SIDE, (i // SIDE + .5) / SIDE)


def palette(team):
    """Rows from the bottom, as Unity reads them."""
    colours = {**COMMON, **TEAM[team]}
    return [colours[NAMES[i]] if i < len(NAMES) else (255, 0, 255) for i in range(SIDE * SIDE)]


def turn(p, rx=0, ry=0, rz=0):
    x, y, z = p
    a = math.radians(rx); y, z = y * math.cos(a) - z * math.sin(a), y * math.sin(a) + z * math.cos(a)
    a = math.radians(ry); x, z = x * math.cos(a) + z * math.sin(a), -x * math.sin(a) + z * math.cos(a)
    a = math.radians(rz); x, y = x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)
    return (x, y, z)


class Part:
    """A list of faces, each with one colour. Shapes are smooth unless `flat` is set."""
    def __init__(self):
        self.faces, self.group, self.sharp = [], 0, False

    def face(self, points, colour, inside):
        """Adds a face that looks away from the point `inside`."""
        a, b, c = points[0], points[1], points[2]
        u = [b[i] - a[i] for i in range(3)]; v = [c[i] - a[i] for i in range(3)]
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        mid = [sum(p[i] for p in points) / len(points) - inside[i] for i in range(3)]
        # Unity shows the side from which the points run clockwise, which is this normal.
        if sum(n[i] * mid[i] for i in range(3)) < 0:
            points = points[::-1]
        self.faces.append((points, colour, 0 if self.sharp else self.group))

    def blob(self, at, size, colour, n=4, power=2.6, shape=None, rot=(0, 0, 0), skip=None):
        """A rounded box: power 2 is a ball, 6 is nearly a box. `colour` may be a function of the
        unit point, `shape` may move unit points, `skip` leaves hidden faces out."""
        self.group += 1

        def point(axis, sign, u, v):
            u, v = math.tan(u * math.pi / 4), math.tan(v * math.pi / 4)
            p = [0, 0, 0]; p[axis] = sign; p[(axis + 1) % 3] = u; p[(axis + 2) % 3] = v
            d = sum(abs(c) ** power for c in p) ** (1 / power)
            return tuple(c / d for c in p)

        def place(p):
            q = shape(*p) if shape else p
            q = turn(tuple(q[i] * size[i] for i in range(3)), *rot)
            return tuple(q[i] + at[i] for i in range(3))
        g = [-1 + 2 * i / n for i in range(n + 1)]
        for axis in range(3):
            for sign in (-1, 1):
                for i in range(n):
                    for j in range(n):
                        raw = [point(axis, sign, g[i], g[j]), point(axis, sign, g[i + 1], g[j]),
                               point(axis, sign, g[i + 1], g[j + 1]), point(axis, sign, g[i], g[j + 1])]
                        mid = tuple(sum(p[k] for p in raw) / 4 for k in range(3))
                        if skip and skip(*mid):
                            continue
                        self.face([place(p) for p in raw], colour(*mid) if callable(colour) else colour, at)
        return self

    def lathe(self, rings, colour, sides=10, at=(0, 0, 0), rot=(0, 0, 0), flat=1, power=2, caps=(True, True)):
        """Rings of (height, radius[, colour of the band above]) around y. `flat` squeezes z."""
        self.group += 1

        def ring(h, r):
            out = []
            for k in range(sides):
                a = 2 * math.pi * (k + .5) / sides
                c, s = math.cos(a), math.sin(a)
                d = (abs(c) ** power + abs(s) ** power) ** (1 / power)
                q = turn((r * c / d, h, r * s / d * flat), *rot)
                out.append(tuple(q[i] + at[i] for i in range(3)))
            return out
        loops = [ring(r[0], max(r[1], .0005)) for r in rings]

        def centre(i):
            q = turn((0, rings[i][0], 0), *rot)
            return tuple(q[k] + at[k] for k in range(3))
        for i in range(len(rings) - 1):
            c = rings[i][2] if len(rings[i]) > 2 else colour
            a, b = centre(i), centre(i + 1)
            low, high = rings[i][0] - rings[i + 1][0], rings[i + 1][1] - rings[i][1]
            mid = tuple((a[k] + b[k]) / 2 for k in range(3))
            if abs(low) < 1e-5:   # a flat step: look along the axis, away from the middle of the shape
                m = centre(0) if i > len(rings) / 2 else centre(len(rings) - 1)
                mid = m
            for k in range(sides):
                j = (k + 1) % sides
                self.face([loops[i][k], loops[i][j], loops[i + 1][j], loops[i + 1][k]], c, mid)
        for end, use in ((0, caps[0]), (len(rings) - 1, caps[1])):
            if use:
                other = centre(1 if end == 0 else end - 1)
                c = rings[min(end, len(rings) - 2)]
                self.face(list(loops[end]), c[2] if len(c) > 2 else colour, other)
        return self

    def box(self, at, size, colour, rot=(0, 0, 0), taper=1):
        """A plain box; the top can be narrower."""
        s, self.sharp = size, True

        def c(x, y, z):
            k = taper if y > 0 else 1
            q = turn((x * s[0] * k, y * s[1], z * s[2] * k), *rot)
            return tuple(q[i] + at[i] for i in range(3))
        for f in ([(-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1)], [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)],
                  [(-1, -1, -1), (-1, 1, -1), (-1, 1, 1), (-1, -1, 1)], [(1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)],
                  [(-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1)], [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]):
            self.face([c(*p) for p in f], colour, at)
        self.sharp = False
        return self

    def band(self, y0, y1, radius, colour, sides=16, power=3, out=.02, centre=(0, 0)):
        """A strap around a rounded box: radius(y) gives its half width and half depth."""
        self.group += 1

        def ring(y, extra):
            rx, rz = radius(y); pts = []
            for k in range(sides):
                a = 2 * math.pi * (k + .5) / sides
                c, s = math.cos(a), math.sin(a)
                d = (abs(c) ** power + abs(s) ** power) ** (1 / power)
                pts.append((centre[0] + (rx + extra) * c / d, y, centre[1] + (rz + extra) * s / d))
            return pts
        loops = [ring(y0, -.05), ring(y0, out), ring(y1, out), ring(y1, -.05)]
        mid = (centre[0], (y0 + y1) / 2, centre[1])
        for i in range(3):
            for k in range(sides):
                j = (k + 1) % sides
                self.face([loops[i][k], loops[i][j], loops[i + 1][j], loops[i + 1][k]], colour, mid)
        return self

    def data(self):
        """Triangles for Unity: positions, normals, colours as palette points. Corners sharper than
        about 60 degrees stay sharp; everything else in one shape is smooth."""
        def normal(points):
            a, total = points[0], [0, 0, 0]
            for i in range(1, len(points) - 1):
                u = [points[i][k] - a[k] for k in range(3)]; w = [points[i + 1][k] - a[k] for k in range(3)]
                q = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
                total = [total[k] + q[k] for k in range(3)]
            return total
        def unit(q):
            d = math.sqrt(sum(k * k for k in q)) or 1
            return [k / d for k in q]
        key = lambda p: tuple(round(k, 4) for k in p)
        normals = [normal(f[0]) for f in self.faces]; near = {}
        for i, (points, _, group) in enumerate(self.faces):
            for p in points:
                near.setdefault((group or -1 - i, key(p)), []).append(i)
        v, n, t, tris, seen = [], [], [], [], {}
        for i, (points, colour, group) in enumerate(self.faces):
            mine, index = unit(normals[i]), []
            for p in points:
                total = [0, 0, 0]
                for j in near[(group or -1 - i, key(p))]:
                    if sum(a * b for a, b in zip(unit(normals[j]), mine)) > .5:
                        total = [total[k] + normals[j][k] for k in range(3)]
                q = [round(k, 3) for k in unit(total)]
                name = (key(p), tuple(q), colour)
                if name not in seen:
                    seen[name] = len(v); v.append(key(p)); n.append(q); t.append(uv(colour))
                index.append(seen[name])
            for k in range(1, len(index) - 1):
                tri = [index[0], index[k], index[k + 1]]
                if len(set(key(v[m]) for m in tri)) == 3:
                    tris += tri
        return {"v": [k for p in v for k in p], "n": [k for p in n for k in p], "uv": [k for p in t for k in p], "t": tris}
