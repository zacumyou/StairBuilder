using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
namespace StairBuilder {
public partial class StairSystem {
 Vector3? curveGuidePoint;int selectedCurveHandle=-1,selectedCurveSegment=-1;
 bool curvePlacement;bool? nextCurveOverride;
 bool NextCurve=>nextCurveOverride??(Draft!=null?Draft.LastSegmentCurved:curvePlacement);
 bool NewCurveSegment=>Draft!=null&&(Draft.Id==0||pendingAddedPoint!=null);int curveHandle=-1,curveSegment=-1;Stair curveBefore;float curvePreviewAt;
 int SelectedCurveSegment=>Draft==null?-1:Mathf.Clamp(ActivePoint,0,Draft.Points.Count-2);
 internal string CurveEditingState {
  get{
   int i=SelectedCurveSegment;bool selected=i>=0&&Draft.Points[i].Curved;
   var handles=new List<object>();
   if(selected&&MovingPoint<0&&!GroupPlacement&&!GizmoHeld&&Camera.main!=null){var c=CurveSpan.From(Draft,i);foreach(int h in new[]{0,1}){var p=Camera.main.WorldToViewportPoint(h==0?c.B:c.C);if(p.z>0)handles.Add(new{i=h,x=p.x*100,y=(1-p.y)*100});}}
   string error=null;if(preview!=null)foreach(var c in preview.Curves)if(c.Error!=null){error=c.Error;break;}
   return JsonConvert.SerializeObject(new{selectedHandle=selectedCurveHandle,hasCurves=Draft!=null&&Draft.HasCurves,nextEnabled=NextCurve,newSegment=NewCurveSegment,enabled=Draft==null?curvePlacement:selected,segment=i+1,allowed=NewCurveSegment||Draft!=null&&Draft.HasCurves,handles,preparing=preview!=null&&!preview.NativeReady,error});
  }
 }
 bool CurveEditingCommand(string command){
  if(command=="cancel"&&curveGuidePoint.HasValue&&MovingPoint>=0){curveGuidePoint=null;Status="curveGuidePoint";return true;}
  if(curveHandle>=0){if(command=="cancel"){Draft.Points=curveBefore.Points.ConvertAll(p=>p.Copy());curveHandle=curveSegment=-1;curveBefore=null;Rebuild();return true;}return true;}
  if(command=="curveNext:0"||command=="curveNext:1"){if(Draft!=null&&MovingPoint<0&&!GroupPlacement&&!GizmoHeld)nextCurveOverride=command.EndsWith("1",StringComparison.Ordinal);return true;}
  if(command=="curveToggle"){
   if(Draft==null){curvePlacement=!curvePlacement;return true;}
   if(GroupPlacement||GizmoHeld||DraggingWidth||!NewCurveSegment&&!Draft.HasCurves){Status="curveNewOnly";return true;}
   int i=SelectedCurveSegment;var p=Draft.Points[i];
   RecordEdit();curveGuidePoint=null;p.Curved=!p.Curved;curvePlacement=p.Curved;
   if(p.Curved){Draft.Solid=false;p.HandleOut=(Draft.Point(i+1)-Draft.Point(i))/3;p.HandleIn=-p.HandleOut;p.HandleOut.y=p.HandleIn.y=0;}
   Rebuild();return true;
  }
  if(command=="curveReset"){
   if(Draft!=null&&MovingPoint<0&&!GroupPlacement&&!GizmoHeld){int i=SelectedCurveSegment;var p=Draft.Points[i];if(p.Curved){RecordEdit();p.HandleOut=(Draft.Point(i+1)-Draft.Point(i))/3;p.HandleIn=-p.HandleOut;p.VerticalOut=p.VerticalIn=0;Rebuild();}}return true;
  }
  if(command.StartsWith("curveHandle:",StringComparison.Ordinal)){
   if(Draft!=null&&MovingPoint<0&&!GroupPlacement&&!GizmoHeld&&!DraggingWidth&&int.TryParse(command.Substring(12),out int h)&&h>=0&&h<=1&&Draft.Points[SelectedCurveSegment].Curved){RecordEdit();curveBefore=Draft.Copy();curveSegment=SelectedCurveSegment;curveHandle=h;selectedCurveHandle=h;selectedCurveSegment=curveSegment;}return true;
  }
  return false;
 }
 internal bool CurveHandleInput(){
  if(curveHandle<0||Draft==null)return false;var mouse=Mouse.current;var camera=Camera.main;
  if(mouse==null||camera==null)return true;
  if(mouse.rightButton.wasPressedThisFrame||Mod.Options.GetAction("Cancel").WasPressedThisFrame()){CurveEditingCommand("cancel");return true;}
  if(Mod.Options.GetAction("Raise").WasPressedThisFrame())AdjustCurveHandle(1);if(Mod.Options.GetAction("Lower").WasPressedThisFrame())AdjustCurveHandle(-1);
  if(!mouse.leftButton.isPressed){curveHandle=curveSegment=-1;curveBefore=null;Rebuild();RecordEdit();return true;}
  var pos=mouse.position.ReadValue();var ray=camera.ScreenPointToRay(new Vector3(pos.x,pos.y,0));
  var selectedCurve=CurveSpan.From(Draft,curveSegment);var plane=new Plane(Vector3.up,curveHandle==0?selectedCurve.B:selectedCurve.C);
  if(plane.Raycast(ray,out float distance)&&distance>0&&distance<10000){var p=ray.GetPoint(distance);var point=Draft.Points[curveSegment];var delta=p-Draft.Point(curveHandle==0?curveSegment:curveSegment+1);delta.y=0;if(curveHandle==0)point.HandleOut=delta;else point.HandleIn=delta;
   if(point.VerticalOut==0&&point.VerticalIn==0&&Mathf.Abs(Draft.Point(curveSegment).y-Draft.Point(curveSegment+1).y)<.001f&&UnityEngine.Time.unscaledTime>=curvePreviewAt){curvePreviewAt=UnityEngine.Time.unscaledTime+.1f;Rebuild();}}
  return true;
 }
 internal bool AdjustCurveHandle(float direction){
  if(Draft==null||GroupPlacement||GizmoHeld||MovingPoint>=0||selectedCurveHandle<0||selectedCurveSegment!=SelectedCurveSegment||!Draft.Points[selectedCurveSegment].Curved)return false;
  RecordEdit();var p=Draft.Points[selectedCurveSegment];float delta=direction*Mod.Options.EffectiveHeightStep;if(selectedCurveHandle==0)p.VerticalOut=Mathf.Clamp(p.VerticalOut+delta,-30,30);else p.VerticalIn=Mathf.Clamp(p.VerticalIn+delta,-30,30);if(curveHandle<0){Rebuild();RecordEdit();}return true;
 }
 void DrawCurveHandles(){
  if(Draft==null||GroupPlacement||GizmoHeld)return;
  if(MovingPoint>=0){if(MovingPoint>0&&curveGuidePoint.HasValue){var guideOverlay=World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>();var guideBuffer=guideOverlay.GetBuffer(out var dependency);dependency.Complete();var guideColor=new Color(1,.75f,.25f,.9f);guideBuffer.DrawCircle(guideColor,curveGuidePoint.Value,.2f);guideBuffer.DrawDashedLine(guideColor,new Colossal.Mathematics.Line3.Segment(Draft.Point(MovingPoint-1),curveGuidePoint.Value),.04f,.4f,.2f);guideBuffer.DrawDashedLine(guideColor,new Colossal.Mathematics.Line3.Segment(curveGuidePoint.Value,Draft.Point(MovingPoint)),.04f,.4f,.2f);guideOverlay.AddBufferWriter(default);}return;}int i=SelectedCurveSegment;if(!Draft.Points[i].Curved)return;
  var c=CurveSpan.From(Draft,i);var overlay=World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>();var b=overlay.GetBuffer(out var deps);deps.Complete();
  var color=new Color(1,.75f,.25f,.9f);b.DrawDashedLine(color,new Colossal.Mathematics.Line3.Segment(c.A,c.B),.04f,.4f,.2f);b.DrawDashedLine(color,new Colossal.Mathematics.Line3.Segment(c.D,c.C),.04f,.4f,.2f);overlay.AddBufferWriter(default);
 }
}
}
