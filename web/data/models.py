import bpy, bmesh, json, os, sys, math, numpy as np
from mathutils import Vector
root=os.getcwd().replace(os.sep,'/'); V=root+'/Game/Assets/Resources/Vehicles/'; RD=root+'/Game/Assets/Resources/Riders/'; O=root+'/Builds/web3/out/'
M=json.load(open(root+'/Builds/web3/mats.json')); what=sys.argv[sys.argv.index('--')+1:]
lin=lambda c:c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True)
def load(f): old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); bpy.context.view_layer.update(); return [o for o in bpy.data.objects if o not in old]
def base(n): return n.split('.')[0]
def dress(small=1):
    for m in bpy.data.materials:
        d=M.get(base(m.name)); 
        if not d: print('NOMAT',m.name); continue
        m.use_nodes=True; t=m.node_tree; t.nodes.clear(); p=t.nodes.new('ShaderNodeBsdfPrincipled'); o=t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(p.outputs[0],o.inputs[0])
        c=[lin(x) for x in d['c'][:3]]; p.inputs['Base Color'].default_value=(*c,1); p.inputs['Metallic'].default_value=d['m'] or 0; p.inputs['Roughness'].default_value=max(.06,1-(d['s'] or 0))
        def img(path,plain):
            i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(path,check_existing=True)
            if plain: i.image.colorspace_settings.name='Non-Color'
            return i
        if d['tex']: t.links.new(img(d['tex'],0).outputs[0],p.inputs['Base Color'])
        if d['nor']: n=t.nodes.new('ShaderNodeNormalMap'); t.links.new(img(d['nor'],1).outputs[0],n.inputs[1]); t.links.new(n.outputs[0],p.inputs['Normal'])
        if base(m.name)=='ybr':
            s=t.nodes.new('ShaderNodeSeparateColor'); t.links.new(img(root+'/Builds/web3/ybr_mr.png',1).outputs[0],s.inputs[0]); t.links.new(s.outputs[1],p.inputs['Roughness']); t.links.new(s.outputs[2],p.inputs['Metallic'])
        if base(m.name)=='plate': t.nodes.clear(); p=t.nodes.new('ShaderNodeBsdfPrincipled'); o=t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(p.outputs[0],o.inputs[0]); p.inputs['Base Color'].default_value=(.75,.72,.62,1); p.inputs['Roughness'].default_value=.5
        if base(m.name) in('glass','visor','tint'): p.inputs['Alpha'].default_value=.55 if base(m.name)!='visor' else .8; m.surface_render_method='BLENDED'
        if base(m.name) in('lamp','lamp_red','lamp_amber'): p.inputs['Emission Color'].default_value=(*c,1); p.inputs['Emission Strength'].default_value=.6
def save(name,objs):
    for o in bpy.data.objects: o.select_set(o in objs)
    bpy.ops.export_scene.gltf(filepath=O+name+'.glb',export_format='GLB',use_selection=True,export_yup=True,export_apply=(name!='rider'),export_animations=False,export_skins=False,export_morph=(name=='rider'),export_tangents=False,export_cameras=False,export_lights=False,export_attributes=False,export_morph_normal=False,export_morph_tangent=False,export_vertex_color='ACTIVE' if name.startswith('t_') else 'NONE',export_all_vertex_colors=False)
    print('SAVED',name,os.path.getsize(O+name+'.glb'),sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in objs if o.type=='MESH'))
