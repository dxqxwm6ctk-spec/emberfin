"""Realistic humpback whale, built as one parametric mesh so it can swim, plus living and stone materials."""
import bpy, math
import numpy as np

L = 12.0
NS, NT = 420, 480          # rings along the body, points around it


def curve(xs, ys, q):
    """Smooth monotone-ish cubic through points (Catmull tangents, clamped)."""
    xs, ys, q = np.array(xs, float), np.array(ys, float), np.asarray(q, float)
    d = np.diff(ys) / np.diff(xs); m = np.concatenate([[d[0]], (d[:-1] + d[1:]) / 2, [d[-1]]])
    i = np.clip(np.searchsorted(xs, q) - 1, 0, len(xs) - 2); h = xs[i + 1] - xs[i]; t = (q - xs[i]) / h
    return ((2 * t**3 - 3 * t**2 + 1) * ys[i] + (t**3 - 2 * t**2 + t) * h * m[i] + (-2 * t**3 + 3 * t**2) * ys[i + 1] + (t**3 - t**2) * h * m[i + 1])


S = [0, .015, .05, .11, .19, .29, .39, .5, .6, .7, .8, .88, .95, 1]
TOP = [.02, .15, .27, .42, .66, .98, 1.14, 1.12, .99, .80, .58, .42, .29, .16]
BOT = [.02, .20, .46, .86, 1.24, 1.38, 1.28, 1.04, .80, .58, .40, .30, .22, .12]
WID = [.02, .30, .58, .88, 1.14, 1.32, 1.30, 1.12, .88, .62, .38, .25, .17, .10]


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def spine(s, phase, swim):
    """Point, tangent-angle of the backbone. Static arc lifts the tail; swimming adds a travelling wave."""
    q = np.linspace(0, 1, 600)
    ang = -.10 + .16 * smooth(0, .35, q) + .62 * smooth(.45, 1, q) + swim * (.03 + .42 * q**2.2) * np.sin(phase - 3.6 * q) - swim * .05 * np.sin(phase)
    dx, dz = np.cos(ang) * L / 599, np.sin(ang) * L / 599
    X, Z = np.cumsum(dx), np.cumsum(dz); X -= np.interp(.42, q, X); Z -= np.interp(.42, q, Z)
    return np.interp(s, q, X), np.interp(s, q, Z), np.interp(s, q, ang)


