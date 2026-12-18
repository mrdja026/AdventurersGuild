"""Generate articulated painted miniatures. Each named mesh turns about its own joint.
Run in a fresh, headless Blender from the repository root. All measurements in metres.
The sibling objects in each FBX share a bind pose. Unity assembles the hierarchy.
"""
import bpy
import json
from math import sin, cos, pi, tau
from mathutils import Vector as V
from pathlib import Path

OUT = Path(__file__).resolve().parent
UNITY = OUT.parents[1] / 'Unity/Assets/Guild/Resources/Courtyard'
assert bpy.app.background and not bpy.data.filepath and UNITY.parent.parent.is_dir()
UNITY.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0

colors = dict(
    Sole='251F2B', Hide='503234', Leather='8B5036', Oak='B17344', Brass='D5A34C',
    Sun='FFE198', Silver='B2CAD7', Iron='51657A', Coal='263146', Copper='BF582F',
    Blush='EFAF83', Tan='C8825A', Umber='9F563D', Flax='DDA457', Linen='FCEBC7',
    Azure='20619A', Robin='5ABAC7', Red='BC343F', Wine='732443', Lilac='A788D7',
    Purple='5C3689', Pine='245749', Moss='76A24C', Teal='138A8B', Jade='63E2BF')
materials = {}
palette = {}
for key, code in colors.items():
    name = 'Fig' + key
    rgb = list(bytes.fromhex(code))
    palette[name] = rgb
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    color = tuple(((v/255+.055)/1.055)**2.4 for v in rgb) + (1,)
    mat.diffuse_color = color
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = color
    shader.inputs['Roughness'].default_value = .57
    if key in ('Iron', 'Brass', 'Silver'):
        shader.inputs['Metallic'].default_value = .4
    materials[key] = mat


def part(key, pivot):
    """Author vertices in figure space and subtract the bind pivot at export."""
    global vertices, faces, indices, slots
    assert key not in pieces
    vertices, faces, indices, slots = [], [], [], []
    pieces[key] = V(pivot), vertices, faces, indices, slots


def loft(color, rings):
    """Connect rings in counterclockwise order, as seen from the tip."""
    n = len(rings[0])
    start = len(vertices)
    for ring in rings:
        vertices.extend(ring)
    faces.append(list(reversed(range(start, start+n))))
    for level in range(len(rings)-1):
        origin = start + level*n
        for k in range(n):
            a, b = origin + k, origin + (k+1)%n
            faces.append((a, b, b+n, a+n))
    faces.append(list(range(len(vertices)-n, len(vertices))))
    if color not in slots:
        slots.append(color)
    indices.extend([slots.index(color)] * (len(faces) - len(indices)))


def shape(color, profile, sides=12):
    rings = []
    for x, y, z, rx, ry in profile:
        rings.append([(x+rx*cos(tau*i/sides), y+ry*sin(tau*i/sides), z) for i in range(sides)])
    loft(color, rings)


def blob(color, point, width, depth, height, sides=10):
    x,y,z = point
    shape(color, [(x,y,z+height*t,width*r,depth*r)
                  for t,r in [(-1,.22),(-.62,.8),(0,1),(.58,.82),(1,.26)]], sides)


def rod(color, a, b, radius, end=None, sides=8):
    a,b = V(a),V(b)
    direction = (b-a).normalized()
    u = direction.orthogonal().normalized()
    v = direction.cross(u)
    ring = [u*cos(tau*i/sides)+v*sin(tau*i/sides) for i in range(sides)]
    loft(color, [[p+d*r for d in ring] for p,r in [(a,radius),(b,end or radius)]])


def box(color, point, x,y,z):
    p = V(point)
    loft(color, [[p+V((a*x,b*y,d*z)) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]] for d in (-1,1)])