def pieces(meshes,most):
    out=[]; piv={}
    for o in meshes:
        tag=base(o.name); piv[tag]=[round(x,4) for x in o.matrix_world.translation]
        bm=bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bm.faces.ensure_lookup_table(); seen=set(); groups=[]
        for f in bm.faces:
            if f.index in seen: continue
            st,g=[f],[]; seen.add(f.index)
            while st:
                a=st.pop(); g.append(a.index)
                for e in a.edges:
                    for b in e.link_faces:
                        if b.index not in seen: seen.add(b.index); st.append(b)
            groups.append(g)
        cen=[sum((bm.faces[i].calc_center_median() for i in g),Vector())/len(g) for g in groups]; area=[sum(bm.faces[i].calc_area() for i in g) for g in groups]
        k=1 if tag.startswith('Wheel') else most if not tag.startswith(('Steer','Mirror')) else max(4,most//3)
        big=sorted(range(len(groups)),key=lambda i:-area[i])[:k]; home={i:[] for i in big}
        for i in range(len(groups)): home[min(big,key=lambda b:(cen[b]-cen[i]).length)].extend(groups[i])
        for n,(b,fs) in enumerate(home.items()):
            keep=set(fs); c=bm.copy(); c.faces.ensure_lookup_table(); bmesh.ops.delete(c,geom=[f for f in c.faces if f.index not in keep],context='FACES'); mid=Vector(piv[tag]) if tag.startswith('Wheel') else cen[b]; bmesh.ops.translate(c,verts=c.verts,vec=-mid)
            m=bpy.data.meshes.new('p'); c.to_mesh(m); c.free(); [m.materials.append(x) for x in o.data.materials]
            q=bpy.data.objects.new('%s-%d'%(tag,n),m); bpy.context.scene.collection.objects.link(q); q.location=mid; out.append(q)
        bm.free()
    print('PIVOT',json.dumps(piv),'pieces',len(out)); return out
def bake(o):
    me=o.data; n=len(me.loops); col=np.ones((n,4),np.float32); uv=np.zeros(n*2,np.float32)
    if me.uv_layers: me.uv_layers[0].data.foreach_get('uv',uv)
    uv=uv.reshape(-1,2); mi=np.zeros(len(me.polygons),int); me.polygons.foreach_get('material_index',mi); lt=np.zeros(len(me.polygons),int); me.polygons.foreach_get('loop_total',lt); li=np.repeat(mi,lt)
    for k,m in enumerate(me.materials):
        d=M.get(base(m.name)) if m else None; w=li==k
        if not d or not w.any(): continue
        nm=base(m.name); c=[lin(x) for x in d['c'][:3]]
        if nm=='paint': c=[1,1,1]
        col[w,:3]=c; col[w,3]=1
        if d['tex'] and nm!='plate':
            i=bpy.data.images.load(d['tex'],check_existing=True); W,H=i.size; px=np.empty(W*H*4,np.float32); i.pixels.foreach_get(px); px=px.reshape(H,W,4); u=(uv[w,0]%1*W).astype(int)%W; v=(uv[w,1]%1*H).astype(int)%H; r=max(1,W//256); s=px[v//r*r+r//2 if r<2 else np.clip(v,0,H-1),np.clip(u,0,W-1),:3]; col[w,:3]=np.where(s<=.04045,s/12.92,((s+.055)/1.055)**2.4)
        if nm in('lamp','lamp_amber'): col[w]=(1,.93,.75,.0) if nm=='lamp' else (1,.45,.05,1)
        if nm=='lamp_red': col[w]=(1,.03,.02,.0)
        if nm in('glass','tint','interior'): col[w,:3]=(.015,.018,.022)
    return col
def low(name,files,target):
    fresh(); ob=[]
    for f in files: ob+=load(f)
    ob=[o for o in ob if o.type=='MESH' and not o.name.startswith('Mirror')]
    for o in ob:
        o.shape_key_clear() if o.data.shape_keys else None; me=o.data; c=bake(o); me.transform(o.matrix_world); o.parent=None; o.matrix_world.identity()
        for a in list(me.color_attributes): me.color_attributes.remove(a)
        a=me.color_attributes.new('Col','FLOAT_COLOR','CORNER'); a.data.foreach_set('color',c.reshape(-1)); me.color_attributes.active_color=a
    bpy.ops.object.select_all(action='DESELECT')
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active=ob[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=name; me=o.data
    bm=bmesh.new(); bm.from_mesh(me); es=[e for e in bm.edges if len({f.material_index for f in e.link_faces})>1]; bmesh.ops.split_edges(bm,edges=es); bm.to_mesh(me); bm.free()
    m=bpy.data.materials.new('t'); me.materials.clear(); me.materials.append(m)
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    t=sum(len(p.vertices)-2 for p in me.polygons); d=o.modifiers.new('d','DECIMATE'); d.ratio=min(1,target/t); bpy.ops.object.modifier_apply(modifier='d')
    save('t_'+name,[o])
for w in what:
    if w=='bike':
        fresh(); ob=[o for o in load(V+'motorcycle_b.fbx') if o.type=='MESH']; dress(); save('bike',pieces(ob,20))
    if w=='auto':
        fresh(); ob=[o for o in load(V+'auto.fbx') if o.type=='MESH']; dress(); save('auto',pieces(ob,26))
    if w=='rider':
        pass
        fresh(); ob=[o for o in load(RD+'motorcycle_b_0.fbx') if o.type=='MESH']; dress()
        for o in ob:
            for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
        save('rider',ob)
    if w=='traffic':
        low('auto',[V+'auto.fbx',RD+'auto_0.fbx'],4200); low('cng',[V+'auto_cng.fbx'],3200); low('bus',[V+'bus_blue.fbx'],3400)
    if w=='traffic2':
        low('sedan',[V+'sedan.fbx'],2800); low('hatch',[V+'hatchback_b.fbx'],2800); low('truck',[V+'truck.fbx'],3400); low('scooter',[V+'scooter_b.fbx',RD+'scooter_1.fbx'],4200)
    if w=='keys':
        fresh(); ob=[o for o in load(RD+'motorcycle_b_0.fbx') if o.type=='MESH']
        for o in ob: print('KEYS',o.name,[k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else None)
