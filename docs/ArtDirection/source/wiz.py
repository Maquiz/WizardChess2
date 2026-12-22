import bpy,sys,math,random
from mathutils import Vector,Matrix
a=sys.argv[sys.argv.index('--')+1:]; MODE,OUT,RW,SPP=a[0],a[1],int(a[2]),int(a[3])
R=random.Random(5); D=bpy.data
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; col=sc.collection
P="D:/GitHub/WizardChess2/Wizard Chess/Assets/Free Low Poly Chess Set/"
# ---- node helper ----
class G:
    def __init__(s,name,world=False):
        s.m=(D.worlds if world else D.materials).new(name); s.m.use_nodes=True; s.t=s.m.node_tree; s.t.nodes.clear()
    def n(s,k,ins={},**kw):
        q=s.t.nodes.new(k)
        for a,b in kw.items(): setattr(q,a,b)
        for a,b in ins.items():
            i=q.inputs[a]
            if hasattr(b,'is_output'): s.t.links.new(b,i)
            elif isinstance(b,bpy.types.Node): s.t.links.new(b.outputs[0],i)
            else: i.default_value=b
        return q
    def m_(s,op,a,b=0,c=0,clamp=False): 
        q=s.n('ShaderNodeMath',{0:a,1:b},operation=op,use_clamp=clamp); return q.outputs[0]
    def ramp(s,f,st,ip='LINEAR'):
        q=s.n('ShaderNodeValToRGB',{0:f}); e=q.color_ramp; e.interpolation=ip
        while len(e.elements)<len(st): e.elements.new(.5)
        for el,(p,c) in zip(e.elements,st): el.position=p; el.color=(*c,1) if len(c)==3 else c
        return q.outputs[0]
    def mr(s,v,a,b,c=0,d=1): return s.n('ShaderNodeMapRange',{0:v,1:a,2:b,3:c,4:d},interpolation_type='SMOOTHSTEP').outputs[0]
    def out(s,surf=None,vol=None):
        o=s.n('ShaderNodeOutputMaterial')
        if surf: s.t.links.new(surf.outputs[0],o.inputs[0])
        if vol: s.t.links.new(vol.outputs[0],o.inputs[1])
        return s.m
    def pos(s,sc_=(1,1,1),seed=True):
        c=s.n('ShaderNodeTexCoord').outputs['Object']; v=s.n('ShaderNodeVectorMath',{0:c,1:sc_},operation='MULTIPLY').outputs[0]
        if seed:
            r=s.n('ShaderNodeObjectInfo').outputs['Random']; k=s.n('ShaderNodeCombineXYZ',{0:s.m_('MULTIPLY',r,37),1:s.m_('MULTIPLY',r,91),2:s.m_('MULTIPLY',r,53)})
            v=s.n('ShaderNodeVectorMath',{0:v,1:k.outputs[0]}).outputs[0]
        return v
    def noise(s,v,sc_,d=5,dist=0): return s.n('ShaderNodeTexNoise',{'Vector':v,'Scale':sc_,'Detail':d,'Distortion':dist}).outputs[0]
    def crack(s,v,sc_):
        w=s.n('ShaderNodeVectorMath',{0:v,1:s.n('ShaderNodeVectorMath',{0:s.n('ShaderNodeTexNoise',{'Vector':v,'Scale':sc_*1.3,'Detail':3}).outputs[1],1:(.16,.16,.16)},operation='MULTIPLY').outputs[0]}).outputs[0]
        return s.n('ShaderNodeTexVoronoi',{'Vector':w,'Scale':sc_},feature='DISTANCE_TO_EDGE').outputs[0]
