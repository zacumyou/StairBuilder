using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Colossal.IO.AssetDatabase;
using Colossal.Mathematics;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
namespace StairBuilder {
internal sealed partial class StairRenderer {
 internal SurfaceAsset CurveSurface(Material m)=>nativeSurfaces[m];
 internal IEnumerable<int> CurveSourceSteps(Stair style,Stair profile,Action<Visual> complete,Action<int,List<MeshBatch.Part>> capture){
  var s=profile??new Stair{Width=style.Width,Style=style.Style,Railing=style.Railing,GroundB=new Vector3(0,0,8),AutoLandings=false};
  return BuildSteps(s,null,false,null,complete,capture);
 }

}
// Shared, straight style modules. Only the native lane renderer bends the visible mesh.
internal sealed class NativeCurveLibrary:IDisposable {
 internal sealed class Entry {internal string Key;internal Stair Style,Profile;internal float Length=8;internal int Users;internal NetLaneGeometryPrefab Prefab;internal string Error;internal float Requested;}
 readonly Dictionary<string,Entry> cache=new Dictionary<string,Entry>();readonly List<NativeStyledCurve> views=new List<NativeStyledCurve>();
 readonly StairRenderer renderer;readonly PrefabSystem prefabs;readonly EntityManager em;
 readonly Dictionary<int,int> templates=new Dictionary<int,int>();
 readonly List<PrefabBase> owned=new List<PrefabBase>();
 readonly List<Entity> hiddenFromSave=new List<Entity>();
 internal NativeCurveLibrary(StairRenderer renderer,PrefabSystem prefabs,EntityManager em){this.renderer=renderer;this.prefabs=prefabs;this.em=em;}
 internal void Attach(Visual owner,Stair s,CurveSpan span){
  string key=s.Style+"_"+s.EffectiveRailing+"_"+s.Width.ToString("R",CultureInfo.InvariantCulture)+"_"+s.DeckColor+"_"+s.RailColor+(span.Source==null?"":"_profile_"+span.SourceLength.ToString("R",CultureInfo.InvariantCulture)+"_"+(span.D.y-span.A.y).ToString("R",CultureInfo.InvariantCulture)+"_"+s.Ramp+"_"+s.AutoLandings+"_v"+(span.B.y-span.A.y).ToString("R",CultureInfo.InvariantCulture)+"_"+(span.C.y-span.A.y).ToString("R",CultureInfo.InvariantCulture));
  float wa=span.WidthA==0?s.Width:span.WidthA,wb=span.WidthB==0?wa:span.WidthB;
  if(span.Source?.Points[0].ForceRamp==true)key+="_forceRamp";
  if(wa!=s.Width||wb!=wa)key+="_width_"+wa.ToString("R",CultureInfo.InvariantCulture)+"_"+wb.ToString("R",CultureInfo.InvariantCulture);
  if(!cache.TryGetValue(key,out var entry)){entry=new Entry{Key=key,Style=s.Copy(),Profile=span.Source,Length=span.Source==null?8:span.SourceLength,Requested=Time.unscaledTime};entry.Style.Width=wa;cache.Add(key,entry);}
  entry.Users++;var view=new NativeStyledCurve(owner,span,entry,em,prefabs);views.Add(view);owner.Curves.Add(view);view.AddPicking(s.Width);view.Tick();
 }
 IEnumerator<int> preparation;Entry preparing;int preparingFirst;
 void EndPreparation(bool discard){preparation?.Dispose();preparation=null;if(discard)for(int i=owned.Count-1;i>=preparingFirst;i--){prefabs.RemovePrefab(owned[i]);owned.RemoveAt(i);}preparing=null;}
 internal void Prepare(){
  if(preparation!=null&&!views.Exists(v=>v.Needs(preparing)))EndPreparation(true);
  if(preparation==null){foreach(var entry in cache.Values)if(entry.Users>0&&entry.Prefab==null&&entry.Error==null&&views.Exists(v=>v.Needs(entry))){preparing=entry;preparingFirst=owned.Count;preparation=Register(entry).GetEnumerator();break;}}
  if(preparation==null)return;
  using(PerformanceLog.Begin("curve.prepareSlice")){
   var timer=System.Diagnostics.Stopwatch.StartNew();
   try{for(int i=0;i<8&&timer.Elapsed.TotalMilliseconds<2;i++){if(!preparation.MoveNext()){EndPreparation(false);break;}if(preparation.Current==1)break;}}
   catch(Exception e){preparing.Error=e.Message;EndPreparation(true);Mod.Log.Warn("Styled curve prefab preparation failed (handled): "+e);}
  }
 }
 internal void HideFromSave(){
  hiddenFromSave.Clear();
  foreach(var view in views)if(view.HasLiveEntity)hiddenFromSave.Add(view.Entity);
  foreach(var entity in hiddenFromSave)em.AddComponent<Deleted>(entity);
 }
 internal void RestoreAfterSave(){
  foreach(var entity in hiddenFromSave)if(em.Exists(entity))em.RemoveComponent<Deleted>(entity);
  hiddenFromSave.Clear();
 }
 internal void Tick(){for(int i=views.Count-1;i>=0;i--){if(views[i].Disposed){views.RemoveAt(i);continue;}views[i].Tick();}}
 int Template(Material source){
  bool transparent=source.renderQueue>=3000||(source.HasProperty("_SurfaceType")&&source.GetFloat("_SurfaceType")>.5f)||source.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");
  bool cutout=source.IsKeywordEnabled("_ALPHATEST_ON")||source.IsKeywordEnabled("_ALPHACLIP_ON")||(source.HasProperty("_AlphaCutoffEnable")&&source.GetFloat("_AlphaCutoffEnable")>.5f);
  int key=transparent?2:cutout?1:0;if(templates.TryGetValue(key,out var found))return found;
  string wanted=transparent?"CurvedTransparent":cutout?"CurvedCutout":"Curved";
  // The global library includes templates unused by any loaded NetLane prefab.
  foreach(var description in AssetDatabase.global.resources.materialLibrary.m_Materials){var material=description.m_Material;if(material!=null&&string.Equals(material.name,wanted,StringComparison.Ordinal)){templates[key]=description.m_Hash;return description.m_Hash;}}
  throw new InvalidOperationException("Native material template "+wanted+" unavailable for "+source.name);
 }
 SurfaceAsset Surface(Material material,bool rail,Entry entry,int index){
  var source=renderer.CurveSurface(material);var template=Template(material);
  string name="StairCurve0951_surface_"+entry.Style.Style+"_"+entry.Style.EffectiveRailing+"_"+entry.Style.DeckColor+"_"+entry.Style.RailColor+"_"+source.name+"_"+(rail?"rail":"deck");
  if(AssetDatabase.user.TryGetAsset(SearchFilter<SurfaceAsset>.ByCondition(x=>x.name==name),out var cached)){cached.LoadHeader();return cached;}
  var result=AssetDatabase.user.AddAsset<SurfaceAsset>(AssetDataPath.Create("StairBuilderCurves",name));
  source.LoadProperties(false);try{result.CopyFrom(source);result.SetMaterialHash(template);}finally{source.UnloadProperties();}
  int rgb=rail?entry.Style.RailColor:entry.Style.DeckColor;
  if(material.HasProperty("_BaseColor"))result.UpdateColors(new Dictionary<string,Color>{{"_BaseColor",rgb>=0&&!SurfaceColor.FixedSurface(material)?SurfaceColor.Tint(material,rgb):material.GetColor("_BaseColor")}});
  if(!result.Save(0,true,false,false))throw new InvalidOperationException("Could not save native curve material");result.LoadHeader();return result;
 }
 IEnumerable<int> Register(Entry entry){
  var parts=new List<MeshBatch.Part>[3];Visual source=null;var staging=new List<Mesh>();var stagedPrefabs=new List<PrefabBase>();
  try{
   foreach(var step in renderer.CurveSourceSteps(entry.Style,entry.Profile,v=>source=v,(lod,p)=>parts[lod]=p))yield return step;
   // Surface ordering is stable across all three authored LODs by module name and submesh.
   var groups=new Dictionary<string,List<Piece>>[3];
   for(int lod=0;lod<3;lod++){
    groups[lod]=new Dictionary<string,List<Piece>>();
    foreach(var part in parts[lod])for(int sub=0;sub<part.Mesh.subMeshCount;sub++){
     var m=part.Materials[sub];var surface=renderer.CurveSurface(m);string key=surface.name+"_"+(part.Rail?"rail":"deck");
     if(!groups[lod].TryGetValue(key,out var list)){list=new List<Piece>();groups[lod].Add(key,list);}list.Add(new Piece{Part=part,Sub=sub,Material=m});
    }
   }
   var meshes=new List<NetLaneMeshInfo>();int index=0;
   foreach(var group in groups[0]){
    var sample=group.Value[0];var surface=Surface(sample.Material,sample.Part.Rail,entry,index);yield return 0;var renders=new RenderPrefab[3];
    for(int lod=0;lod<3;lod++){
     string name="StairCurve0950_"+entry.Key+"_"+index+"_LOD"+lod;
     var input=groups[lod].TryGetValue(group.Key,out var list)?list:group.Value;
     Mesh mesh=null;foreach(var step in Combine(input,lod,entry.Length,value=>{mesh=value;staging.Add(value);}))yield return step;GeometryAsset geometry;
     if(!AssetDatabase.user.TryGetAsset(SearchFilter<GeometryAsset>.ByCondition(x=>x.name==name),out geometry)){geometry=AssetDatabase.user.AddAsset<GeometryAsset,Mesh[]>(AssetDataPath.Create("StairBuilderCurves",name),new[]{mesh});geometry.Save(true);}
     var render=PrefabBase.Create<RenderPrefab>(name);stagedPrefabs.Add(render);render.geometryAsset=geometry;render.surfaceAssets=new[]{surface};render.bounds=new Bounds3((float3)mesh.bounds.min,(float3)mesh.bounds.max);render.vertexCount=mesh.vertexCount;render.indexCount=mesh.triangles.Length;render.meshCount=1;render.surfaceArea=32;
     var curve=render.AddComponent<CurveProperties>();curve.m_GeometryTiling=entry.Profile==null;curve.m_TilingCount=1;curve.m_OverrideLength=entry.Length;
     if(geometry.ObtainMeshes(true)[0]!=mesh)UnityEngine.Object.Destroy(mesh);geometry.ReleaseMeshes();staging.Remove(mesh);renders[lod]=render;yield return 1;
    }
    renders[0].AddComponent<LodProperties>().m_LodMeshes=new[]{renders[1],renders[2]};foreach(var p in new[]{renders[2],renders[1],renders[0]}){if(!prefabs.AddPrefab(p))throw new InvalidOperationException("Curve render registration failed");owned.Add(p);stagedPrefabs.Remove(p);yield return 1;}
    meshes.Add(new NetLaneMeshInfo{m_Mesh=renders[0]});index++;
   }
   var lane=PrefabBase.Create<NetLaneGeometryPrefab>("StairCurve0950_"+entry.Key);lane.m_Meshes=meshes.ToArray();if(!prefabs.AddPrefab(lane))throw new InvalidOperationException("Curve lane registration failed");owned.Add(lane);entry.Prefab=lane;entry.Requested=Time.unscaledTime;
  }finally{foreach(var prefab in stagedPrefabs)UnityEngine.Object.Destroy(prefab);foreach(var mesh in staging)if(mesh!=null)UnityEngine.Object.Destroy(mesh);source?.Dispose();}
 }
 sealed class Piece {internal MeshBatch.Part Part;internal int Sub;internal Material Material;}
 struct Vertex {internal Vector3 P;internal Vector2 UV;internal static Vertex Mid(Vertex a,Vertex b)=>new Vertex{P=(a.P+b.P)*.5f,UV=(a.UV+b.UV)*.5f};}
 static IEnumerable<int> Combine(List<Piece> parts,int lod,float length,Action<Mesh> complete){
  var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();float spacing=lod==0?.6f:lod==1?1.2f:2.4f;
  void Triangle(Vertex a,Vertex b,Vertex c,int depth){
   float ab=Mathf.Abs(a.P.z-b.P.z),bc=Mathf.Abs(b.P.z-c.P.z),ca=Mathf.Abs(c.P.z-a.P.z);
   if(depth<12&&Mathf.Max(ab,Mathf.Max(bc,ca))>spacing){if(ab>=bc&&ab>=ca){var m=Vertex.Mid(a,b);Triangle(a,m,c,depth+1);Triangle(m,b,c,depth+1);}else if(bc>=ca){var m=Vertex.Mid(b,c);Triangle(a,b,m,depth+1);Triangle(a,m,c,depth+1);}else{var m=Vertex.Mid(c,a);Triangle(a,b,m,depth+1);Triangle(m,b,c,depth+1);}return;}
   int i=vertices.Count;vertices.Add(a.P);vertices.Add(b.P);vertices.Add(c.P);uv.Add(a.UV);uv.Add(b.UV);uv.Add(c.UV);triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
  }
  foreach(var piece in parts){var p=piece.Part;var matrix=Matrix4x4.TRS(p.Position-Vector3.forward*(length*.5f),p.Rotation,p.Scale);var v=p.Mesh.vertices;var u=p.Mesh.uv;var ii=p.Mesh.GetIndices(piece.Sub);
   Vertex At(int i)=>new Vertex{P=matrix.MultiplyPoint3x4(v[i]),UV=u.Length==v.Length?u[i]:Vector2.zero};
   for(int j=0;j<ii.Length;j+=3){Triangle(At(ii[j]),At(ii[j+1]),At(ii[j+2]),0);if(j%1536==0)yield return 0;}
   yield return 0;
  }
  var mesh=new Mesh{name="Styled curve source",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
  // All material groups share the full module's longitudinal domain.
  var bounds=mesh.bounds;bounds.SetMinMax(new Vector3(bounds.min.x,bounds.min.y,-length*.5f),new Vector3(bounds.max.x,bounds.max.y,length*.5f));mesh.bounds=bounds;complete(mesh);yield return 0;
 }
 public void Dispose(){if(preparation!=null)EndPreparation(true);foreach(var v in views)v.Dispose();views.Clear();foreach(var p in owned)prefabs.RemovePrefab(p);owned.Clear();cache.Clear();}
}
internal sealed class NativeStyledCurve:IDisposable {
 readonly Visual owner;readonly CurveSpan local;readonly NativeCurveLibrary.Entry entry;readonly EntityManager em;readonly PrefabSystem prefabs;
 Entity entity;bool hidden;Vector3 lastOrigin;Quaternion lastRotation;internal bool Disposed,Ready;internal string Error=>entry.Error;
 internal NativeStyledCurve(Visual owner,CurveSpan curve,NativeCurveLibrary.Entry entry,EntityManager em,PrefabSystem prefabs){this.owner=owner;this.entry=entry;this.em=em;this.prefabs=prefabs;local=new CurveSpan{A=curve.A-owner.Origin,B=curve.B-owner.Origin,C=curve.C-owner.Origin,D=curve.D-owner.Origin,Profile=curve.Profile,Source=curve.Source,WidthA=curve.WidthA,WidthB=curve.WidthB,SourceLength=curve.SourceLength};}
 internal Entity Entity=>entity;
 internal bool HasLiveEntity=>entity!=Entity.Null&&em.Exists(entity)&&!em.HasComponent<Deleted>(entity);
 internal bool Needs(NativeCurveLibrary.Entry candidate)=>!Disposed&&ReferenceEquals(entry,candidate)&&owner.Root!=null&&owner.Root.activeSelf;
 internal void Tick(){
  if(Disposed||entry.Error!=null)return;
  try{
   if(entity!=Entity.Null&&(!em.Exists(entity)||em.HasComponent<Deleted>(entity))){entity=Entity.Null;Ready=false;hidden=false;return;}
   if(entity==Entity.Null){
    if(entry.Prefab==null)return;
    if(!prefabs.TryGetEntity(entry.Prefab,out var prefab)||!em.Exists(prefab)||em.HasComponent<Deleted>(prefab)||em.HasComponent<Created>(prefab)||!em.HasBuffer<SubMesh>(prefab)||em.GetBuffer<SubMesh>(prefab,true).Length==0){if(Time.unscaledTime-entry.Requested>30)throw new InvalidOperationException("Styled curve native initialization timed out");return;}
    entity=em.CreateEntity(ComponentType.ReadWrite<Game.Net.Lane>(),ComponentType.ReadWrite<Game.Net.SecondaryLane>(),ComponentType.ReadWrite<Game.Net.Curve>(),ComponentType.ReadWrite<Game.Net.Elevation>(),ComponentType.ReadWrite<PrefabRef>(),ComponentType.ReadWrite<Game.Net.LaneGeometry>(),ComponentType.ReadWrite<Game.Rendering.CullingInfo>(),ComponentType.ReadWrite<Game.Rendering.MeshBatch>(),ComponentType.ReadWrite<Created>(),ComponentType.ReadWrite<Updated>());
    em.SetComponentData(entity,new PrefabRef(prefab));em.SetComponentData(entity,new Game.Net.Elevation(new float2(0)));lastOrigin=new Vector3(float.NaN,0,0);
   }
   bool hide=owner.Root==null||!owner.Root.activeInHierarchy;
   if(hide!=em.HasComponent<Game.Tools.Hidden>(entity)){if(hide)em.AddComponent<Game.Tools.Hidden>(entity);else em.RemoveComponent<Game.Tools.Hidden>(entity);hidden=hide;if(!em.HasComponent<Updated>(entity))em.AddComponent<Updated>(entity);}
   if(lastOrigin!=owner.Origin||lastRotation!=owner.Rotation){Vector3 P(Vector3 v){if(entry.Profile!=null)v.y=local.A.y;return owner.Origin+owner.Rotation*v;}var c=new Bezier4x3(P(local.A),P(local.B),P(local.C),P(local.D));em.SetComponentData(entity,new Game.Net.Curve{m_Bezier=c,m_Length=entry.Profile==null?MathUtils.Length(c):entry.Length});if(!em.HasComponent<Updated>(entity))em.AddComponent<Updated>(entity);lastOrigin=owner.Origin;lastRotation=owner.Rotation;}
   Ready=true;
  }catch(Exception e){Ready=false;ReleaseEntity();entry.Error=e.Message;Mod.Log.Warn("Styled curve rendering failed (handled): "+e);}
 }
 internal void AddPicking(float width){
  int count=Math.Min(256,local.Samples);var v=new List<Vector3>();var ii=new List<int>();
  for(int i=0;i<=count;i++){float t=i/(float)count;var p=local.SurfaceAt(t);var right=Vector3.Cross(Vector3.up,local.FlatDirection(t))*(local.WidthAt(t,width)*.5f);v.Add(p-right);v.Add(p+right);if(i>0){int k=i*2;ii.AddRange(new[]{k-2,k-1,k+1,k-2,k+1,k});}}
  var b=new Bounds(v[0],Vector3.zero);foreach(var p in v)b.Encapsulate(p);b.Expand(.02f);
  var geometry=new Visual.PickGeometry{Vertices=v.ToArray(),Indices=ii.ToArray(),Bounds=b};owner.PickChunks.Add(new Visual.PickChunk{Bounds=b,Inverse=Matrix4x4.identity,Geometry=geometry,Support=-1});owner.PickVertexCount+=v.Count;
  if(owner.PickChunks.Count==1)owner.InstanceBounds=b;else owner.InstanceBounds.Encapsulate(b);
 }
 // SerializerSystem.CreateQuery excludes Deleted. Keep the entity valid for
 // pending end-frame commands and let the game retire its render components.
 internal void ReleaseEntity(){
  if(HasLiveEntity)em.AddComponent<Deleted>(entity);
  entity=Entity.Null;Ready=false;hidden=false;
 }
 public void Dispose(){if(Disposed)return;ReleaseEntity();Disposed=true;entry.Users--;}
}
}