def body_rest():
    u = np.linspace(0, 1, NS); s = u**1.25                                  # denser at the head
    th = np.linspace(0, 2 * np.pi, NT, endpoint=False); s, th = np.meshgrid(s, th, indexing='ij')
    top, bot, wid = curve(S, TOP, s), curve(S, BOT, s), curve(S, WID, s)
    c, sn = np.cos(th), np.sin(th)
    head = 1 - smooth(.08, .3, s)
    p = 1 + .28 * head                                                      # flatter, wedge-like rostrum
    y = wid * np.sign(sn) * np.abs(sn)**(1 / p); z = np.where(c > 0, top, bot) * np.sign(c) * np.abs(c)**(1 / (1 + .1 * head))
    a = np.abs(((th + np.pi) % (2 * np.pi)) - np.pi)                         # 0 at the back, pi at the belly
    n = np.stack([np.zeros_like(y), y / np.maximum(wid, .05)**2, z / np.maximum(np.where(c > 0, top, bot), .05)**2]); n /= np.linalg.norm(n, axis=0) + 1e-6
    # mouth line, and a fuller lower jaw under it
    mouth = curve([0, .06, .13, .185, .22, .26], [1.45, 1.50, 1.60, 1.80, 2.08, 2.25], np.clip(s, 0, .26)); mk = 1 - smooth(.205, .235, s)
    d = -.075 * np.exp(-((a - mouth) / .026)**2) * mk * smooth(.0, .02, s)
    d += .07 * smooth(0, .12, a - mouth) * (1 - smooth(.18, .30, s)) * smooth(.01, .06, s)
    # throat pleats from chin to navel
    pl = smooth(.02, .07, s) * (1 - smooth(.50, .60, s)) * smooth(1.72, 1.95, a + .25 * smooth(.25, .5, s) * 0 - .38 * (1 - smooth(.1, .24, s)) * 0)
    pl *= smooth(.06, .16, a - mouth) * mk + (1 - mk)
    w = np.abs(np.sin((a - np.pi) * 19 + .10 * np.sin(s * 40)))
    d += pl * (.028 - .080 * np.exp(-(w / .30)**2))
    # eye socket bulge
    for sgn in (1, -1):
        r2 = ((s - .232) * L / .20)**2 + ((th if sgn > 0 else 2 * np.pi - th) - 1.78)**2 * (1.1 / .17)**2
        d += .075 * np.exp(-r2) - .05 * np.exp(-r2 * 5)
    # tubercles on rostrum and jaw: rows, slightly irregular
    rng = np.random.default_rng(7)
    for (row, lo, hi, k) in ((0.0, .03, .17, 8), (.55, .025, .18, 9), (1.05, .02, .19, 10), (1.78, .02, .13, 8)):
        for j in range(k):
            sj = lo + (hi - lo) * (j + rng.uniform(-.2, .2)) / (k - 1); aj = row + rng.uniform(-.05, .05); rr = rng.uniform(.040, .062); W = np.interp(sj, S, WID)
            for sgn in ((1,) if row == 0 else (1, -1)):
                dt = ((th - sgn * aj + np.pi) % (2 * np.pi)) - np.pi
                d += rr * .75 * np.exp(-(((s - sj) * L / rr)**2 + (dt * max(W, .25) / rr)**2)**1.3 * .8)
    # splash guard, dorsal hump with its little fin, knuckles down the tail stock
    d += .10 * np.exp(-((s - .20) / .016)**2 - (a / .16)**2) - .05 * np.exp(-((s - .213) / .007)**2 - ((a - .07) / .04)**2)
    d += .42 * np.exp(-(((s - .655) / .038)**2)) * np.exp(-(a / .17)**2) * (1 - .55 * smooth(.655, .70, s)) + .16 * np.exp(-((s - .62) / .06)**2 - (a / .35)**2)
    for k in range(7): d += .045 * np.exp(-((s - .715 - k * .03) / .009)**2 - (a / .14)**2)
    d += .035 * np.sin(s * 23 + 2 * np.sin(th)) * np.sin(th * 2 + s * 9) * smooth(.25, .5, s)    # soft muscle
    p3 = np.stack([s * 0, y, z]) + n * d
    return s, p3[1], p3[2]


def foil(n_span, n_ch, span, chord, sweep, thick, edge=None):
    """Half-wing: returns (span coord, chordwise x, thickness z) grids, blunt nose, thin tail."""
    v = np.linspace(0, 1, n_span)[:, None]; k = np.linspace(0, 2 * np.pi, n_ch, endpoint=False)[None]
    c = .5 - .5 * np.cos(k); t = .594 * np.sqrt(np.maximum(c, 0)) - .252 * c - .703 * c**2 + .569 * c**3 - .208 * c**4
    ch = chord(v); x = sweep(v) + ch * c + (edge(v, c) if edge else 0); z = np.sign(np.sin(k)) * t * ch * thick(v)
    return np.broadcast_to(v * span, x.shape), x, z, v


BODY = body_rest()


