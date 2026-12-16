using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace StairBuilder {
public partial class StairSystem {
 Vector3 landingCamera;Quaternion landingRotation;float nextLandingScan;
 FloatingHover landingHover;int aiLandingHover=-1,aiLandingDrag=-1;Stair aiLandingBefore,aiLandingCandidate;RoutePlan aiLandingGuide;Vector3 aiLandingAxis,aiLandingOrigin;Plane aiLandingPlane;float aiLandingDistance;
 object AiLandingControl {
  get {int i=aiLandingDrag>=0?aiLandingDrag:aiLandingHover;var s=aiLandingCandidate??Draft;
   if(!aiMode||!aiWall||AiLoading||!WallLandingEdit.Describe(s,i,out var center,out _,out _)||Camera.main==null)return null;
   var p=Camera.main.WorldToViewportPoint(center);return p.z>0?new{i,x=p.x*100,y=(1-p.y)*100,dragging=aiLandingDrag>=0}:null;
  }
 }
 internal void HoverAiLanding(Ray ray,Vector2 screen){
  if(!aiWall||!aiMode||!aiPicked||AiLoading||aiDrag>=0||aiLandingDrag>=0||!aiRouteValid){landingHover=default;aiLandingHover=-1;return;}
  float now=UnityEngine.Time.unscaledTime;
  if(now<nextLandingScan)return;
  nextLandingScan=now+.04f;
  var camera=Camera.main.transform;
  if(landingCamera!=camera.position||landingRotation!=camera.rotation){
   landingCamera=camera.position;landingRotation=camera.rotation;landingHover=default;aiLandingHover=-1;
  }
  float best=float.PositiveInfinity;int selected=-1;
  for(int i=1;i+2<Draft.Points.Count;i++){
   if(!WallLandingEdit.Describe(Draft,i,out var center,out var along,out var across))continue;
   var plane=new Plane(Vector3.up,center);if(!plane.Raycast(ray,out float d)||d<0||d>=best)continue;
   var delta=ray.GetPoint(d)-center;float span=(Draft.Point(i+1)-Draft.Point(i)).magnitude;
   if(Mathf.Abs(Vector3.Dot(delta,along))>Draft.Width*.5f+.2f||Mathf.Abs(Vector3.Dot(delta,across))>(span+Draft.Width)*.5f+.2f)continue;
   best=d;selected=i;
  }
  if(landingHover.Update(screen,now,Screen.height/1080f,selected>=0))aiLandingHover=selected;
  else if(!landingHover.Pinned)aiLandingHover=-1;
 }
 bool LandingCommand(string command){
  if(aiLandingDrag>=0){if(command=="cancel")FinishLanding(true);return true;}
  if(!command.StartsWith("aiLanding"))return false;
  var parts=command.Split(':');if(parts.Length<2||!int.TryParse(parts[1],out int index)||!aiWall||!aiMode||AiLoading||aiDrag>=0||!aiRouteValid)return true;
  if(command.StartsWith("aiLandingStep:")&&parts.Length==3&&int.TryParse(parts[2],out int sign)&&(sign==-1||sign==1)){
   if(WallLandingEdit.Resize(Draft,index,sign*.5f,out var changed))ApplyLanding(changed);else aiError="landingLimit";return true;
  }
  if(command.StartsWith("aiLandingDrag:")&&Camera.main!=null&&Mouse.current!=null&&WallLandingEdit.Describe(Draft,index,out var center,out var axis,out _)){
   var mouse=Mouse.current.position.ReadValue();var ray=Camera.main.ScreenPointToRay(new Vector3(mouse.x,mouse.y,0));var plane=new Plane(Vector3.up,center);
   if(!plane.Raycast(ray,out float d))return true;
   StopAiPreparation();HideAiPreview();aiLandingDrag=index;aiLandingBefore=Draft.Copy();aiLandingCandidate=Draft.Copy();aiLandingAxis=axis;aiLandingPlane=plane;aiLandingOrigin=ray.GetPoint(d);aiLandingDistance=0;
   RoutePlan.Build(Draft,out aiLandingGuide,out _);previewReady=false;if(preview!=null)preview.Root.SetActive(false);
  }return true;
 }
 void ApplyLanding(Stair changed){
  if(aiIndex<0||aiIndex>=aiProposals.Count)return;
  var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();foreach(var point in changed.Points){var p=point.Ground+Vector3.up*point.Offset;float ground=Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(Unity.Mathematics.float3)p);point.AtHeight(new Vector3(p.x,ground,p.z),p.y);}
  aiError="";aiProposals[aiIndex].Stair=changed;ApplyAutoBridge();Mod.Log.Info("AI.landing edited; endpoints preserved");
 }
 internal void CancelLanding(){if(aiLandingDrag>=0)FinishLanding(true);}
 void FinishLanding(bool cancel){
  if(aiLandingDrag<0)return;var edited=aiLandingCandidate;bool changed=!cancel&&Mathf.Abs(aiLandingDistance)>.001f;
  aiLandingDrag=-1;aiLandingBefore=aiLandingCandidate=null;aiLandingGuide=null;
  if(changed)ApplyLanding(edited);else ShowAiView();
 }
 internal bool AiLandingInput(){
  if(aiLandingDrag<0)return false;var m=Mouse.current;var camera=Camera.main;if(m==null||camera==null){FinishLanding(true);return true;}
  if(m.rightButton.wasPressedThisFrame||Mod.Options.GetAction("Cancel").WasPressedThisFrame()){FinishLanding(true);return true;}
  if(!m.leftButton.isPressed){FinishLanding(false);return true;}
  var p=m.position.ReadValue();var ray=camera.ScreenPointToRay(new Vector3(p.x,p.y,0));
  if(aiLandingPlane.Raycast(ray,out float distance)&&distance>0&&distance<10000){float delta=Mathf.Round(Vector3.Dot(ray.GetPoint(distance)-aiLandingOrigin,aiLandingAxis)*20)/20;
   if(Mathf.Abs(delta-aiLandingDistance)>.01f&&WallLandingEdit.Resize(aiLandingBefore,aiLandingDrag,delta,out var changed)){aiLandingDistance=delta;aiLandingCandidate=changed;RoutePlan.Build(changed,out aiLandingGuide,out _);}
  }return true;
 }
}
}
