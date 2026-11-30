using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.IO.AssetDatabase;
using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
namespace StairBuilder {
// Display-only temporary native lanes. No pedestrian/pathfinding components or city ownership.
internal sealed class NativeCurvePrototype {
 readonly EntityManager em;readonly PrefabSystem prefabs;
 NetLaneGeometryPrefab lane;Entity instance;float registeredAt;bool dirty,failed;
 internal string Detail="";
 readonly List<PrefabBase> pendingPrefabs=new List<PrefabBase>();
 internal bool Active;internal int Placed;internal int Drag=-1;internal string State="curvePlaceA";
 internal Bezier4x3 Curve;internal bool Valid=>Placed==2&&BezierPrototypeShape.Valid(Curve);
 internal NativeCurvePrototype(EntityManager em,PrefabSystem prefabs){this.em=em;this.prefabs=prefabs;}
 internal void Start(){Clear();Active=true;failed=false;Detail="";State="curvePlaceA";Mod.Log.Info("Bezier prototype started");}
 internal void Clear(){
  if(instance!=Entity.Null&&em.Exists(instance)&&!em.HasComponent<Deleted>(instance))em.AddComponent<Deleted>(instance);
  instance=Entity.Null;Active=false;Placed=0;Drag=-1;dirty=false;
 }
 internal void Place(Vector3 ground){
  if(Placed==0){Curve.a=(float3)ground+new float3(0,4,0);Placed=1;State="curvePlaceB";return;}
  var d=(float3)ground;d.y=Curve.a.y;
  var c=new Bezier4x3(Curve.a,math.lerp(Curve.a,d,1f/3),math.lerp(Curve.a,d,2f/3),d);
  if(!BezierPrototypeShape.Valid(c)){if(!failed)State="curveInvalid";return;}
  Curve=c;Placed=2;State="curvePreparing";dirty=true;registeredAt=Time.unscaledTime;Mod.Log.Info("Bezier prototype endpoints accepted; native setup pending");
 }
 internal void Straight(){if(Placed!=2)return;Curve.b=math.lerp(Curve.a,Curve.d,1f/3);Curve.c=math.lerp(Curve.a,Curve.d,2f/3);dirty=true;State=failed?"curveError":instance==Entity.Null?"curvePreparing":"curveReady";}
 internal void Height(float delta){if(Placed!=2||!math.isfinite(delta))return;var v=new float3(0,delta,0);Curve.a+=v;Curve.b+=v;Curve.c+=v;Curve.d+=v;dirty=true;}
 internal float3 Point(int index)=>index==0?Curve.a:index==1?Curve.d:index==2?Curve.b:Curve.c;
 internal void Move(int index,float3 p){
  if(Placed!=2||index<0||index>3||!math.all(math.isfinite(p)))return;
  p.y=Curve.a.y;var next=Curve;
  if(index==0){next.b+=p-next.a;next.a=p;}else if(index==1){next.c+=p-next.d;next.d=p;}else if(index==2)next.b=p;else next.c=p;
  if(!BezierPrototypeShape.Valid(next)){if(!failed)State="curveInvalid";return;}
  Curve=next;dirty=true;State=failed?"curveError":instance==Entity.Null?"curvePreparing":"curveReady";
 }
 // Register before the native prefab initializers, never during ToolUpdate:
 // end-of-frame cleanup can otherwise strip Created before those systems see it.
 internal void PreparePrefabs(){
  if(!Active||Placed!=2||failed||lane!=null)return;
  try{
   Detail="register";Mod.Log.Info("Bezier prototype registering in PrefabUpdate");
   Register();pendingPrefabs.Clear();registeredAt=Time.unscaledTime;Detail="prefab";
  }catch(Exception e){
   failed=true;State="curveError";Detail=e.GetType().Name+": "+e.Message;
   foreach(var p in pendingPrefabs)prefabs.RemovePrefab(p);pendingPrefabs.Clear();
   Mod.Log.Error(e,"Bezier prototype prefab registration failed");
  }
 }
 internal void Tick(){
  if(!Active||Placed!=2||failed)return;
  try{
   if(lane==null){Detail="prefab queue";if(Time.unscaledTime-registeredAt>15)throw new InvalidOperationException("Native curve prefab registration phase did not run");return;}
   if(!prefabs.TryGetEntity(lane,out var prefab)||!em.Exists(prefab)||em.HasComponent<Created>(prefab)||!em.HasBuffer<SubMesh>(prefab)||em.GetBuffer<SubMesh>(prefab,true).Length==0){
    if(Time.unscaledTime-registeredAt>15)throw new InvalidOperationException("Native curve prefab initialization timed out: entity="+em.Exists(prefab)+", created="+(em.Exists(prefab)&&em.HasComponent<Created>(prefab))+", submeshes="+(em.Exists(prefab)&&em.HasBuffer<SubMesh>(prefab)?em.GetBuffer<SubMesh>(prefab,true).Length:-1));return;
   }
   if(instance!=Entity.Null&&(!em.Exists(instance)||em.HasComponent<Deleted>(instance)))throw new InvalidOperationException("Native prototype lane removed externally; close and restart the prototype");
   if(instance==Entity.Null){
    instance=em.CreateEntity(ComponentType.ReadWrite<Game.Net.Lane>(),ComponentType.ReadWrite<Game.Net.SecondaryLane>(),ComponentType.ReadWrite<Game.Net.Curve>(),ComponentType.ReadWrite<Game.Net.Elevation>(),ComponentType.ReadWrite<Game.Prefabs.PrefabRef>(),ComponentType.ReadWrite<Game.Net.LaneGeometry>(),ComponentType.ReadWrite<Game.Rendering.CullingInfo>(),ComponentType.ReadWrite<Game.Rendering.MeshBatch>(),ComponentType.ReadWrite<Game.Common.Created>(),ComponentType.ReadWrite<Game.Common.Updated>(),ComponentType.ReadWrite<Game.Tools.Temp>());
    // Finite Net.Elevation selects CurveParams.y=0: preserve curve Y instead of terrain projection.
    em.SetComponentData(instance,new Game.Net.Elevation(new float2(0)));
    em.SetComponentData(instance,new PrefabRef(prefab));dirty=true;
    Mod.Log.Info("Bezier prototype: native temporary lane created; no pathfinding or save data");
   }
   if(dirty){em.SetComponentData(instance,new Game.Net.Curve{m_Bezier=Curve,m_Length=MathUtils.Length(Curve)});if(!em.HasComponent<Updated>(instance))em.AddComponent<Updated>(instance);dirty=false;Detail="native lane";State=failed?"curveError":instance==Entity.Null?"curvePreparing":"curveReady";}
  }catch(Exception e){failed=true;Detail=e.GetType().Name+": "+e.Message;State="curveError";if(instance!=Entity.Null&&em.Exists(instance)&&!em.HasComponent<Deleted>(instance))em.AddComponent<Deleted>(instance);instance=Entity.Null;Mod.Log.Error(e,"Bezier prototype native render setup failed");}
 }
 SurfaceAsset FindCurvedSurface(){
  using(var q=em.CreateEntityQuery(ComponentType.ReadOnly<PrefabData>()))using(var entities=q.ToEntityArray(Allocator.Temp)){
   foreach(var e in entities){
    if(!prefabs.TryGetPrefab<NetLaneGeometryPrefab>(e,out var p)||p==null||p.m_Meshes==null)continue;
    foreach(var info in p.m_Meshes){if(info?.m_Mesh==null)continue;
     foreach(var surface in info.m_Mesh.surfaceAssets){if(surface==null)continue;
      var template=surface.GetTemplateMaterial();if(template==null)continue;string name=template.name;
      if(name.IndexOf("Curved",StringComparison.OrdinalIgnoreCase)<0||name.IndexOf("Decal",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Cutout",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Transparent",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Overlay",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Hashed",StringComparison.OrdinalIgnoreCase)>=0)continue;
      Mod.Log.Info("Bezier prototype native material template="+name+" source="+p.name);return surface;
     }
    }
   }
  }throw new InvalidOperationException("Opaque native Curved surface template unavailable");
 }
 SurfaceAsset Surface(SurfaceAsset source,string part,Color color){
  string name="StairBuilderBezier0939_"+part;
  if(AssetDatabase.user.TryGetAsset(SearchFilter<SurfaceAsset>.ByCondition(x=>x.name==name),out var cached)){cached.LoadHeader();return cached;}
  var result=AssetDatabase.user.AddAsset<SurfaceAsset>(AssetDataPath.Create("StairBuilderPrototype",name));
  source.LoadProperties(false);
  try{result.CopyFrom(source);}finally{source.UnloadProperties();}
  result.UpdateColors(new Dictionary<string,Color>{{"_BaseColor",color}});
  result.UpdateFloats(new Dictionary<string,float>{{"_Metallic",part=="Rail"?.65f:0},{"_Smoothness",part=="Rail"?.35f:.25f}});
  if(!result.Save(0,true,false,false))throw new InvalidOperationException("Could not save prototype surface");result.LoadHeader();return result;
 }
 void Register(){
  var source=FindCurvedSurface();var deck=Surface(source,"Deck",new Color(.36f,.38f,.36f));var rail=Surface(source,"Rail",new Color(.42f,.44f,.45f));
  RenderPrefab Make(string part,int lod,SurfaceAsset surface){
   string name="StairBuilderBezier0939_"+part+"LOD"+lod;var mesh=Mesh(part=="Rail",32>>lod);
   if(!AssetDatabase.user.TryGetAsset(SearchFilter<GeometryAsset>.ByCondition(x=>x.name==name),out var geometry)){
    geometry=AssetDatabase.user.AddAsset<GeometryAsset,UnityEngine.Mesh[]>(AssetDataPath.Create("StairBuilderPrototype",name),new[]{mesh});geometry.Save(true);
   }
   var render=PrefabBase.Create<RenderPrefab>(name);render.geometryAsset=geometry;render.surfaceAssets=new[]{surface};
   render.bounds=new Bounds3((float3)mesh.bounds.min,(float3)mesh.bounds.max);render.vertexCount=mesh.vertexCount;render.indexCount=mesh.triangles.Length;render.meshCount=1;render.surfaceArea=part=="Rail"?40:36;
   var curve=render.AddComponent<CurveProperties>();curve.m_GeometryTiling=true;curve.m_TilingCount=1;curve.m_StraightTiling=false;
   // The geometry database owns newly registered meshes. Cached entries do not use this staging mesh.
   if(geometry.ObtainMeshes(true)[0]!=mesh)UnityEngine.Object.Destroy(mesh);geometry.ReleaseMeshes();
   return render;
  }
  RenderPrefab Part(string part,SurfaceAsset surface){var main=Make(part,0,surface);var one=Make(part,1,surface);var two=Make(part,2,surface);main.AddComponent<LodProperties>().m_LodMeshes=new[]{one,two};foreach(var r in new[]{two,one,main}){if(!prefabs.AddPrefab(r))throw new InvalidOperationException("Curve render prefab registration failed: "+r.name);pendingPrefabs.Add(r);}return main;}
  var floor=Part("Deck",deck);var sides=Part("Rail",rail);
  var result=PrefabBase.Create<NetLaneGeometryPrefab>("StairBuilderBezier0939");result.m_Meshes=new[]{new NetLaneMeshInfo{m_Mesh=floor},new NetLaneMeshInfo{m_Mesh=sides}};
  if(!prefabs.AddPrefab(result))throw new InvalidOperationException("Curve lane prefab registration failed");lane=result;
 }
 // Straight 8m source modules. Only the GAME's Curved shader deforms these vertices.
 static UnityEngine.Mesh Mesh(bool rail,int divisions){
  var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
  void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int n=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z),new Vector2(d.x,d.z)});indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
  void Box(float x0,float x1,float y0,float y1,float z0,float z1){
   Face(new Vector3(x0,y1,z0),new Vector3(x0,y1,z1),new Vector3(x1,y1,z1),new Vector3(x1,y1,z0));
   Face(new Vector3(x0,y0,z0),new Vector3(x1,y0,z0),new Vector3(x1,y0,z1),new Vector3(x0,y0,z1));
   Face(new Vector3(x0,y0,z0),new Vector3(x0,y0,z1),new Vector3(x0,y1,z1),new Vector3(x0,y1,z0));
   Face(new Vector3(x1,y0,z0),new Vector3(x1,y1,z0),new Vector3(x1,y1,z1),new Vector3(x1,y0,z1));
   Face(new Vector3(x0,y0,z0),new Vector3(x0,y1,z0),new Vector3(x1,y1,z0),new Vector3(x1,y0,z0));
   Face(new Vector3(x0,y0,z1),new Vector3(x1,y0,z1),new Vector3(x1,y1,z1),new Vector3(x0,y1,z1));
  }
  for(int i=0;i<divisions;i++){float a=-4+8f*i/divisions,b=-4+8f*(i+1)/divisions;
   if(!rail)Box(-1,1,-.24f,0,a,b);
   else foreach(float side in new[]{-.94f,.94f}){Box(side-.035f,side+.035f,1.14f,1.22f,a,b);Box(side-.025f,side+.025f,.25f,.31f,a,b);Box(side-.025f,side+.025f,.68f,.74f,a,b);}
  }
  if(rail)for(int i=0;i<8;i++)foreach(float side in new[]{-.94f,.94f}){float z=-4+i;Box(side-.04f,side+.04f,0,1.18f,z,z+.08f);}
  var mesh=new UnityEngine.Mesh{name="BezierPrototype"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
 }
}
}