def geometry(phase=0., swim=0.):
    """Vertex positions + rest coordinates + part mask (0 body, 1 pectoral, 2 fluke)."""
    V, R, P, F, off = [], [], [], [], 0

    def grid(p, rest, part, closed_ends=True):
        nonlocal off
        a, b = p.shape[1:]; i = np.arange(a * b).reshape(a, b); q = np.stack([i[:-1], np.roll(i, -1, 1)[:-1], np.roll(i, -1, 1)[1:], i[1:]], -1).reshape(-1, 4) + off
        V.append(p.reshape(3, -1).T); R.append(rest.reshape(3, -1).T); P.append(np.full(a * b, part, float)); F.append(q); off += a * b

    s, y, z = BODY; X, Z, A = spine(s, phase, swim)
    grid(np.stack([X - z * np.sin(A), y, Z + z * np.cos(A)]), np.stack([(s - .42) * L, y, z]), 0)

    # flukes: horizontal, swept, notched, ragged trailing edge
    x1, z1, a1 = (float(v) for v in spine(np.array(.965), phase, swim)); a1 += swim * .38 * math.sin(phase - 4.6)
    for sg in (1, -1):
        sp, fx, fz, v = foil(90, 72, 2.35, lambda v: 1.18 * (1 - v)**.62 * (1 - .15 * v) + .03, lambda v: -.18 + 1.18 * v**1.25 - .10 * np.sin(v * np.pi), lambda v: .95 * (1 - .35 * v),
                             lambda v, c: smooth(.72, 1, c) * (.05 * np.sin(v * 46) * np.sin(v * 17 + 1) + .02 * np.sin(v * 110) - .10 * np.exp(-(v / .09)**2) * 0))
        yy = sg * (sp + .02); zz = fz + .16 * v**2 + swim * .30 * v**2 * math.sin(phase - 5.4)
        grid(np.stack([x1 + fx * math.cos(a1) - zz * math.sin(a1), yy, z1 + fx * math.sin(a1) + zz * math.cos(a1)]), np.stack([fx + 6.4, yy, fz]), 2)

    # long knobbly pectoral fins
    x2, z2, a2 = (float(v) for v in spine(np.array(.315), phase, swim))
    for sg in (1, -1):
        sp, fx, fz, v = foil(150, 72, 4.1, lambda v: (.98 - .42 * v) * (1 - v**5)**.6 * (1 - .22 * np.exp(-(v / .10)**2)) + .02, lambda v: .05 + .95 * v**1.6, lambda v: 1.25 * (1 - .45 * v),
                             lambda v, c: -(1 - smooth(0, .22, c)) * .075 * np.abs(np.sin(v * np.pi * 7.5))**.6 * smooth(.08, .2, v) + smooth(.8, 1, c) * .03 * np.sin(v * 60))
        dih = math.radians(-38 if sg < 0 else -24) + swim * .24 * math.sin(phase + .8) * 1; bend = swim * .30 * math.sin(phase - .2) + .10
        ang = dih + bend * v; ds = np.gradient(sp[:, 0])[:, None]; yy = np.cumsum(np.cos(ang) * ds, 0); zz = np.cumsum(np.sin(ang) * ds, 0)
        tw = .22 - .25 * v; fxx, fzz = fx * np.cos(tw) + fz * np.sin(tw), fz * np.cos(tw) - fx * np.sin(tw)
        py = sg * (.92 + yy - fzz * np.sin(ang)); pz = -.62 + zz + fzz * np.cos(ang)
        grid(np.stack([x2 + fxx * math.cos(a2) - pz * math.sin(a2), py, z2 + fxx * math.sin(a2) + pz * math.cos(a2)]), np.stack([fx - 1.2, sg * (1 + sp), fz * 3]), 1)
    return np.concatenate(V), np.concatenate(R), np.concatenate(P), np.concatenate(F)


