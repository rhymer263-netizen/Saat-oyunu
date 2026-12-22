"""Blender tarafı: ağları sahneye alır, malzemeleri kurar, ışığı ve fotoğrafı ayarlar. Sahne metre, tanımlar cm."""
import bpy, math, numpy as np
from mathutils import Vector, Matrix
S = 0.01

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    c = sc.cycles
    c.device = 'CPU'; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'
    c.max_bounces = 10; c.glossy_bounces = 6; c.transmission_bounces = 8; c.transparent_max_bounces = 8; c.diffuse_bounces = 3
    c.caustics_reflective = c.caustics_refractive = False
    c.sample_clamp_indirect = 6
    c.use_adaptive_sampling = True; c.adaptive_threshold = 0.02
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.render.use_persistent_data = True
    sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
    return sc

def link(o, parent=None):
    bpy.context.scene.collection.objects.link(o)
    if parent: o.parent = parent
    return o

def empty(name):
    return link(bpy.data.objects.new(name, None))

def mesh(name, v, t, n=None, mat=None, parent=None, scale=S):
    v = np.asarray(v, np.float32) * scale
    me = bpy.data.meshes.new(name)
    t = np.asarray(t, np.int32)
    me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel())
    k = t.shape[1]
    me.loops.add(t.size); me.loops.foreach_set('vertex_index', t.ravel())
    me.polygons.add(len(t)); me.polygons.foreach_set('loop_start', np.arange(0, t.size, k, dtype=np.int32))
    me.update(calc_edges=True); me.validate()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    if n is not None: me.normals_split_custom_set_from_vertices(np.asarray(n, np.float32))
    o = bpy.data.objects.new(name, me)
    if mat: me.materials.append(mat)
    return link(o, parent)

def prim(name, kind, loc, size, mat, parent=None, rot=(0, 0, 0), bevel=0.0, seg=48):
    """box / cyl / torus / sphere; size cm (box: tam boy, cyl: çap, çap, boy)."""
    import bmesh
    bm = bmesh.new()
    if kind == 'box': bmesh.ops.create_cube(bm, size=1)
    elif kind == 'cyl': bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=.5, radius2=.5, depth=1)
    elif kind == 'sphere': bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=.5)
    bmesh.ops.scale(bm, vec=Vector(size) * S, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel * S, segments=3, affect='EDGES', profile=0.6)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    o = bpy.data.objects.new(name, me); o.location = Vector(loc) * S; o.rotation_euler = rot
    if mat: me.materials.append(mat)
    if kind != 'sphere':
        m = o.modifiers.new('n', 'WEIGHTED_NORMAL'); m.keep_sharp = False
        for p in me.polygons: p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(35))
    return link(o, parent)

def tube(name, pts, r, mat, parent=None, closed=False, res=6, flat=None):
    """Noktalardan geçen boru (cm)."""
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r * S; cu.bevel_resolution = res
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts): sp.points[i].co = (p[0] * S, p[1] * S, p[2] * S, 1)
    sp.use_cyclic_u = closed
    o = bpy.data.objects.new(name, cu); cu.materials.append(mat)
    cu.use_fill_caps = True
    return link(o, parent)

# ------------------------------------------------------------------ malzemeler

def hexc(h, a=1):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055)**2.4) for x in c) + (a,)

_mats = {}
def mat(color='#808080', metal=0.0, rough=0.4, coat=0.0, emit=0.0, trans=0.0, ior=1.45, alpha=1.0, name=None, emit_color=None, sheen=0.0, spec=0.5):
    key = (color, metal, rough, coat, emit, trans, ior, alpha, emit_color, sheen, spec)
    if key in _mats and _mats[key].name in bpy.data.materials: return _mats[key]
    m = bpy.data.materials.new(name or 'm'); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = hexc(color)
    b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = 0.03
    b.inputs['Transmission Weight'].default_value = trans; b.inputs['IOR'].default_value = ior; b.inputs['Alpha'].default_value = alpha
    b.inputs['Specular IOR Level'].default_value = spec
    if sheen: b.inputs['Sheen Weight'].default_value = sheen
    if emit: b.inputs['Emission Color'].default_value = hexc(emit_color or color); b.inputs['Emission Strength'].default_value = emit
    _mats[key] = m
    return m

