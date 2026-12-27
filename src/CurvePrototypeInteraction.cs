using System;
using Colossal.Mathematics;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
namespace StairBuilder {
public partial class StairSystem {
 NativeCurvePrototype curvePrototype;Bezier4x3 curveDragOriginal;
 internal bool CurvePrototypeActive=>curvePrototype?.Active==true;
 internal string CurvePrototypeState {
  get{
   if(!CurvePrototypeActive)return "";
   var points=new System.Collections.Generic.List<object>();
   if(Camera.main!=null)for(int i=0;i<(curvePrototype.Placed==2?4:curvePrototype.Placed);i++){
    var p=Camera.main.WorldToViewportPoint((Vector3)curvePrototype.Point(i));if(p.z>0)points.Add(new{i,x=p.x*100,y=(1-p.y)*100});
   }
   return JsonConvert.SerializeObject(new{state=curvePrototype.State,detail=curvePrototype.Detail,placed=curvePrototype.Placed,drag=curvePrototype.Drag,points});
  }
 }
 bool CurvePrototypeCommand(string value){
  if(value=="curveStart"){
   // A prototype never silently discards an existing draft.
   if(Draft!=null||GizmoHeld||DraggingWidth)return true;
   Cancel();Activate();curvePrototype=curvePrototype??new NativeCurvePrototype(EntityManager,World.GetOrCreateSystemManaged<Game.Prefabs.PrefabSystem>());curvePrototype.Start();return true;
  }
  if(!CurvePrototypeActive)return false;
  if(value=="curveExit"){curvePrototype.Clear();return true;}
  if(value=="cancel"){if(curvePrototype.Drag>=0){curvePrototype.Curve=curveDragOriginal;curvePrototype.Move(0,curveDragOriginal.a);curvePrototype.Drag=-1;}else curvePrototype.Clear();return true;}
  if(value=="curveStraight"){curvePrototype.Drag=-1;curvePrototype.Straight();return true;}
  if(value=="curveUp"||value=="curveDown"){curvePrototype.Drag=-1;curvePrototype.Height(value=="curveUp"?.5f:-.5f);return true;}
  if(value.StartsWith("curveDrag:",StringComparison.Ordinal)&&int.TryParse(value.Substring(10),out int index)&&index>=0&&index<4&&curvePrototype.Placed==2){curveDragOriginal=curvePrototype.Curve;curvePrototype.Drag=index;return true;}
  return true; // Ordinary stair commands cannot affect the independent prototype.
 }
 internal void CurvePrototypeCursor(Ray ray,bool click,bool held,bool world,Vector3? ground){
  if(!CurvePrototypeActive)return;
  if(curvePrototype.Drag>=0){
   if(!held){curvePrototype.Drag=-1;return;}
   var plane=new Plane(Vector3.up,new Vector3(0,curvePrototype.Curve.a.y,0));
   if(plane.Raycast(ray,out float distance)&&distance>0&&distance<10000)curvePrototype.Move(curvePrototype.Drag,(Unity.Mathematics.float3)ray.GetPoint(distance));
  }else if(world&&click&&ground.HasValue&&curvePrototype.Placed<2)curvePrototype.Place(ground.Value);
 }
 internal void HideCurvesFromSave()=>renderer?.HideCurvesFromSave();
 internal void RestoreCurvesAfterSave()=>renderer?.RestoreCurvesAfterSave();
 internal void PrepareCurvePrefabs(){curvePrototype?.PreparePrefabs();renderer?.PrepareCurves();}
 internal void TickCurvePrototype()=>curvePrototype?.Tick();
 internal void DrawCurvePrototype(){
  if(!CurvePrototypeActive||curvePrototype.Placed==0)return;
  var overlay=World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>();var b=overlay.GetBuffer(out var dep);dep.Complete();
  var c=curvePrototype.Curve;var color=new Color(.3f,.9f,1f,.9f);
  if(curvePrototype.Placed==1)b.DrawCircle(color,(Vector3)c.a,.3f);
  else{
   b.DrawDashedLine(color,new Line3.Segment(c.a,c.b),.04f,.35f,.2f);b.DrawDashedLine(color,new Line3.Segment(c.d,c.c),.04f,.35f,.2f);
   for(int i=0;i<4;i++)b.DrawCircle(i<2?color:new Color(1f,.75f,.25f,1),(Vector3)curvePrototype.Point(i),.25f);
   // Guide sampling only: native render lanes retain the single original B챕zier.
   for(int i=0;i<48;i++){var a=BezierPrototypeShape.Position(c,i/48f);var d=BezierPrototypeShape.Position(c,(i+1)/48f);b.DrawLine(color,new Line3.Segment(a,d),.025f,true);}
  }overlay.AddBufferWriter(default);
 }
}
}