def ice(name='ice',deep=(.30,.72,1.0),dens=1.1,frost=.42,glow=.42):
    g=G(name); v=g.pos(); ck=g.crack(v,3.2); nz=g.noise(v,7); fr=g.mr(g.noise(v,2.6,8),.48,.72)
    b=g.n('ShaderNodeBump',{'Strength':.35,'Distance':.04,'Height':g.m_('ADD',g.m_('MULTIPLY',g.mr(ck,0,.05),.5),nz)})
    up=g.n('ShaderNodeSeparateXYZ',{0:g.n('ShaderNodeNewGeometry').outputs['Normal']}).outputs[2]
    fz=g.m_('MULTIPLY',g.m_('ADD',g.m_('MULTIPLY',fr,.55),g.m_('MULTIPLY',g.mr(up,.35,.95),.6),clamp=True),frost,clamp=True)
    gl=g.n('ShaderNodeBsdfPrincipled',{'Base Color':(.62,.88,1,1),'Roughness':g.m_('ADD',.04,g.m_('MULTIPLY',fr,.18)),'IOR':1.31,'Transmission Weight':1,'Normal':b,'Emission Color':(.22,.68,1,1),'Emission Strength':g.m_('ADD',g.m_('MULTIPLY',g.mr(ck,.014,0),.3),g.m_('MULTIPLY',g.m_('POWER',g.n('ShaderNodeLayerWeight',{0:.4}).outputs[1],2.2),glow*2.2))})
    sn=g.n('ShaderNodeBsdfPrincipled',{'Base Color':(.85,.95,1,1),'Roughness':.55,'Subsurface Weight':.6,'Subsurface Radius':(.1,.2,.35),'Normal':b})
    mx=g.n('ShaderNodeMixShader',{0:fz}); g.t.links.new(gl.outputs[0],mx.inputs[1]); g.t.links.new(sn.outputs[0],mx.inputs[2])
    return g.out(mx,g.n('ShaderNodeVolumePrincipled',{'Color':(0,0,0,1),'Absorption Color':(*deep,1),'Density':dens,'Emission Color':(.05,.42,1,1),'Emission Strength':glow}))
def lava(name='lava',glow=9,sc_=3.4,w=.036,base=(.018,.012,.012),rim=0):
    g=G(name); v=g.pos(); ck=g.crack(v,sc_); nz=g.noise(v,9,8); hot=g.mr(ck,w,0); hot=g.m_('MULTIPLY',hot,g.mr(g.noise(v,1.6),.36,.6))
    c=g.ramp(hot,[(0,(.4,.006,0)),(.5,(1,.06,.002)),(1,(1,.3,.03))])
    b=g.n('ShaderNodeBump',{'Strength':.8,'Distance':.05,'Height':g.m_('ADD',g.mr(ck,0,.12),g.m_('MULTIPLY',nz,.7))})
    return g.out(g.n('ShaderNodeBsdfPrincipled',{'Base Color':(*base,1),'Roughness':g.m_('ADD',.35,g.m_('MULTIPLY',nz,.5)),'Normal':b,'Emission Color':g.n('ShaderNodeMix',{0:hot,6:(1,.16,.01,1),7:c},data_type='RGBA').outputs[2],'Emission Strength':g.m_('ADD',g.m_('MULTIPLY',hot,glow),g.m_('MULTIPLY',g.m_('POWER',g.n('ShaderNodeLayerWeight',{0:.4}).outputs[1],2.5),rim))}))
def earth():
    g=G('earth'); v=g.pos(); nz=g.noise(v,6,9); ck=g.crack(v,2.6)
    up=g.n('ShaderNodeSeparateXYZ',{0:g.n('ShaderNodeNewGeometry').outputs['Normal']}).outputs[2]
    ms=g.mr(g.m_('ADD',g.m_('MULTIPLY',up,.45),g.noise(v,3.2,8)),.56,.72)
    st=g.ramp(nz,[(.25,(.09,.065,.045)),(.55,(.30,.24,.17)),(.8,(.5,.42,.3))]); mo=g.ramp(g.noise(v,24,6),[(.3,(.02,.09,.012)),(.7,(.16,.42,.05))])
    c=g.n('ShaderNodeMix',{0:ms,6:st,7:mo},data_type='RGBA').outputs[2]
    b=g.n('ShaderNodeBump',{'Strength':1,'Distance':.06,'Height':g.m_('ADD',g.m_('ADD',nz,g.mr(ck,0,.08)),g.m_('MULTIPLY',ms,g.noise(v,45,4)))})
    e=g.m_('MULTIPLY',g.mr(ck,.022,0),g.mr(g.noise(v,1.4),.5,.6))
    return g.out(g.n('ShaderNodeBsdfPrincipled',{'Base Color':c,'Roughness':.85,'Normal':b,'Emission Color':(.35,1,.12,1),'Emission Strength':g.m_('MULTIPLY',e,9)}))
def storm():
    g=G('storm'); v=g.pos(); b=g.n('ShaderNodeBump',{'Strength':.12,'Distance':.02,'Height':g.noise(v,5)})
    f=g.m_('POWER',g.n('ShaderNodeLayerWeight',{0:.35}).outputs[1],3)
    return g.out(g.n('ShaderNodeBsdfPrincipled',{'Base Color':(.86,.89,.95,1),'Metallic':1,'Roughness':.27,'Normal':b,'Emission Color':(.9,1,.55,1),'Emission Strength':g.m_('MULTIPLY',f,.9)}))