def clear_glass(tint='#FFFFFF', reflect=1.0, name='cam', rough=0.0):
    """İnce cam: arkası görünür, bakış açısına göre yansıtır."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links; N.clear()
    out = N.new('ShaderNodeOutputMaterial'); mix = N.new('ShaderNodeMixShader')
    tr = N.new('ShaderNodeBsdfTransparent'); tr.inputs[0].default_value = hexc(tint)
    gl = N.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = rough
    fr = N.new('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.5
    mu = N.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; mu.inputs[1].default_value = reflect; mu.use_clamp = True
    L.new(fr.outputs[0], mu.inputs[0]); L.new(mu.outputs[0], mix.inputs[0]); L.new(tr.outputs[0], mix.inputs[1]); L.new(gl.outputs[0], mix.inputs[2])
    L.new(mix.outputs[0], out.inputs[0])
    return m

PM = {}
def paint_material(root, paint, maps, glass_tint='#30363A', glass_reflect=1.6, two_tone=None):
    """Gövde: boya + yan/ön/arka/üst haritalar + cam. maps: {'side': (dosya, u0,u1,v0,v1, sınır)...}"""
    m = bpy.data.materials.new('govde'); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links; N.clear()
    def node(t, **kw):
        n = N.new(t)
        for k, v in kw.items(): setattr(n, k, v)
        return n
    def math_(op, a, b=None, clamp=False):
        n = node('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]
    out = node('ShaderNodeOutputMaterial')
    tc = node('ShaderNodeTexCoord', object=root)
    xyz = node('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Object'], xyz.inputs[0])
    X, Y, Z = [math_('MULTIPLY', xyz.outputs[i], 100.0) for i in range(3)]
    geo = node('ShaderNodeNewGeometry')
    nx = node('ShaderNodeSeparateXYZ')
    vt = node('ShaderNodeVectorTransform', vector_type='NORMAL', convert_from='WORLD', convert_to='OBJECT')
    L.new(geo.outputs['Normal'], vt.inputs[0]); L.new(vt.outputs[0], nx.inputs[0])
    NX, NY, NZ = nx.outputs

    color, metal, rough, emit, alpha, glass, height = None, None, None, None, None, None, None
    def mixc(f, a, b):
        n = node('ShaderNodeMix', data_type='RGBA'); L.new(f, n.inputs[0]); L.new(a, n.inputs[6]); L.new(b, n.inputs[7]); return n.outputs[2]
    def mixf(f, a, b):
        n = node('ShaderNodeMix', data_type='FLOAT'); L.new(f, n.inputs[0])
        for i, v in ((2, a), (3, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]
    def img(f, vec, data):
        n = node('ShaderNodeTexImage', extension='CLIP', interpolation='Linear')
        n.image = bpy.data.images.load(f); n.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
        L.new(vec, n.inputs[0]); return n
    def split(lim):
        """Sınır (alt, üst, z): z'nin altında başka, üstünde (camda) başka x sınırı."""
        if not isinstance(lim, (tuple, list)): return lim
        return mixf(math_('GREATER_THAN', Z, lim[2]), lim[0], lim[1])
    acc = None
    for view, (base, u0, u1, v0, v1, lim) in maps.items():
        u = {'side': X, 'front': Y, 'rear': math_('MULTIPLY', Y, -1.0), 'top': X}[view]
        v = Y if view == 'top' else Z
        cv = node('ShaderNodeCombineXYZ')
        L.new(math_('DIVIDE', math_('SUBTRACT', u, u0), u1 - u0), cv.inputs[0]); L.new(math_('DIVIDE', math_('SUBTRACT', v, v0), v1 - v0), cv.inputs[1])
        c, mm, g, h = [img(base + s, cv.outputs[0], d) for s, d in (('_c.png', False), ('_m.png', True), ('_g.png', True), ('_h.png', True))]
        if view == 'side': w = math_('GREATER_THAN', math_('ABSOLUTE', NY), 0.22)
        elif view == 'front': w = math_('MULTIPLY', math_('GREATER_THAN', X, split(lim)), math_('GREATER_THAN', NX, 0.05))
        elif view == 'rear': w = math_('MULTIPLY', math_('LESS_THAN', X, split(lim)), math_('LESS_THAN', NX, -0.05))
        else: w = math_('GREATER_THAN', NZ, 0.45)
        if view == 'side' and lim: w = math_('MULTIPLY', w, math_('MULTIPLY', math_('GREATER_THAN', X, lim[0]), math_('LESS_THAN', X, lim[1])))
        w = math_('MULTIPLY', w, c.outputs['Alpha'] if False else 1.0)
        ca = math_('MULTIPLY', c.outputs['Alpha'], w)
        sm = node('ShaderNodeSeparateColor'); L.new(mm.outputs[0], sm.inputs[0])
        ins = math_('MULTIPLY', math_('MULTIPLY', math_('GREATER_THAN', cv.outputs[0] if False else math_('DIVIDE', math_('SUBTRACT', u, u0), u1 - u0), 0.001), 1.0), w)
        ga = math_('MULTIPLY', g.outputs[0], w)
        hh = math_('MULTIPLY', math_('SUBTRACT', h.outputs[0], 0.5), w)
        if acc is None:
            acc = [c.outputs[0], sm.outputs[0], sm.outputs[1], sm.outputs[2], ca, ga, hh]
        else:
            acc[0] = mixc(ca, acc[0], c.outputs[0])
            for i in (1, 2, 3): acc[i] = mixf(ca, acc[i], sm.outputs[i - 1])
            acc[5] = math_('MAXIMUM', math_('MULTIPLY', acc[5], math_('SUBTRACT', 1.0, ca)), ga)
            acc[4] = math_('MAXIMUM', acc[4], ca)
            acc[6] = math_('ADD', acc[6], hh)
    color, metal, rough, emit, alpha, glass, height = acc
    bump = node('ShaderNodeBump'); bump.inputs['Strength'].default_value = 1.0; bump.inputs['Distance'].default_value = 0.012
    L.new(height, bump.inputs['Height'])

    # boya: metalik kat + parlak vernik
    p = node('ShaderNodeBsdfPrincipled')
    p.inputs['Base Color'].default_value = hexc(paint['color'])
    if two_tone:                                     # (renk, z sınırı eğrisi yerine harita): yan haritada beyaz bölge
        pass
    p.inputs['Metallic'].default_value = paint.get('metal', 0.6)
    p.inputs['Roughness'].default_value = paint.get('rough', 0.32)
    p.inputs['Coat Weight'].default_value = 1.0; p.inputs['Coat Roughness'].default_value = 0.015; p.inputs['Coat IOR'].default_value = 1.55
    if paint.get('flake', 0.25):
        no = node('ShaderNodeTexVoronoi'); no.inputs['Scale'].default_value = 1400
        L.new(tc.outputs['Object'], no.inputs['Vector'])
        nm = node('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = paint.get('flake', 0.25) * 0.12
        L.new(no.outputs['Color'], nm.inputs['Color'])
        # pul normali yalnız alt kata
        L.new(nm.outputs[0], p.inputs['Normal'])
    L.new(bump.outputs[0], p.inputs['Coat Normal'])
    o = node('ShaderNodeBsdfPrincipled')
    L.new(color, o.inputs['Base Color']); L.new(metal, o.inputs['Metallic']); L.new(rough, o.inputs['Roughness'])
    L.new(color, o.inputs['Emission Color']); L.new(math_('MULTIPLY', emit, 10.0), o.inputs['Emission Strength'])
    L.new(bump.outputs[0], o.inputs['Normal'])
    cav = node('ShaderNodeAttribute', attribute_name='cav')          # oyukların ve teker yuvalarının içi siyah
    dk = node('ShaderNodeBsdfPrincipled'); dk.inputs['Base Color'].default_value = (.008, .008, .009, 1); dk.inputs['Roughness'].default_value = .55
    m0 = node('ShaderNodeMixShader'); L.new(cav.outputs['Fac'], m0.inputs[0]); L.new(p.outputs[0], m0.inputs[1]); L.new(dk.outputs[0], m0.inputs[2])
    m1 = node('ShaderNodeMixShader'); L.new(alpha, m1.inputs[0]); L.new(m0.outputs[0], m1.inputs[1]); L.new(o.outputs[0], m1.inputs[2])
    # cam
    tr = node('ShaderNodeBsdfTransparent'); tr.inputs[0].default_value = hexc(glass_tint)
    gl = node('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = 0.0
    fr = node('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.5
    gm = node('ShaderNodeMixShader'); L.new(math_('MULTIPLY', fr.outputs[0], glass_reflect, True), gm.inputs[0]); L.new(tr.outputs[0], gm.inputs[1]); L.new(gl.outputs[0], gm.inputs[2])
    gb = node('ShaderNodeMixShader'); L.new(geo.outputs['Backfacing'], gb.inputs[0]); L.new(gm.outputs[0], gb.inputs[1])
    tr2 = node('ShaderNodeBsdfTransparent'); tr2.inputs[0].default_value = (1, 1, 1, 1); L.new(tr2.outputs[0], gb.inputs[2])
    # iç yüz: koyu döşeme
    ins = node('ShaderNodeBsdfDiffuse'); ins.inputs[0].default_value = (0.02, 0.02, 0.022, 1)
    m2 = node('ShaderNodeMixShader'); L.new(geo.outputs['Backfacing'], m2.inputs[0]); L.new(m1.outputs[0], m2.inputs[1]); L.new(ins.outputs[0], m2.inputs[2])
    m3 = node('ShaderNodeMixShader'); L.new(math_('GREATER_THAN', glass, 0.5), m3.inputs[0]); L.new(m2.outputs[0], m3.inputs[1]); L.new(gb.outputs[0], m3.inputs[2])
    L.new(m3.outputs[0], out.inputs[0])
    PM.update(mat=m, out=out, color=color, alpha=alpha, glass=glass, cav=cav.outputs['Fac'], paint=paint['color'])
    return m

# ------------------------------------------------------------------ ışık, kamera

def area(loc, target, size, power, color=(1, 1, 1), spread=180, cam=False):
    l = bpy.data.lights.new('a', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = size; l.energy = power; l.color = color
    l.spread = math.radians(spread)
    o = link(bpy.data.objects.new('a', l)); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    o.visible_camera = cam
    return o

def panel(loc, target, size, strength, color='#FFFFFF', cam=False):
    """Yansımada görünen ışıklı pano (softbox)."""
    me = bpy.data.meshes.new('p'); w, h = size[0] / 2, size[1] / 2
    me.from_pydata([(-w, -h, 0), (w, -h, 0), (w, h, 0), (-w, h, 0)], [], [(0, 1, 2, 3)])
    o = link(bpy.data.objects.new('p', me)); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('Z', 'Y').to_euler()
    me.materials.append(mat(color, emit=strength, name='panel')); o.visible_camera = cam; o.visible_shadow = False
    return o

def world(color, strength):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True
    b = w.node_tree.nodes['Background']; b.inputs[0].default_value = hexc(color); b.inputs[1].default_value = strength
    return w

def camera(loc, target, lens=50, shift=(0, 0), ortho=None):
    c = bpy.data.cameras.new('c'); o = link(bpy.data.objects.new('c', c)); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    c.lens = lens; c.shift_x, c.shift_y = shift
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    bpy.context.scene.camera = o
    return o

def render(path, w, h, samples=96, transparent=False, exposure=0.0):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.cycles.samples = samples; sc.render.film_transparent = transparent
    sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA' if transparent else 'RGB'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
