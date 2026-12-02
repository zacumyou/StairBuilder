using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StairBuilder {
 // One mesh and one draw material for the active AI draft. No imported parts or picking data.
 internal sealed class AiRoutePreview : IDisposable {
  readonly GameObject root = new GameObject("Stair Builder route preview");
  readonly Mesh mesh = new Mesh { name = "AI route" };
  readonly List<Vector3> vertices = new List<Vector3>();
  readonly List<int> triangles = new List<int>();
  RoutePlan shown;
  Vector3 origin;

  internal AiRoutePreview(){
   try {
    var renderer=root.AddComponent<MeshRenderer>();
    renderer.sharedMaterial=GraphicsSettings.currentRenderPipeline.defaultMaterial;
    var tint=new MaterialPropertyBlock();
    tint.SetColor("_BaseColor",new Color(.42f,.76f,.85f));
    renderer.SetPropertyBlock(tint);
    renderer.shadowCastingMode=ShadowCastingMode.Off;
    renderer.receiveShadows=false;
    root.AddComponent<MeshFilter>().sharedMesh=mesh;
   } catch { Dispose();throw; }
  }
  internal void Visible(bool visible)=>root.SetActive(visible);
  internal void Show(RoutePlan route,Stair stair){
   if(shown!=route){
    vertices.Clear();triangles.Clear();origin=route.Waypoints[0];
    root.transform.position=origin;
    foreach(var run in route.Runs){
     var right=Vector3.Cross(Vector3.up,run.B-run.A).normalized*.5f;
     Vector3 Side(float t)=>right*run.WidthAt(t,stair.Width);
     int count=Math.Max(1,run.Steps);
     for(int i=0;i<count;i++){
      var a=Vector3.Lerp(run.A,run.B,(float)i/count);
      var b=Vector3.Lerp(run.A,run.B,(float)(i+1)/count);
      if(!run.Ramp)a.y=b.y;
      Slab(a,b,Side((float)i/count),Side((float)(i+1)/count),.16f+(run.Ramp?0:run.Rise));
     }
     if(stair.EffectiveRailing!=0){Rail(run.A-Side(0),run.B-Side(1));Rail(run.A+Side(0),run.B+Side(1));}
    }
    foreach(var pad in route.Pads){
     var half=pad.Forward*(pad.Length*.5f);
     var side=Vector3.Cross(Vector3.up,pad.Forward)*(pad.Width*.5f);
     var a=pad.Center-half;var b=pad.Center+half;
     var delta=Vector3.Cross(Vector3.up,pad.Forward)*(pad.WidthDelta*.25f);
     var startSide=side-delta;var endSide=side+delta;Slab(a,b,startSide,endSide,.16f);
     if(stair.EffectiveRailing==0)continue;
     void Edge(Vector3 p,Vector3 q,Vector3 outward){
      if(!pad.IsOpening((p+q)*.5f,outward,pad.PassageWidth))Rail(p,q);
     }
     Edge(a-startSide,b-endSide,-side.normalized);Edge(a+startSide,b+endSide,side.normalized);
     Edge(a-startSide,a+startSide,-pad.Forward);Edge(b-endSide,b+endSide,pad.Forward);
    }
    mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
    shown=route;
   }
   Visible(true);
  }
  void Rail(Vector3 a,Vector3 b){
   var up=Vector3.up*1.05f;
   var side=Vector3.Cross(Vector3.up,b-a).normalized*.035f;Slab(a+up,b+up,side,side,.07f);
  }
  void Slab(Vector3 a,Vector3 b,Vector3 side,Vector3 endSide,float depth){
   var l=a-side;var r=a+side;var s=b-endSide;var t=b+endSide;var down=Vector3.down*depth;
   Quad(l,s,t,r);Quad(r+down,t+down,s+down,l+down);
   Quad(l,l+down,s+down,s);Quad(r,t,t+down,r+down);
   Quad(l,r,r+down,l+down);Quad(s,s+down,t+down,t);
  }
  void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
   int i=vertices.Count;vertices.Add(a-origin);vertices.Add(b-origin);vertices.Add(c-origin);vertices.Add(d-origin);
   triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
  }
  public void Dispose(){root.SetActive(false);UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(mesh);}
 }
}
