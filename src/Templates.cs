using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 TemplateLibrary library;TemplateLibrary Library=>library??(library=new TemplateLibrary(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"Low","Colossal Order","Cities Skylines II","ModsData","StairBuilder","templates.json")));
 internal string TemplatesJson=>Library.Json();
 internal float TemplateDraftLength{get{float length=0;if(Draft!=null)for(int i=1;i<Draft.Points.Count;i++){var d=Draft.Point(i)-Draft.Point(i-1);d.y=0;length+=d.magnitude;}return length;}}
 internal bool GroupPlacement=>groupSource!=null;Stair groupSource;Vector3 groupAnchor;float groupAngle,groupLift;bool groupMove,selectCopyAfterPlacement;float groupMoveHeight;
 Vector3 groupPivot,groupCursorOffset;
 bool rotationPressed,rebaseCursor;
 CopyRotationGesture rotationGesture;
 internal static Vector3 CopyPivot(Stair stair){
  var bounds=new Bounds(stair.A,Vector3.zero);
  for(int i=1;i<stair.Points.Count;i++){
   bounds.Encapsulate(stair.Point(i));
   if(!stair.Points[i-1].Curved)continue;
   var curve=CurveSpan.From(stair,i-1);
   for(int k=1;k<32;k++)bounds.Encapsulate(curve.At(k/32f));
  }
  return bounds.center;
 }
 internal bool FollowRotationCursor=>GroupPlacement&&!groupMove;
 internal bool HasRotationInput(bool overWorld){
  var mouse=UnityEngine.InputSystem.Mouse.current;
  return mouse!=null&&(GroupPlacement||GizmoHeld)&&(rotationPressed||overWorld&&mouse.rightButton.wasPressedThisFrame);
 }
 internal void CopyRotationInput(Vector3? cursor,int wheelSteps){
  var mouse=UnityEngine.InputSystem.Mouse.current;
  var screen=mouse.position.ReadValue();
  if(!rotationPressed){
   rotationPressed=true;
   rotationGesture.Begin(screen,GroupPlacement?groupAngle:gizmoAngle);
  }
  if(GroupPlacement){
   if(wheelSteps!=0)rotationGesture.Nudge(wheelSteps);
   if(rotationGesture.Sample(screen,cursor,FollowRotationCursor,ref groupAnchor,ref groupAngle))PositionGroup();
  }else{
   var position=gizmoPosition;
   if(rotationGesture.Sample(screen,cursor,false,ref position,ref gizmoAngle)){
    PositionGizmo(position);
   }
  }
  if(!mouse.rightButton.isPressed){
   rotationPressed=false;
   if(rotationGesture.Dragged){if(GroupPlacement)rebaseCursor=groupMove;else Rebuild();}
   else if(GroupPlacement)Enqueue("cancel");
  }
 }
 void FinishPendingCopy(){
  int placedId=CommitPendingCopy();if(placedId==0)return;
  Open=false;World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>().activeTool=World.GetOrCreateSystemManaged<Game.Tools.DefaultToolSystem>();DetailId=placedId;
 }
 internal Stair GuideDesign=>GroupPlacement?groupSource:GizmoHeld&&rotationPressed?gizmoSource:Draft;
 Matrix4x4 RigidGuideTransform(){
  var rotation=Quaternion.Euler(0,GroupPlacement?groupAngle:gizmoAngle,0);
  var offset=GroupPlacement?groupAnchor+groupPivot-rotation*groupPivot+Vector3.up*groupLift:gizmoPosition-rotation*gizmoOrigin;
  return Matrix4x4.TRS(offset,rotation,Vector3.one);
 }
 internal bool CanStoreTemplate=>Draft!=null&&HaveA&&HaveB&&MovingPoint<0&&!DraggingWidth&&!GizmoHeld&&Draft.Solve(out _,out _,out _,out _);
 void LibraryCommand(string json){
  try{var cmd=JObject.Parse(json);string action=(string)cmd["action"],id=(string)cmd["id"],name=(string)cmd["name"];
   if(action=="load"){
    // Resolve the template before committing; invalid entries must leave the draft intact.
    var source=Library.Find(id).Create();
    if(Draft!=null&&(HaveA||Draft.Id>0)){
     if(!CanCommit||MovingPoint>=0||GroupPlacement){Status="templateFinishDraft";return;}
     Commit();
     // Commit can decline (limit/path availability). Never discard that draft.
     if(Draft!=null)return;
    }
    StartGroup(source);return;
   }
   if(action=="save"){if(!CanStoreTemplate)return;Library.Save(Draft,name);Status="templateSaved";PlayStairSound(2);}
   else if(action=="overwrite"){if(!CanStoreTemplate)return;Library.Save(Draft,Library.Find(id).Name,id);Status="templateSaved";PlayStairSound(2);}
   else if(action=="rename"){Library.Rename(id,name);Status="templateRenamed";}
   else if(action=="delete"){Library.Delete(id);Status="templateDeleted";}
  }catch(ArgumentException e){Status=e.Message.StartsWith("template")?e.Message:"templateError";}catch(Exception e){Status="templateError";Mod.Log.Error(e,"Template operation failed; library preserved");}
 }
 void CopyDraft(){if(CanStoreTemplate)StartGroup(Draft,selectWhole:true);}
 void StartGroup(Stair source,bool move=false,bool selectWhole=false){
  var branches=selectWhole&&!move?CollectBranches(source):null;
  var relative=StairTemplate.From(source,"copy").Create();Cancel();Open=true;Activate();groupSource=relative;PlayStairSound(5);groupAngle=groupLift=0;groupAnchor=source.A;groupPivot=CopyPivot(relative);groupCursorOffset=Vector3.zero;rebaseCursor=false;
  copyBranches=branches;
  // A side flight starts at the deck. Keep it above the cursor's ground hit.
  if(branches!=null&&BranchPlan.Elevated(source.A,source.GroundA.y)){
   groupLift=source.OffsetA;groupAnchor.y=source.GroundA.y;
  }
  selectCopyAfterPlacement=selectWhole;groupMove=move;groupMoveHeight=source.A.y;
  Draft=relative.Copy();if(move)Draft.Id=source.Id;Width=Draft.Width;HaveA=true;HaveB=false;ActivePoint=0;MovingPoint=0;addObjects=addNetworks=!move;Status=move?"placeMove":"placeCopy";PositionGroup();
 }
 void PositionGroup(bool settle=false){
  if(!GroupPlacement||Draft==null)return;var rotation=Quaternion.Euler(0,groupAngle,0);var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
  float Ground(Vector3 p)=>Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(Unity.Mathematics.float3)p);
  PositionCopy(groupSource,Draft,groupAnchor,groupPivot,rotation,groupLift,Ground,settle);
  if(settle&&copyBranches!=null)foreach(var branch in copyBranches)
   PositionCopy(branch.Design,branch.Design,groupAnchor,groupPivot,rotation,groupLift,Ground,true);
 }
 void CursorGroup(Vector3 point,bool click){
  if(groupMove)point.y=groupMoveHeight;
  if(rebaseCursor){groupCursorOffset=groupAnchor-point;groupCursorOffset.y=0;rebaseCursor=false;}
  point+=groupCursorOffset;
  if(groupAnchor!=point||click){groupAnchor=point;PositionGroup(click);}if(click){
   bool whole=selectCopyAfterPlacement;selectCopyAfterPlacement=false;
   groupSource=null;groupMove=false;MovingPoint=-1;HaveB=true;Status="adjust";
   if(copyBranches!=null){
    pendingCopyDesign=Draft.Copy();BeginPreviewJob();return;
   }
   Rebuild();
   if(whole){
    pendingCopyDesign=Draft.Copy();return;
   }
   ResetAddedPointSnaps();if(Draft.Id>0&&visuals.TryGetValue(Draft.Id,out var original))original.Root.SetActive(false);PlayStairSound(1);
  }
 }
 internal void RotateGroup(float angle){if(GroupPlacement){groupAngle=(groupAngle+angle)%360;PositionGroup();}}
}
}