def make():
    v, r, p, f = geometry(); me = bpy.data.meshes.new("Whale"); me.from_pydata(v.tolist(), [], f.tolist())
    me.attributes.new("rest", 'FLOAT_VECTOR', 'POINT').data.foreach_set("vector", r.ravel()); me.attributes.new("part", 'FLOAT', 'POINT').data.foreach_set("value", p)
    me.polygons.foreach_set("use_smooth", np.ones(len(f), bool)); ob = bpy.data.objects.new("Whale", me); bpy.context.scene.collection.objects.link(ob)
    # eyes ride on the head
    eye = bpy.data.materials.new("Eye"); eye.use_nodes = True; b = next(n for n in eye.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs["Base Color"].default_value = (.012, .008, .006, 1); b.inputs["Roughness"].default_value = .04
    for sg in (1, -1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=.078); e = bpy.context.object; e.name = "Eye%+d" % sg; e.data.materials.append(eye); e.parent = ob; bpy.ops.object.shade_smooth()
    pose(ob, 0, 0); return ob


def pose(ob, phase, swim):
    v, *_ = geometry(phase, swim); ob.data.vertices.foreach_set("co", v.ravel()); ob.data.update()
    s, y, z = BODY; i = int(np.abs(s[:, 0] - .232).argmin())
    for c in ob.children:
        sg = 1 if c.name.startswith("Eye+") else -1; j = int(NT * (1.78 if sg > 0 else 2 * math.pi - 1.78) / (2 * math.pi)); c.location = v[i * NT + j] * np.array([1, .985, 1])


# ------------------------------------------------------------------ materials
class N:
    """Tiny helper to write node graphs in one line each."""
    def __init__(s, mat): s.t = mat.node_tree; s.t.nodes.clear()
    def __call__(s, kind, _out=0, _set=None, **inp):
        n = s.t.nodes.new(kind)
        for k, v in (_set or {}).items(): setattr(n, k, v)
        for k, v in inp.items():
            i = n.inputs[int(k[1:])] if k[0] == 'i' and k[1:].isdigit() else n.inputs[k.replace('_', ' ')]
            if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, i)
            else: i.default_value = v
        return n.outputs[_out] if _out is not None else n
    def noise(s, vec, scale, detail=6, rough=.55, dist=0): return s('ShaderNodeTexNoise', Vector=vec, Scale=scale, Detail=detail, Roughness=rough, Distortion=dist)
    def m(s, op, a, b=0., c=0.): return s('ShaderNodeMath', _set={'operation': op}, i0=a, i1=b, i2=c)
    def ramp(s, f, *stops):
        n = s.t.nodes.new('ShaderNodeValToRGB'); s.t.links.new(f, n.inputs[0]); e = n.color_ramp.elements
        while len(e) < len(stops): e.new(.5)
        for el, (p, c) in zip(e, stops): el.position = p; el.color = (c, c, c, 1) if isinstance(c, (int, float)) else (*c, 1)
        return n.outputs[0]
    def mix(s, f, a, b, mode='MIX'):
        n = s.t.nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = mode
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, n.inputs[i])
            else: n.inputs[i].default_value = v if i == 0 else (*v, 1)
        return n.outputs[2]
    def bump(s, h, strength, dist, normal=None):
        k = dict(Strength=strength, Distance=dist, Height=h)
        if normal is not None: k['Normal'] = normal
        return s('ShaderNodeBump', **k)
    def out(s, sh, vol=None):
        o = s.t.nodes.new('ShaderNodeOutputMaterial')
        if sh is not None: s.t.links.new(sh, o.inputs[0])
        if vol is not None: s.t.links.new(vol, o.inputs[1])


def new_mat(name): m = bpy.data.materials.new(name); m.use_nodes = True; return m, N(m)