def banner(main, trim, long):
    # Folded half mantle, swept behind the stance. Cloth thickness is visible at the hem.
    bottom = .19 if long else .61
    def seam(h):
        row = []
        for i in range(13):
            u = i/6-1
            x = u*(.28+.105*h) + .105*h*h
            y = .175+.32*h*h-.18*u*u+.037*cos(u*3*pi)
            z = 1.454 + (bottom-1.454)*h + .11*u*u*h
            row.append(V((x,y,z)))
        return row + [p+V((0,.031,0)) for p in row[::-1]]
    loft(main, [seam(h) for h in (.96,.64,.26,0)])
    loft(trim, [seam(1),seam(.96)])


def shield(hand, main, trim):
    p = hand + V((0,-.095,0))
    axis = V((.42,-1,.12)).normalized()
    across = V((-axis.y,axis.x,0)).normalized()
    up = axis.cross(across)
    for a,b,r,color in [(-.06,0,.385,'Iron'),(0,.024,.389,trim),(.024,.048,.342,main),
                        (.048,.061,.135,trim),(.061,.109,.105,'Silver')]:
        rod(color,p+axis*a,p+axis*b,r, sides=20)
    for i in range(8):
        ray = across*cos(i*pi/4)+up*sin(i*pi/4)
        blob('Sun', p+ray*.363+axis*.024,.016,.016,.016,6)
        if i%2 == 0:
            rod(trim,p+ray*.12+axis*.05,p+ray*.3+axis*.05,.042,.003,4)


def sword(hand, direction, size):
    d=V(direction).normalized()
    cross = V((d.z,0,-d.x)).normalized()
    rod('Hide',hand-d*.17,hand+d*.14,.033)
    rod('Brass',hand+d*.14-cross*.15,hand+d*.14+cross*.15,.032)
    blob('Brass',hand-d*.17,.045,.045,.045)
    side = d.cross(cross)
    loft('Silver', [[hand+d*t+delta*radius for delta in (cross,side*.4,-cross,-side*.4)]
                    for t,radius in ((.15,.068),(size-.12,.051),(size,.002))])


def staff(hand, healer):
    x,y,z = hand
    rod('Oak',(x,y,.024),(x,y,1.9),.034)
    for top in (.12,1.04,1.39,1.85,1.93):
        rod('Brass',(x,y,top-.07),(x,y,top),.048)
    for s in [-1,1]:
        rod('Brass',(x,y,1.83),(x+s*.146,y,2),.042,.023)
        rod('Sun',(x+s*.146,y,2),(x+s*.13,y,2.11),.023,.003)
    shape('Jade' if healer else 'Robin', [(x,y,z,r,r) for z,r in
          [(1.91,.01),(2.04,.104),(2.18,.005)]],6)


def bow(hand):
    def point(t):
        return hand + V((t*.21, .44*t*t, .745*t))
    for j in range(-6,6):
        rod('Oak' if abs(j) > 1 else 'Brass',point(j/6),point((j+1)/6),.032)
    rod('Linen',point(-1),point(1),.008)


def quiver():
    rod('Hide',(-.03,.23,.88),(.37,.24,1.51),.103)
    for j in range(4):
        rod('Oak',(.32+j*.04,.24,1.43),(.46+j*.04,.24,1.7),.013)
        rod('Flax',(.42+j*.04,.24,1.63),(.46+j*.04,.24,1.7),.02,.034,4)


def axe(hand):
    d=V((-.15,0,1))
    rod('Oak',hand-d*.65,hand+d*.78,.045)
    p=hand+d*.64
    rod('Brass',p-d*.1,p+d*.09,.082)
    for s in [-1,1]:
        rod('Iron',p,p+V((s*.205,0,0)),.085,.157,6)
        x,y,z = p
        for color, inner, outer in [('Iron',.11,.29),('Silver',.29,.34)]:
            profile=[]
            for r in (inner,outer):
                depth=.075 if r < .33 else .008
                profile.append([(x+s*r,y+a*depth,z+s*b*r*.83)
                                for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]])
            loft(color,profile)