def shadow():
    g=G('shadow'); v=g.pos(); f=g.n('ShaderNodeLayerWeight',{0:.35}).outputs[1]; b=g.n('ShaderNodeBump',{'Strength':.35,'Distance':.04,'Height':g.noise(v,4,6,1)})
    e=g.m_('ADD',g.m_('MULTIPLY',g.m_('POWER',f,3),1.6),g.m_('MULTIPLY',g.m_('MULTIPLY',g.mr(g.crack(v,2.2),.02,0),g.mr(g.noise(v,1.7),.5,.6)),14))
    return g.out(g.n('ShaderNodeBsdfPrincipled',{'Base Color':(.012,.005,.03,1),'Roughness':.13,'Coat Weight':1,'Normal':b,'Emission Color':(.42,.07,1,1),'Emission Strength':e}))
def flame(name='flame',top=2.35,rad=.5,st=20,cols=None,smoke=False,scol=(.25,.08,.5),ecol=(.35,.05,1),sd=7,back=False):
    g=G(name); p=g.pos(seed=False); xyz=g.n('ShaderNodeSeparateXYZ',{0:p}).outputs; z=g.m_('DIVIDE',xyz[2],top)
    r=g.m_('SQRT',g.m_('ADD',g.m_('MULTIPLY',xyz[0],xyz[0]),g.m_('MULTIPLY',xyz[1],xyz[1])))
    n1=g.noise(g.pos((1,1,.42)),3.1,5,1.1); n2=g.noise(g.pos((1,1,.3)),6.5,4,.6)
    pr=g.ramp(z,[(0,(rad*.8,)*3),(.12,(rad,)*3),(.55,(rad*.62,)*3),(.8,(rad*.3,)*3),(1,(0,)*3)])
    d=g.m_('SUBTRACT',g.m_('ADD',pr,g.m_('MULTIPLY',g.m_('SUBTRACT',n1,.52),g.m_('ADD',.55,g.m_('MULTIPLY',z,1.5)))),r)
    tong=g.mr(n2,.46,.62); dens=g.m_('MULTIPLY',g.mr(d,-.01,.11),tong); dens=g.m_('MULTIPLY',dens,g.mr(z,0,.05))
    dens=g.m_('MULTIPLY',dens,g.mr(z,1,.7))
    if not smoke: dens=g.m_('MULTIPLY',dens,g.m_('MAXIMUM',g.mr(xyz[1],-.06,.06),g.mr(z,.56,.68)))
    heat=g.m_('MULTIPLY',g.m_('ADD',g.m_('MULTIPLY',d,2.4),g.m_('MULTIPLY',n2,.5)),g.mr(z,1.05,.2,.35,1),clamp=True)
    c=g.ramp(heat,cols or [(0,(.5,.008,0)),(.28,(1,.06,.001)),(.52,(1,.22,.006)),(.85,(1,.55,.07))])
    if back: dens=g.m_('MULTIPLY',dens,g.m_('MAXIMUM',g.mr(xyz[1],-.05,.15),g.mr(z,.42,.18)))
    if smoke: return g.out(None,g.n('ShaderNodeVolumePrincipled',{'Color':(*scol,1),'Density':g.m_('MULTIPLY',dens,sd),'Emission Color':(*ecol,1),'Emission Strength':g.m_('MULTIPLY',dens,st)}))
    return g.out(None,g.n('ShaderNodeEmission',{0:c,1:g.m_('MULTIPLY',dens,st)}))
def emis(n,c,s):
    g=G(n); return g.out(g.n('ShaderNodeEmission',{0:(*c,1),1:s}))
M=dict(ice=ice(),fire=lava(sc_=2.3,w=.03,rim=1.2),earth=earth(),storm=storm(),shadow=shadow()); FL=flame(); SR=lava('scen',5,1.8,.028); SI=ice('far',(.12,.45,.9),1.6,.3,.10); SM=flame('smoke',1.75,.62,2.4,smoke=True,back=True); MIST=flame('mist',1.0,.84,1.5,smoke=True,scol=(.92,.97,1),ecol=(.78,.9,1),sd=3.2,back=True); DUST=flame('dust',.62,.86,.05,smoke=True,scol=(.62,.46,.27),ecol=(.5,.35,.15),sd=2.6,back=True); VIO=emis('vio',(.5,.1,1),11); VIOL=emis('viol',(.55,.16,1),6); ARC=emis('arc',(.92,1,.16),16); ARCB=emis('arcb',(.35,.6,1),26)
# ---- geometry ----
ME={}
for t in('pawn','rook','knight','bishop','queen','king'):
    b=set(D.objects); bpy.ops.import_scene.fbx(filepath=f'{P}{t.title()}/Mesh/{t}.fbx'); o=[x for x in set(D.objects)-b if x.type=='MESH'][0]
    m=o.data.copy(); m.transform(o.matrix_world); xs=[v.co.x for v in m.vertices]; ys=[v.co.y for v in m.vertices]
    base=[v.co for v in m.vertices if v.co.z<.03]; cx=(min(c.x for c in base)+max(c.x for c in base))/2; cy=(min(c.y for c in base)+max(c.y for c in base))/2
    m.transform(Matrix.Translation((-cx,-cy,0))); m.materials.clear(); m.materials.append(None); ME[t]=(m,max(v.co.z for v in m.vertices))
    for x in set(D.objects)-b: D.objects.remove(x)