def living():
    m, n = new_mat("WhaleSkin"); r = n('ShaderNodeAttribute', _out=1, _set={'attribute_name': 'rest'}); part = n('ShaderNodeAttribute', _out=2, _set={'attribute_name': 'part'})
    xyz = n('ShaderNodeSeparateXYZ', _out=None, Vector=r); y, z = xyz.outputs[1], xyz.outputs[2]
    big, mid, fine = n.noise(r, .9, 8, .6, .6), n.noise(r, 4, 10, .65), n.noise(r, 26, 8, .6)
    # dark slate back -> white, blotched belly and fin undersides
    belly = n.m('ADD', n.m('MULTIPLY', z, -.55), n.m('MULTIPLY', n.m('SUBTRACT', big, .5), 2.1)); belly = n.ramp(n.m('ADD', belly, -.10), (.28, 0.), (.50, 1.))
    under = n.ramp(n.m('ADD', n.m('MULTIPLY', z, -3.), n.m('MULTIPLY', big, 1.1)), (.42, 0.), (.72, 1.)); isfin = n.m('GREATER_THAN', part, .5)
    white = n.mix(isfin, belly, under)
    dark = n.mix(n.ramp(mid, (.35, 0.), (.7, 1.)), (.016, .028, .042), (.060, .092, .120)); pale = n.mix(n.ramp(mid, (.3, 0.), (.75, 1.)), (.36, .40, .42), (.66, .68, .66))
    col = n.mix(white, dark, pale)
    # scars: long thin scratches; barnacle speckle
    lines = []
    for rot, sc_ in (((.2, .3, .5), (.35, 9., 9.)), ((.9, -.4, -.7), (.4, 11., 8.))):
        ln = n.noise(n('ShaderNodeMapping', Vector=r, Scale=sc_, Rotation=rot), 1.1, 2, .4); lines.append(n.ramp(ln, (.495, 0.), (.503, 1.), (.511, 0.)))
    scar = n.m('MULTIPLY', n.m('MAXIMUM', *lines), n.ramp(big, (.50, 0.), (.66, .42))); col = n.mix(scar, col, (.42, .47, .50))
    vor = n('ShaderNodeTexVoronoi', _out=0, Vector=r, Scale=11.); spots = n.m('MULTIPLY', n.ramp(vor, (.10, 1.), (.22, 0.)), n.ramp(n.noise(r, 1.7, 3), (.60, 0.), (.68, 1.))); col = n.mix(spots, col, (.52, .50, .44))
    b = n.bump(fine, .16, .02); b = n.bump(mid, .22, .05, b); b = n.bump(scar, .35, .02, b); b = n.bump(spots, .7, .04, b)
    rough = n.ramp(mid, (.3, .22), (.8, .42))
    n.out(n('ShaderNodeBsdfPrincipled', Base_Color=col, Roughness=rough, Normal=b, Specular_IOR_Level=.55, Coat_Weight=.45, Coat_Roughness=.10, Subsurface_Weight=.08, Subsurface_Radius=(.3, .5, .7), Subsurface_Scale=.12)); return m


def stone():
    m, n = new_mat("WhaleStone"); r = n('ShaderNodeAttribute', _out=1, _set={'attribute_name': 'rest'})
    big, mid, fine = n.noise(r, .8, 8, .62, .8), n.noise(r, 3.4, 12, .68), n.noise(r, 22, 10, .7)
    warp = n.mix(.22, r, n('ShaderNodeTexNoise', _out=1, Vector=r, Scale=1.6, Detail=5.), 'ADD')
    crack = n('ShaderNodeTexVoronoi', _set={'feature': 'DISTANCE_TO_EDGE'}, Vector=warp, Scale=.85); cr = n.ramp(crack, (0., 1.), (.022, 0.)); cr2 = n.m('MULTIPLY', n.ramp(crack, (0., 1.), (.045, 0.)), n.ramp(big, (.38, .15), (.55, 1.)))
    col = n.mix(n.ramp(mid, (.3, 0.), (.72, 1.)), (.13, .125, .118), (.46, .44, .40)); col = n.mix(n.ramp(big, (.42, 0.), (.66, .75)), col, (.27, .23, .18)); col = n.mix(cr2, col, (.03, .028, .026))
    up = n('ShaderNodeSeparateXYZ', _out=2, Vector=n('ShaderNodeNewGeometry', _out=1)); moss = n.ramp(n.m('ADD', n.m('MULTIPLY', up, .55), n.m('MULTIPLY', mid, .85)), (.84, 0.), (1.0, 1.))
    col = n.mix(n.m('MULTIPLY', moss, .8), col, n.mix(fine, (.018, .035, .010), (.085, .13, .035)))
    b = n.bump(fine, .5, .04); b = n.bump(mid, .75, .14, b); b = n.bump(n.m('MULTIPLY', cr, -1.), .9, .16, b); b = n.bump(moss, .5, .05, b)
    n.out(n('ShaderNodeBsdfPrincipled', Base_Color=col, Roughness=.86, Normal=b, Specular_IOR_Level=.3)); return m