def chopping_axe(hand):
    # Local cutting edge at (0, -.20, .50). Leave room for the off hand.
    rod('Oak',hand+V((0,0,-.28)),hand+V((0,0,.56)),.034,.04)
    rod('Hide',hand+V((0,0,-.27)),hand+V((0,0,.063)),.041)
    for h in (-.28,-.19,-.115,.052,.398):
        rod('Brass',hand+V((0,0,h)),hand+V((0,0,h+.021)),.044)
    box('Iron',hand+V((0,.033,.493)),.059,.069,.066)
    box('Silver',hand+V((0,.099,.493)),.054,.009,.058)
    def rim(y,w,h):
        return [hand+V((u*w,y,.5+t*h)) for u,t in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    loft('Iron',[rim(-.022,.059,.064),rim(-.105,.038,.075),rim(-.168,.018,.122)])
    loft('Silver',[rim(-.168,.018,.122),rim(-.2,.004,.129)])


def head(name, main, trim, hair, skin):
    # Face narrows below cheekbones. Deep brow and dark inset eyes read at a distance.
    shape(skin,[(0,-.067,1.455,.084,.096),(0,-.045,1.54,.155,.15),
                (0,-.038,1.69,.183,.177),(0,0,1.82,.145,.132)])
    blob(skin,(0,-.214,1.59),.037,.044,.042,6)
    for s in [-1,1]:
        blob('Sole',(s*.077,-.194,1.633),.021,.013,.026,6)
        rod(hair,(s*.033,-.216,1.676),(s*.123,-.173,1.699),.018,.012)
        blob(skin,(s*.163,0,1.61),.042,.046,.065)
    if name in ('milos','rada'):
        shape('Iron',[(0,0,1.698,.228,.24),(0,0,1.81,.202,.21),(0,0,1.915,.07,.08)])
        shape('Silver',[(0,0,1.69,.235,.245),(0,0,1.738,.23,.24)])
        for s in [-1,1]:
            rod('Iron',(s*.17,-.1,1.72),(s*.16,-.12,1.51),.077,.057)
            blob('Brass',(s*.17,-.183,1.717),.019,.019,.019)
        rod('Brass',(0,-.24,1.723),(0,-.25,1.565),.032,.019,5)
        rod('Silver',(0,0,1.9),(0,0,1.96),.065,.045)
        rod(main,(0,0,1.94),(0,.142,2.065),.038,.084)
        rod(main,(0,.142,2.065),(0,.395,1.872),.084,.008)
        return
    blob(hair,(0,.033,1.765),.211,.217,.16)
    blob(hair,(0,.107,1.63),.19,.13,.172)
    for s in [-1,1]:
        blob(hair,(s*.164,-.05,1.705),.054,.092,.115)
    if name in ('bora','oleg'):
        shape(hair,[(0,-.113,1.35,.057,.061),(0,-.099,1.475,.16,.142),
                    (0,-.063,1.553,.18,.151)])
        for s in [-1,1]:
            rod(hair,(0,-.214,1.56),(s*.125,-.195,1.499),.04,.021)
    if name in ('vuk','tara','iva'):
        cloth = main if name!='iva' else 'Linen'
        shape(cloth,[(0,.127,1.42,.234,.196),(0,.125,1.652,.246,.22),
                     (0,0,1.813,.23,.24),(0,.075,1.963,.112,.123),(0,.2,1.965,.025,.035)])
        for s in [-1,1]:
            rod(cloth,(s*.171,-.038,1.803),(s*.203,-.025,1.454),.074,.1)
            rod(trim,(s*.178,-.115,1.806),(s*.206,-.127,1.47),.012,.018)
        if name == 'vuk':
            blob('Coal',(0,-.107,1.533),.18,.131,.074)
        else:
            rod(trim,(-.125,-.183,1.765),(.125,-.183,1.765),.02)
            blob('Brass',(0,-.223,1.765),.042,.022,.042)
    if name in ('mira','oleg'):
        radius = .451 if name=='mira' else .326
        shape(main,[(0,0,1.733,radius,radius),(0,0,1.77,radius,radius),
                    (0,0,1.824,.238,.242)],16)
        shape(trim,[(0,0,1.799,.269,.272),(0,0,1.859,.243,.249)])
        if name=='mira':
            shape(main,[(0,0,1.854,.227,.236),(.033,.03,2.042,.146,.153),
                        (.129,.095,2.217,.07,.075),(.305,.118,2.203,.005,.005)])
        else:
            blob(main,(0,0,1.882),.219,.219,.114)
        blob('Sun',(0,-.26,1.834),.051,.029,.051)
    if name in ('bora','sena','dara'):
        shape(main,[(0,0,1.702,.214,.232),(0,0,1.762,.224,.237)])
        if name!='bora':
            blob(hair,(0,.175,1.91),.128,.147,.11)
            rod(hair,(0,.22,1.906),(.088,.346,1.493),.098,.039)
        else:
            for side in (-1,1):
                rod('Linen',(side*.156,0,1.761),(side*.323,0,1.827),.074,.044)
                rod('Linen',(side*.323,0,1.827),(side*.355,0,1.99),.044,.003)


# Coat, trim, hair, complexion, cloak.
people = {
    'milos': ('Red','Brass','Hide','Tan','Wine'),
    'iva': ('Teal','Brass','Flax','Blush','Linen'),
    'vuk': ('Coal','Wine','Sole','Umber','Wine'),
    'mira': ('Purple','Sun','Silver','Tan','Lilac'),
    'tara': ('Pine','Moss','Copper','Blush','Moss'),
    'bora': ('Copper','Flax','Leather','Tan',None),
    'sena': ('Wine','Brass','Sole','Umber',None),
    'oleg': ('Oak','Flax','Iron','Blush',None),
    'rada': ('Azure','Silver','Leather','Blush','Azure'),
    'dara': ('Teal','Sun','Copper','Tan','Red')
}


def figure(name, main, trim, hair, skin, cloak):
    fighter = name in ('milos','rada','dara')
    scout = name in ('sena','oleg')
    robes = name in ('mira','iva')
    broad = name == 'bora'
    spread = .17 if broad else .154
    shoulder = .32 if broad else .27 if fighter else .233
    knee = .485
    if cloak:
        part('Cape',(0,.18,1.445))
        banner(cloak,trim,robes or fighter)
    for side, suffix in [(-1,'L'),(1,'R')]:
        x = side*spread
        hip, leg, ankle = (x,0,.88), (x,0,knee), (x,0,.135)
        part('Thigh'+suffix, hip)
        rod('Coal',hip,leg,.142,.11)
        blob('Coal',hip,.125,.125,.106,8)
        part('Shin'+suffix, leg)
        blob('Coal',leg,.112,.114,.109,8)
        rod('Leather',ankle,leg,.088,.106)
        rod('Hide',(x,0,.4),leg,.114,.126)
        if fighter:
            rod('Iron',(x,-.066,.167),leg,.065,.114)
            blob('Silver',(x,-.104,knee),.099,.059,.112)
        rod('Oak',(x,0,.174),(x,0,.208),.098)
        part('Foot'+suffix,ankle)
        shape('Sole',[(x,-.05,0,.111,.186),(x,-.05,.05,.111,.186)],8)
        shape('Hide',[(x,-.05,.046,.116,.184),(x,-.06,.106,.107,.175),
                      (x,0,.191,.09,.117)],8)
        blob('Hide',ankle,.093,.094,.083,8)
    part('Pelvis',(0,0,.88))
    hem = .39 if robes else .701
    hemx = .36 if robes else .306
    hemy = .37 if robes else .242
    shape(main,[(0,.015,hem,hemx,hemy),(0,0,.911,.25,.184),(0,0,1,.21,.155)])
    shape(trim,[(0,.015,hem-.014,hemx+.007,hemy+.007),(0,.015,hem+.029,hemx,hemy)])
    if robes or fighter:
        loft('Linen' if name=='iva' else main, [[(-r,y,z),(r,y,z),(r,y+.03,z),(-r,y+.03,z)]
            for z,y,r in [(hem-.059,-hemy-.009,.114),(.95,-.201,.092)]])
    shape('Hide',[(0,0,.924,.256,.194),(0,0,1.024,.242,.192)])
    box('Brass',(0,-.196,.974),.066,.017,.054)
    box('Hide',(0,-.22,.974),.039,.009,.032)
    box('Leather',(-.213,-.123,.899),.071,.061,.08)
    box('Oak',(-.213,-.153,.933),.075,.049,.039)
    blob('Brass',(-.213,-.207,.917),.016,.015,.016)
    part('Chest',(0,0,.96))
    shape('Iron' if fighter else skin if broad else main,
          [(0,0,.933,.201,.159),(0,0,1.13,.221,.177),
           (0,-.02,1.312,shoulder+.038,.196),(0,0,1.447,shoulder,.147)])
    rod(skin,(0,0,1.387),(0,0,1.588),.108)
    rod('Leather',(-.22,-.095,1.405),(.197,-.143,.993),.06)
    if name=='tara':
        quiver()
    if scout:
        box('Leather',(0,.257,1.219),.221,.119,.245)
        box('Oak',(0,.287,1.335),.235,.117,.102)
        rod('Linen',(-.314,.252,1.526),(.314,.252,1.526),.1)
        for x in [-.155,.155]:
            rod('Hide',(x,.252,1.526),(x+.041,.252,1.526),.109)
    if broad:
        for j in range(14):
            a = j*tau/14
            blob('Linen' if j%3 else 'Flax',(.31*cos(a),.19*sin(a),1.399),.096,.093,.121)
    else:
        shape(cloak or 'Pine',[(0,-.018,1.349,shoulder+.038,.209),(0,0,1.438,.28,.21),
                               (0,0,1.505,.189,.162)])
        blob('Brass',(0,-.225,1.391),.062,.036,.062)
        blob(trim,(0,-.259,1.391),.029,.01,.029)
    part('Head',(0,0,1.47))
    head(name,main,trim,hair,skin)
    hands = {
        'milos': [(-.45,-.4,.959),(.321,-.492,1.127)],
        'rada': [(-.482,-.34,1.073),(.418,-.472,1.01)],
        'dara': [(-.425,-.4,1.201),(.42,-.475,1.048)],
        'vuk': [(-.461,-.308,.944),(.41,-.442,1.079)],
        'mira': [(-.474,-.22,1.19),(.316,-.456,1.278)],
        'iva': [(-.257,-.425,1.15),(.47,-.302,1.231)],
        'tara': [(-.205,-.319,1.284),(.523,-.458,1.137)],
        'bora': [(-.576,-.405,1.037),(.486,-.246,.815)],
        'sena': [(-.388,-.379,1.084),(.182,-.403,1.169)],
        'oleg': [(-.463,-.193,1.179),(.146,-.339,1.082)]
    }
    left,right = map(V,hands[name])
    for s,hand,suffix in [(-1,left,'L'),(1,right,'R')]:
        start = V((s*shoulder,-.008,1.373))
        elbow = V((s*(shoulder+.132),-.062,1.042))
        part('Arm'+suffix,start)
        blob(skin if broad else main,start,.134,.136,.119,8)
        rod(skin if broad else main,start,elbow,.13,.089)
        if fighter:
            x = s*(shoulder+.036)
            shape('Silver',[(x,0,1.268,.166,.188),(x,0,1.408,.154,.177),(x,0,1.495,.079,.088)])
            shape(trim,[(x,0,1.269,.172,.191),(x,0,1.302,.169,.193)])
        part('Forearm'+suffix,elbow)
        blob('Hide',elbow,.1,.1,.1)
        rod(skin if broad else main,elbow,hand,.079,.068)
        rod('Iron' if fighter else 'Leather',elbow.lerp(hand,.194),elbow.lerp(hand,.894),.098,.077)
        rod(trim,elbow.lerp(hand,.751),elbow.lerp(hand,.877),.086,.082)
        part('Hand'+suffix,hand)
        blob('Hide' if fighter else skin,hand,.083,.092,.097)
    if fighter:
        part('GearR',right)
        shield(right,main,'Brass' if name!='rada' else 'Silver')
        part('GearL',left)
        direction = (-.367,-.551,.91) if name!='milos' else (-.321,-.761,-.509)
        sword(left,direction,.831)
        part('ChopAxe',left)
        chopping_axe(left)
    if name=='vuk':
        part('GearL',left)
        sword(left,(-.83,-.49,-.391),.482)
        part('GearR',right)
        sword(right,(.46,-.72,.418),.526)
    if name=='bora':
        part('GearL',left)
        axe(left)
    if name=='iva':
        part('GearR',right)
        staff(right,True)
        part('GearL',left)
        box('Wine',left+V((0,-.087,.08)),.153,.045,.191)
        box('Sun',left+V((0,-.137,.08)),.028,.007,.126)
        box('Sun',left+V((0,-.137,.12)),.084,.007,.026)
    if name=='mira':
        part('GearL',left)
        staff(left,False)
        part('GearR',right)
        blob('Jade',right+V((0,0,.189)),.118,.118,.122,8)
    if name=='tara':
        part('GearR',right)
        bow(right)
    if scout:
        part('GearL',left)
        if name=='sena':
            box('Linen',(-.103,-.398,1.182),.282,.013,.173)
            for hand in (left,right):
                rod('Flax',(hand.x,-.405,1),(hand.x,-.405,1.382),.031)
        else:
            x,y,z=left
            rod('Oak',(x,y,0),(x,y,1.683),.036)
            blob('Brass',(x,y,1.685),.063,.068,.069)


for index, (name, clothing) in enumerate(people.items()):
    pieces = {}
    figure(name, *clothing)
    group = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(group)
    for key, (pivot, points, polygons, paints, swatches) in pieces.items():
        label = name + '_' + key
        mesh = bpy.data.meshes.new(label)
        mesh.from_pydata([V(p)-pivot for p in points], [], polygons)
        for swatch in swatches:
            mesh.materials.append(materials[swatch])
        mesh.polygons.foreach_set('material_index', paints)
        mesh.update()
        assert not mesh.validate(verbose=True)
        obj = bpy.data.objects.new(label, mesh)
        group.objects.link(obj)
        obj.location = pivot
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
    bpy.context.view_layer.update()
    heights = [v.co.z+obj.location.z for obj in group.objects for v in obj.data.vertices]
    assert abs(min(heights)) < .0001 and 1.9 < max(heights) < 2.25
    print(name, 'height', round(max(heights),3), 'parts',len(pieces))
    bpy.ops.export_scene.fbx(
        filepath=str(UNITY/(name+'.fbx')), use_selection=True, object_types={'MESH'},
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True, bake_anim=False, use_triangles=True)
    for obj in group.objects:
        obj.select_set(False)
        obj.location += V(((index%5-2)*1.87, (index//5-.5)*2.6, 0))
        if obj.name.endswith('_ChopAxe'):
            # Optional swap, visible in the exported FBX for runtime equipment changes.
            obj.hide_set(True)
            obj.hide_render = True

palette_path = OUT / 'palette.json'
if not palette_path.exists() or json.loads(palette_path.read_text(encoding='utf8')) != palette:
    palette_path.write_text(json.dumps(palette, indent=2)+'\n', encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Miniatures.blend'), compress=True)
