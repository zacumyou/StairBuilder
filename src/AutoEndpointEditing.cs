using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Game.Rendering;
using Colossal.Mathematics;
namespace StairBuilder {
public partial class StairSystem {
 int aiDrag=-1;Vector3 aiDragA,aiDragB,aiDragOffset;Plane aiDragPlane;
 object[] AiEndpoints {
  get {if(!aiPicked||Camera.main==null)return new object[0];var result=new System.Collections.Generic.List<object>();for(int i=0;i<2;i++){var p=Camera.main.WorldToViewportPoint(i==0?aiStart:aiEnd);if(p.z>0)result.Add(new{i,x=p.x*100,y=(1-p.y)*100});}return result.ToArray();}
 }
 void BeginAiDrag(int index){
  if(!aiMode||!aiPicked||Draft==null||aiDrag>=0||index<0||index>1||Camera.main==null||Mouse.current==null)return;
  aiJob?.Dispose();aiJob=null;StopAiPreparation();HideAiPreview();aiDrag=index;aiDragA=aiStart;aiDragB=aiEnd;previewReady=false;
  if(preview!=null)preview.Root.SetActive(false);
  var point=index==0?aiStart:aiEnd;aiDragPlane=new Plane(aiWall?aiWallNormal:Vector3.up,point);aiDragOffset=Vector3.zero;
  var mouse=Mouse.current.position.ReadValue();var ray=Camera.main.ScreenPointToRay(new Vector3(mouse.x,mouse.y,0));if(aiDragPlane.Raycast(ray,out float distance))aiDragOffset=point-ray.GetPoint(distance);
 }
 internal void CancelAiDrag(){if(aiDrag>=0)EndAiDrag(true);}
 void EndAiDrag(bool cancel){
  if(aiDrag<0)return;aiDrag=-1;if(cancel){aiStart=aiDragA;aiEnd=aiDragB;}
  bool changed=(aiStart-aiDragA).sqrMagnitude>.0001f||(aiEnd-aiDragB).sqrMagnitude>.0001f;
  if(!changed&&aiRouteValid){ShowAiView();return;}
  GenerateAutoBridge(true);
 }
 internal bool AiDragInput(){
  if(aiDrag<0)return false;var mouse=Mouse.current;var camera=Camera.main;if(mouse==null||camera==null){EndAiDrag(true);return true;}
  if(mouse.rightButton.wasPressedThisFrame||Mod.Options.GetAction("Cancel").WasPressedThisFrame()){EndAiDrag(true);return true;}
  if(!mouse.leftButton.isPressed){EndAiDrag(false);return true;}
  var pos=mouse.position.ReadValue();var ray=camera.ScreenPointToRay(new Vector3(pos.x,pos.y,0));
  if(aiDragPlane.Raycast(ray,out float distance)&&distance>0&&distance<10000){var p=ray.GetPoint(distance)+aiDragOffset;if(Finite(p)){if(aiDrag==0)aiStart=p;else aiEnd=p;}}
  return true;
 }
 void DrawAiDragGuide(){
  var overlay=World.GetOrCreateSystemManaged<OverlayRenderSystem>();var b=overlay.GetBuffer(out var deps);deps.Complete();var delta=aiEnd-aiStart;var color=new Color(.45f,.85f,1,.9f);
  if(new Vector2(delta.x,delta.z).sqrMagnitude<.0001f)b.DrawCustomMesh(color,(aiStart+aiEnd)*.5f,Mathf.Abs(delta.y),.025f,OverlayRenderSystem.CustomMeshType.Cylinder);
  else {
   var half=Vector3.Cross(Vector3.up,delta).normalized*(Draft.Width*.5f);
   b.DrawLine(color,new Line3.Segment(aiStart-half,aiEnd-half),.05f,true);
   b.DrawLine(color,new Line3.Segment(aiStart+half,aiEnd+half),.05f,true);
   b.DrawLine(color,new Line3.Segment(aiStart-half,aiStart+half),.05f,true);
   b.DrawLine(color,new Line3.Segment(aiEnd-half,aiEnd+half),.05f,true);
  }
  overlay.AddBufferWriter(default);
 }
}
}
