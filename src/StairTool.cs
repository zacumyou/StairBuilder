using Game.Input;
using Game.Prefabs;
using Game.Tools;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;
namespace StairBuilder {
public partial class StairTool:ToolBaseSystem {
 InputBarrier copyZoom;
 float wheelRemainder;
 protected override void OnCreate(){
  base.OnCreate();
  copyZoom=InputManager.instance.FindAction("Camera","Zoom").CreateBarrier("Stair Builder copy rotation",InputManager.DeviceType.Mouse);
 }
 int CopyWheelSteps(bool active){
  copyZoom.blocked=active;
  if(!active){wheelRemainder=0;return 0;}
  float tick=1f;
  if(InputSystem.settings.scrollDeltaBehavior==InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange&&Application.platform==RuntimePlatform.WindowsPlayer)tick=120f;
  return CopyRotationGesture.WheelSteps(Mouse.current.scroll.ReadValue().y,tick,ref wheelRemainder);
 }
 public override string toolID=>"Stair Builder";
 public override PrefabBase GetPrefab()=>null;
 public override bool TrySetPrefab(PrefabBase prefab)=>false;
 public override void InitializeRaycast(){base.InitializeRaycast();m_ToolRaycastSystem.typeMask=Game.Common.TypeMask.Terrain;
  var s=World.GetOrCreateSystemManaged<StairSystem>();
  if(s.Draft!=null&&s.MovingPoint>=0){
   if(s.SnapObjects)m_ToolRaycastSystem.typeMask|=Game.Common.TypeMask.StaticObjects;
   if(s.SnapNetworks)m_ToolRaycastSystem.typeMask|=Game.Common.TypeMask.Net;
   m_ToolRaycastSystem.collisionMask=Game.Common.CollisionMask.OnGround|Game.Common.CollisionMask.Overground;
  }
 }
 protected override JobHandle OnUpdate(JobHandle deps){
  applyMode=ApplyMode.None;var s=World.GetOrCreateSystemManaged<StairSystem>();var input=InputManager.instance;
  bool enabled=!s.GizmoHeld&&s.Ready&&s.Open&&Application.isFocused&&!input.hasInputFieldFocus&&!input.overlayActive;
  foreach(var key in new[]{"Confirm","Cancel","Raise","Lower"})Mod.Options.GetAction(key).shouldBeEnabled=enabled;
  int wheelSteps=CopyWheelSteps(enabled&&s.FollowRotationCursor&&input.controlOverWorld&&Mouse.current!=null&&Keyboard.current?.shiftKey.isPressed==true&&!Mod.Options.GetAction("Cancel").WasPressedThisFrame());
  // The panel click starts an empty AI draft. No world input or overlay needs a job fence here.
  if(enabled && (s.Draft==null && !s.CurvePrototypeActive || (s.AiMode && !s.HaveA)||s.AppearancePanelIdle) && !input.controlOverWorld &&
     !Mod.Options.GetAction("Cancel").WasPressedThisFrame() &&
     !Mod.Options.GetAction("Confirm").WasPressedThisFrame() &&
     !Mod.Options.GetAction("Raise").WasPressedThisFrame() &&
     !Mod.Options.GetAction("Lower").WasPressedThisFrame()){
   if(s.AppearancePanelIdle)s.ClearWidthHover();
   return deps;
  }
  deps.Complete();

  if(s.Open&&Application.isFocused&&!input.hasInputFieldFocus&&!input.overlayActive&&!Mod.Options.GetAction("Cancel").WasPressedThisFrame()&&s.HasRotationInput(input.controlOverWorld)){
   Vector3? cursor=null;
   if(s.FollowRotationCursor&&input.controlOverWorld&&TryPlacementHit(s,out var rotationPoint,out _,out _))cursor=rotationPoint;
   s.CopyRotationInput(cursor,wheelSteps);
   s.DrawGuide();return default;
  }
  if(!enabled){s.CancelLanding();s.CancelAiDrag();s.AbortDrag();return default;}
  try{
   if(wheelSteps!=0)s.RotateGroup(wheelSteps);
   if(s.AiLandingInput())return default;
   if(s.AiDragInput())return default;
   if(s.CurveHandleInput())return default;
   if(s.CurvePrototypeActive){
    if(Mod.Options.GetAction("Cancel").WasPressedThisFrame()||(input.controlOverWorld&&Mouse.current?.rightButton.wasPressedThisFrame==true)){s.Enqueue("cancel");return default;}
    if(Mouse.current!=null&&Camera.main!=null){var pos=Mouse.current.position.ReadValue();var ray=Camera.main.ScreenPointToRay(new Vector3(pos.x,pos.y,0));Vector3? ground=null;
     if(GetRaycastResult(out Unity.Entities.Entity entity,out Game.Common.RaycastHit hit))ground=(Vector3)hit.m_HitPosition;
     s.CurvePrototypeCursor(ray,Mouse.current.leftButton.wasPressedThisFrame,Mouse.current.leftButton.isPressed,input.controlOverWorld,ground);
    }return default;
   }
   if(Mod.Options.GetAction("Cancel").WasPressedThisFrame()||(input.controlOverWorld&&Mouse.current?.rightButton.wasPressedThisFrame==true)){if(!s.EndWidthDrag(true))s.Enqueue("cancel");return default;}
   if(!s.DraggingWidth&&Mod.Options.GetAction("Raise").WasPressedThisFrame()){if(!s.AdjustCurveHandle(1))s.Adjust(1);}
   if(!s.DraggingWidth&&Mod.Options.GetAction("Lower").WasPressedThisFrame()){if(!s.AdjustCurveHandle(-1))s.Adjust(-1);}
   if(!s.DraggingWidth&&Mod.Options.GetAction("Confirm").WasPressedThisFrame()){s.Enqueue("commit");return default;}
   if(Mouse.current==null)return default;
   if(s.DraggingWidth){if(Camera.main!=null){var mouse=Mouse.current.position.ReadValue();s.UpdateWidthDrag(Camera.main.ScreenPointToRay(new Vector3(mouse.x,mouse.y,0)),Mouse.current.leftButton.isPressed);}return default;}
   s.PollPointDrag(Mouse.current.position.ReadValue(),Mouse.current.leftButton.isPressed);
   if(!input.controlOverWorld){s.ClearWidthHover();if(s.DraggingPoint&&!Mouse.current.leftButton.isPressed)s.AbortDrag();return default;}
   bool click=Mouse.current.leftButton.wasPressedThisFrame;
   if(s.MovingPoint>=0){if(TryPlacementHit(s,out var point,out var normal,out var surface)){
    if(click)s.ObserveAiSurface(normal);
    s.Cursor(point,s.DraggingPoint?Mouse.current.leftButton.wasReleasedThisFrame:click,surface);
   }else if(s.DraggingPoint&&Mouse.current.leftButton.wasReleasedThisFrame)s.AbortDrag();}
   else if(s.AiMode&&Camera.main!=null){var p=Mouse.current.position.ReadValue();s.HoverAiLanding(Camera.main.ScreenPointToRay(new Vector3(p.x,p.y,0)),p);}
   else if(!s.AiMode&&Camera.main!=null){var p=Mouse.current.position.ReadValue();var ray=Camera.main.ScreenPointToRay(new Vector3(p.x,p.y,0));s.Hover(ray,p,click);if(click){if(s.BeginWidthDrag(ray))return default;s.Pick(ray);if(s.HoverPoint>=0)s.ArmPointDrag(s.HoverPoint);}}
  }catch(System.Exception e){s.Status=e is ImportedAssetException?"assets":"error";Mod.Log.Error(e,"Stair tool failed");}
  finally{if(s.CurvePrototypeActive)s.TickCurvePrototype();s.DrawGuide();}
  return default;
 }
 bool TryPlacementHit(StairSystem s,out Vector3 point,out Vector3 normal,out bool surface){
  point=normal=default;surface=false;
  if(!GetRaycastResult(out Unity.Entities.Entity entity,out Game.Common.RaycastHit hit))return false;
  point=hit.m_HitPosition;normal=hit.m_HitDirection;
  surface=s.SnapObjects&&EntityManager.HasComponent<Game.Objects.Transform>(entity);
  if(!surface&&s.SnapNetworks)surface=RoadEdge(ref point);
  return true;
 }
 protected override void OnStopRunning(){CopyWheelSteps(false);foreach(var key in new[]{"Confirm","Cancel","Raise","Lower"})Mod.Options.GetAction(key).shouldBeEnabled=false;World.GetOrCreateSystemManaged<StairSystem>().ToolStopped();base.OnStopRunning();}
 protected override void OnDestroy(){copyZoom?.Dispose();base.OnDestroy();}
}
}