def obj(m,mat,loc,rot=(0,0,0),s=1,bev=0):
    o=D.objects.new('o',m); col.objects.link(o); o.location=loc; o.rotation_euler=rot; o.scale=(s,)*3 if not hasattr(s,'__len__') else s
    if mat:
        if not m.materials: m.materials.append(None)
        o.material_slots[0].link='OBJECT'; o.material_slots[0].material=mat
    if bev:
        q=o.modifiers.new('b','BEVEL'); q.width=bev; q.segments=2; q.limit_method='ANGLE'; q.angle_limit=math.radians(25)
    return o
def mesh(v,f): m=D.meshes.new('m'); m.from_pydata(v,[],f); m.update(); return m
def box(x0,x1,y0,y1,z0,z1): return mesh([(x,y,z) for z in(z0,z1) for x,y in((x0,y0),(x1,y0),(x1,y1),(x0,y1))],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
def shard(n=6):
    v=[];f=[]
    for z,r in((-.1,.13),(.62,.17)): v+=[(r*math.cos(i*6.283/n)*R.uniform(.85,1.1),r*math.sin(i*6.283/n)*R.uniform(.85,1.1),z+(R.uniform(-.08,.08) if z>0 else 0)) for i in range(n)]
    v+=[(R.uniform(-.05,.05),R.uniform(-.05,.05),1)]
    f=[tuple(range(n))[::-1]]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[(n+i,n+(i+1)%n,2*n) for i in range(n)]
    return mesh(v,f)
FB=box(-.62,.62,-.62,.62,0,2.4); SB=box(-1,1,-1,1,0,1.8)
def fire(loc,h=1.72,s=1): obj(FB,FL,loc,(0,0,R.uniform(-.25,.25)),(s,s,s*(h+.75)/2.35))
def bolt(p,q,w=.012,mat=None,n=5,j=.13,br=2):
    pts=[Vector(p),Vector(q)]; L=(pts[1]-pts[0]).length; am=L*j
    for _ in range(n):
        z=[]
        for a,b in zip(pts,pts[1:]): z+=[a,(a+b)/2+Vector((R.gauss(0,am),R.gauss(0,am*.5),R.gauss(0,am*.6)))]
        pts=z+[pts[-1]]; am*=.5
    c=D.curves.new('c','CURVE'); c.dimensions='3D'; c.bevel_depth=w; sp=c.splines.new('POLY'); sp.points.add(len(pts)-1)
    for i,(k,z) in enumerate(zip(sp.points,pts)): k.co=(*z,1); k.radius=1-.6*i/len(pts)
    c.materials.append(mat or ARC); o=D.objects.new('c',c); col.objects.link(o)
    for _ in range(br):
        i=R.randrange(len(pts)//5,len(pts)*3//4); a=pts[i]; d=(pts[-1]-pts[0]).normalized()
        bolt(a,a+d*L*R.uniform(.15,.3)+Vector((R.choice((-1,1))*L*R.uniform(.1,.22),0,0)),w*.45,mat,4,.12,0)
def light(loc,c,e,r=.3,k='POINT'):
    l=D.lights.new('l',k); l.color=c; l.energy=e
    if k=='AREA': l.size=r
    elif k!='SUN': l.shadow_soft_size=r
    o=D.objects.new('l',l); col.objects.link(o); o.location=loc; o.visible_camera=False; o.visible_transmission=False; o.visible_glossy=k=='AREA'; return o
def aim(o,t): o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def piece(t,e,loc,rz=0,s=1,fx=True):
    m,h=ME[t]; x,y,z=loc; obj(m,M[e],loc,(0,0,rz),s,.012)
    if not fx: return
    if e=='fire': fire(loc,h+(-.15 if t=='pawn' else .05 if MODE=='match' else .2),s*(.8 if t=='pawn' else .95)); light((x,y-.1*s,z+h*s*.75),(1,.36,.08),14*s*s,.25*s)
    if e=='ice':
        for i in range(5):
            a=i*1.256+R.uniform(-.3,.3); obj(shard(),M['ice'],(x+.36*s*math.cos(a),y+.36*s*math.sin(a),z),(R.uniform(.1,.45)*-math.sin(a),R.uniform(.1,.45)*math.cos(a),a),s*R.uniform(.22,.42))
        light((x,y+.5*s,z+.8*s),(.3,.75,1),16*s*s,.2*s)
    if e=='storm':
        for i in range(4):
            a=R.uniform(0,6.28); bolt((x+.42*s*math.cos(a),y+.42*s*math.sin(a),z+.02),(x+.16*s*math.cos(a+2),y+.16*s*math.sin(a+2)-.12*s,z+h*s*R.uniform(.7,1.02)),.0045*s,None,5,.12,1)
        light((x+.3*s,y-.6*s,z+1.1*s),(.95,1,.6),9*s*s,.1)
    if e=='ice': obj(SB,MIST,loc,(0,0,0),(s,s,s*1.0))
    if e=='earth':
        obj(SB,DUST,loc,(0,0,0),s)
        if t!='pawn':
            for i in range(30):
                a=R.uniform(-.5,3.6) if i%4 else R.uniform(0,6.28); q=R.uniform(.45,.95)*s; zz=(R.uniform(.15,1.5) if math.sin(a)>-.1 else R.uniform(.02,.3))*s; w=R.uniform(.035,.06)*s
                lm=[(0,-1.5,0),(.6,-.6,.18),(.62,.3,.2),(0,1.5,-.1),(-.62,.3,.2),(-.6,-.6,.18),(0,0,0)]
                obj(mesh([(X*w,Y*w,Z*w) for X,Y,Z in lm],[(0,1,6),(1,2,6),(2,3,6),(3,4,6),(4,5,6),(5,0,6)]),LEAF[i%3],(x+q*math.cos(a),y+q*math.sin(a),z+zz),(R.uniform(0,6),R.uniform(0,6),R.uniform(0,6)))
    if e=='shadow' and t!='pawn':
        for k in range(3):
            c=D.curves.new('w','CURVE'); c.dimensions='3D'; c.bevel_depth=.011*s; sp=c.splines.new('POLY'); sp.points.add(70)
            for i,k2 in enumerate(sp.points):
                u=i/70; an=k*2.09+u*5.2+.4; rr=(.74-.36*u+.05*math.sin(u*17+k))*s; k2.co=(x+rr*math.cos(an),y+rr*math.sin(an),z+(.04+1.72*u**1.25)*s,1); k2.radius=(math.sin(3.14*u)**1.3+.02)*(1 if math.sin(an)>-.25 or u<.16 else .001)
            c.materials.append(VIO); o=D.objects.new('w',c); col.objects.link(o)
        for i in range(70):
            u=R.random(); an=R.uniform(-.3,3.5) if u>.25 else R.uniform(0,6.28); rr=R.uniform(.42,.85)*(1.05-.4*u)*s; q=R.uniform(.006,.02)*s
            obj(mesh([(q,0,0),(-q,0,0),(0,q,0),(0,-q,0),(0,0,q*2),(0,0,-q*2)],[(0,2,4),(2,1,4),(1,3,4),(3,0,4),(2,0,5),(1,2,5),(3,1,5),(0,3,5)]),VIOL,(x+rr*math.cos(an),y+rr*math.sin(an),z+1.75*u*s))
    if e=='shadow': obj(SB,SM,loc,(0,0,0),s); light((x+.3*s,y+.4*s,z+.6*s),(.5,.1,1),16*s*s,.2)
    if e=='earth':
        g=D.materials.get('leaf') or (lambda q:q.out(q.n('ShaderNodeBsdfPrincipled',{'Base Color':(.12,.42,.04,1),'Roughness':.5,'Subsurface Weight':.3})))(G('leaf'))
        v=[];f=[]
        for i in range(260):
            a=R.uniform(0,6.28); r=R.uniform(.33,.62)*s; q=R.uniform(0,6.28); w=.012*s; hh=R.uniform(.05,.2)*s*(1.2-r/s); X,Y=r*math.cos(a),r*math.sin(a); k=len(v)
            v+=[(X-w*math.cos(q),Y-w*math.sin(q),0),(X+w*math.cos(q),Y+w*math.sin(q),0),(X+R.uniform(-.06,.06)*s,Y+R.uniform(-.06,.06)*s,hh)]; f.append((k,k+1,k+2))
        obj(mesh(v,f),g,loc)
def embers(n,box_,mat,s=.012):
    v=[];f=[]
    for _ in range(n):
        c=[R.uniform(*b) for b in box_]; r=s*R.uniform(.4,1.5); k=len(v)
        v+=[(c[0]+r,c[1],c[2]),(c[0]-r,c[1],c[2]),(c[0],c[1]+r,c[2]),(c[0],c[1]-r,c[2]),(c[0],c[1],c[2]+r*1.6),(c[0],c[1],c[2]-r*1.6)]
        f+=[tuple(k+i for i in t) for t in((0,2,4),(2,1,4),(1,3,4),(3,0,4),(2,0,5),(1,2,5),(3,1,5),(0,3,5))]
    obj(mesh(v,f),mat,(0,0,0))
def rock(loc,s,mat,sub=4,amp=.35,seed=0):
    import bmesh; b=bmesh.new(); bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1); m=D.meshes.new('r'); b.to_mesh(m); b.free()
    o=obj(m,mat,loc,(0,0,seed),s); t=D.textures.new('t','VORONOI'); t.noise_scale=.7; q=o.modifiers.new('d','DISPLACE'); q.texture=t; q.strength=amp; q.texture_coords='LOCAL'; return o
def world(warm=1):
    g=G('w',True); d=g.n('ShaderNodeTexCoord').outputs['Generated']; x,y,z=g.n('ShaderNodeSeparateXYZ',{0:d}).outputs
    base=g.ramp(g.m_('ADD',g.m_('MULTIPLY',z,.9),.42),[(.3,(.02,.012,.05)),(.42,(.55,.12,.2)),(.52,(.2,.045,.26)),(.72,(.03,.02,.15)),(1,(.006,.006,.05))])
    side=g.ramp(g.m_('ADD',g.m_('MULTIPLY',x,.8),.5),[(.15,(1.5,.38,.14)),(.5,(.9,.7,1)),(.85,(.12,.65,1.7))])
    c=g.n('ShaderNodeMix',{0:1,6:base,7:side},data_type='RGBA',blend_type='MULTIPLY').outputs[2]
    n=g.mr(g.noise(d,2.3,9,1.2),.42,.74); neb=g.n('ShaderNodeMix',{0:n,6:(.12,.12,.18,1),7:(2.6,2.1,2.5,1)},data_type='RGBA').outputs[2]
    c=g.n('ShaderNodeMix',{0:.8,6:c,7:neb},data_type='RGBA',blend_type='MULTIPLY').outputs[2]
    st=g.mr(g.n('ShaderNodeTexVoronoi',{'Vector':d,'Scale':95}).outputs[0],.055,.015); st=g.m_('MULTIPLY',st,g.mr(z,.0,.3,0,5))
    c=g.n('ShaderNodeMix',{0:1,6:c,7:g.n('ShaderNodeCombineXYZ',{0:st,1:st,2:st}).outputs[0]},data_type='RGBA',blend_type='ADD').outputs[2]
    o=g.n('ShaderNodeOutputWorld'); b=g.n('ShaderNodeBackground',{0:c,1:1.5}); g.t.links.new(b.outputs[0],o.inputs[0]); sc.world=g.m
cam=D.objects.new('cam',D.cameras.new('cam')); col.objects.link(cam); sc.camera=cam
def camera(loc,t,lens,dof=None):
    cam.location=loc; aim(cam,t); cam.data.lens=lens
    if dof: cam.data.dof.use_dof=True; cam.data.dof.focus_distance=(Vector(dof)-Vector(loc)).length; cam.data.dof.aperture_fstop=.9
LEAF=[(lambda q:q.out(q.n('ShaderNodeBsdfPrincipled',{'Base Color':(*c,1),'Roughness':.5,'Emission Color':(*c,1),'Emission Strength':.35})))(G('lf')) for c in((.22,.55,.06),(.5,.6,.07),(.75,.33,.04))]
EM=emis('ember',(1,.13,.01),14); SN=emis('snow',(.5,.8,1),3); world()
stone=lambda:M.get('stone') or M.setdefault('stone',(lambda g:(lambda v:g.out(g.n('ShaderNodeBsdfPrincipled',{'Base Color':g.ramp(g.noise(v,3,8),[(.3,(.03,.028,.045)),(.75,(.16,.14,.2))]),'Roughness':.55,'Normal':g.n('ShaderNodeBump',{'Strength':.7,'Distance':.05,'Height':g.noise(v,7,9)})})))(g.pos()))(G('stone')))
def key(p,t,c,e,s): aim(light(p,c,e,s,'AREA'),t)
if MODE=='lineup':
    for i,(t,e) in enumerate((('rook','earth'),('king','fire'),('bishop','shadow'),('queen','storm'),('knight','ice'))):
        x=(i-2)*1.32; y=.28*abs(i-2); import bmesh; b=bmesh.new(); bmesh.ops.create_cone(b,cap_ends=True,segments=6,radius1=.74,radius2=.68,depth=.3); m=D.meshes.new('h'); b.to_mesh(m); b.free()
        obj(m,{'fire':M['fire'],'ice':M['ice'],'earth':M['earth']}.get(e,stone()),(x,-y,-.15),(0,0,.52),1,.03); piece(t,e,(x,-y,0),{'knight':math.pi*.5+.5}.get(t,.3))
    rock((0,.6,-1.62),(5.2,2.6,1.35),stone(),6,.3)
    for i in range(9): obj(shard(),SI,(R.uniform(4.1,6),R.uniform(2.2,4.8),-.5),(R.uniform(-.3,.3),R.uniform(-.3,.3),R.uniform(0,6)),R.uniform(1,2.5))
    for i in range(12): obj(shard(5),SR,(R.uniform(-6.4,-4.5),R.uniform(1.8,4.6),-.6),(R.uniform(-.25,.25),R.uniform(-.25,.25),R.uniform(0,6)),R.uniform(1.2,2.6))
    key((0,-5,4.5),(0,0,.8),(1,.93,.9),190,3); key((4,4,4),(0,0,.8),(.35,.6,1),320,2); key((-4,4,4),(0,0,.8),(1,.4,.15),280,2)
    embers(48,((-4,.2),(1.6,3.5),(0,3)),EM,.006); embers(52,((.6,4),(1.6,3.5),(0,3)),SN,.005); camera((0,-8.6,1.9),(0,0,.95),43,(0,-.3,.9))
if MODE=='clash':
    piece('king','fire',(-.95,0,0),.3,1.5); piece('knight','ice',(1.05,-.1,0),math.pi*1.5-.3,1.75)
    for i in range(3): fire((-1.75+i*.55,.4+R.uniform(-.3,.3),-.15),R.uniform(.2,.7),R.uniform(.7,1))
    for sx,mt in((-1,'fire'),(1,'ice')): rock((sx*2.55,.6,-1.5),(2.75,2.4,1.4),SR if mt=='fire' else ice('ice2',(.2,.62,1),.55,.9,.12),6,.35,sx)
    for i in range(20): obj(shard(),M['ice'],(R.uniform(2.6,6.5),R.uniform(1.8,5.5),-.6),(R.uniform(-.3,.3),R.uniform(-.1,.5),R.uniform(0,6)),R.uniform(1.2,3.6))
    for i in range(16): obj(shard(5),SR,(R.uniform(-8,-1.7),R.uniform(1.8,5.5),-.7),(R.uniform(-.25,.25),R.uniform(-.5,.1),R.uniform(0,6)),R.uniform(1.4,3.6))
    bolt((.3,1.6,6),(.05,.35,-.6),.02,ARCB,6,.09,6); bolt((-.6,-.1,2.45),(.6,-.1,1.7),.008,ARC,6,.12,3); light((.05,.5,1.6),(.75,.85,1),240,.3)
    key((-1,-6,4),(0,0,1),(1,.9,.88),190,3); key((5,4,4),(1,0,1.2),(.3,.6,1),520,2); key((-5,4,4),(-1,0,1.2),(1,.35,.1),420,2)
    embers(84,((-5,.2),(1.6,3.5),(0,4.5)),EM,.0075); embers(84,((.3,5),(1.6,3.5),(0,4.5)),SN,.006); camera((-1.25,-8.2,1.55),(-1.25,0,1.42),44,(0,-.2,1.2))
if MODE=='match':
    dk=lava('tl',.9,1.2,.02,(.03,.018,.016)); gq=G('sand'); v=gq.pos(); lt=gq.out(gq.n('ShaderNodeBsdfPrincipled',{'Base Color':gq.ramp(gq.noise(v,4,8),[(.3,(.42,.2,.1)),(.7,(.78,.48,.27))]),'Roughness':.45,'Normal':gq.n('ShaderNodeBump',{'Strength':.4,'Distance':.03,'Height':gq.noise(v,9,8)})}))
    di=ice('di',(.04,.25,.8),3.5,.1,.10); li=ice('li',(.5,.85,1),.5,.95,.15); M['fire']=lava('lavab',7,1.55,.026,(.05,.022,.016),1.6)
    for r in range(8):
        for c in range(8): obj(box(-.485,.485,-.485,.485,-.26,0),((dk,lt) if r<4 else (di,li))[(r+c)%2],(c-3.5,r-3.5,R.uniform(-.012,.012)),(0,0,0),1,.03)
    for bx in((-4.5,4.5,-4.5,-4.04),(-4.5,4.5,4.04,4.5),(-4.5,-4.04,-4.04,4.04),(4.04,4.5,-4.04,4.04)): obj(box(*bx,-.42,.06),stone(),(0,0,0),(0,0,0),1,.05)
    obj(box(-4.3,4.3,-4.3,4.3,-.6,-.3),emis('under',(1,.45,.2),.0),(0,0,0))
    rock((0,0,-2.9),(5.0,4.9,2.3),stone(),6,.5); bk=['rook','knight','bishop','queen','king','bishop','knight','rook']; W=lambda c,r:(c-3.5,r-3.5,.01)
    for c in range(8):
        k=math.pi*.5
        if c!=3: piece(bk[c],'fire',W(c,0),k+math.pi if bk[c]=='knight' else 0)
        if c not in(3,4): piece('pawn','fire',W(c,1))
        piece(bk[c],'ice',W(c,7),k if bk[c]=='knight' else 0)
        if c not in(4,6): piece('pawn','ice',W(c,6))
    piece('queen','fire',W(3,2)); piece('pawn','fire',W(4,2)); piece('pawn','ice',W(4,4))
    for c in(0,1):
        for i in range(7): obj(shard(),M['ice'],(c-3.5+R.uniform(-.34,.34),.5+R.uniform(-.25,.25),0),(R.uniform(-.3,.3),R.uniform(-.3,.3),R.uniform(0,6)),R.uniform(.45,1))
    for r in(3,4):
        for i in range(3): fire((2.5+R.uniform(-.25,.25),r-3.5+R.uniform(-.2,.2),0),R.uniform(-.1,.25),.75)
        light((2.5,r-3.6,.5),(1,.35,.08),22,.2)
    HL=emis('hl',(1,.8,.3),5)
    for c,r in((3,2),(3,3),(3,4),(3,5),(2,4)):
        for bx in((-.47,.47,-.47,-.42),(-.47,.47,.42,.47),(-.47,-.42,-.42,.42),(.42,.47,-.42,.42)): obj(box(*bx,.005,.03),HL,(c-3.5,r-3.5,0))
        light((c-3.5,r-3.5,.12),(1,.75,.3),2.5,.2)
    for i in range(14): obj(shard(),SI,(R.choice((-1,1))*R.uniform(5.5,12),R.uniform(6,13),-7),(R.uniform(-.25,.25),R.uniform(-.25,.25),R.uniform(0,6)),R.uniform(7,10.5))
    for i in range(20): obj(shard(5),SR,(R.choice((-1,1))*R.uniform(6.2,10),R.uniform(-2,4),-6),(R.uniform(-.25,.25),R.uniform(-.25,.25),R.uniform(0,6)),R.uniform(4.5,6.6))
    key((-2,-9,8),(0,-1,0),(1,.88,.8),900,5); key((6,9,7),(0,3,0),(.35,.65,1),1500,4); key((-8,2,6),(0,0,0),(1,.45,.2),500,3)
    embers(70,((-9,9),(5.5,9),(0,5)),EM,.009); embers(70,((-9,9),(5.5,9),(0,5)),SN,.006); camera((1.7,-13.6,8.7),(1.7,-.2,.1),38)
sc.render.engine='CYCLES'; F=MODE=='match'; q=bpy.context.preferences; bpy.ops.preferences.addon_enable(module='cycles'); q=q.addons['cycles'].preferences; q.compute_device_type='OPTIX'; q.get_devices()
for d in q.devices: d.use=d.type=='OPTIX'
cy=sc.cycles; cy.device='GPU'; cy.samples=SPP; cy.use_denoising=True; cy.denoiser='OPENIMAGEDENOISE'; cy.max_bounces=7 if F else 14; cy.transmission_bounces=6 if F else 12; cy.transparent_max_bounces=12; cy.use_adaptive_sampling=True; cy.adaptive_threshold=.03 if F else .015; cy.volume_bounces=0;
for k,v in(('volume_biased',True),('volume_step_rate',3 if F else 1.5),('volume_preview_step_rate',3),('volume_max_steps',48 if F else 128)):
    try: setattr(cy,k,v)
    except Exception as e: print('vol',k,e)
cy.sample_clamp_indirect=8; cy.caustics_refractive=False; cy.caustics_reflective=False
sc.render.resolution_x=RW; sc.render.resolution_y=round(RW*9/16); sc.view_settings.view_transform='AgX'; 
try: sc.view_settings.look='AgX - Punchy'
except Exception as e: print('look',e)
sc.render.filepath=OUT; bpy.ops.render.render(write_still=True); print('DONE',MODE)
