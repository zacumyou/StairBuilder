using System;
using System.Collections.Generic;
using System.Globalization;
using Colossal.Serialization.Entities;
using Game;
using Game.Tools;
using Unity.Entities;
using UnityEngine;
namespace StairBuilder {
public partial class StairSystem:GameSystemBase,IDefaultSerializable {
 internal readonly List<Stair> Stairs=new List<Stair>();
 readonly Dictionary<int,Visual> visuals=new Dictionary<int,Visual>();readonly List<string> commands=new List<string>();
 readonly HashSet<int> missingPaths=new HashSet<int>();
 Stair previewDesign;int geometryRevision,previewRevision;internal int PreviewReuses;
 StairRenderer renderer;NativePaths paths;Visual preview;bool previewReady;int nextId=1;bool restore;float nextPreview,nextCheck;
 internal Stair Draft;internal bool Open,Ready,HaveA,HaveB;internal int ActivePoint,MovingPoint=-1;internal float Width=2;internal string Status="select",Connection="";internal float PendingOffset;float? placementHeight;int heightReference;float requestedHeight;
 internal float WorldHeight=>Draft==null?0:Draft.Point(ActivePoint).y;
 internal float GroundHeight=>Draft==null?0:Draft.Points[ActivePoint].Offset;
 internal bool AbsolutePlacement=>MovingPoint>=0&&placementHeight.HasValue;
 internal bool AbsoluteHeight=>AbsolutePlacement||(Draft!=null&&ActivePoint>0);
 internal float DisplayHeight=>Draft==null?0:AbsolutePlacement?placementHeight.Value:AbsoluteHeight?Draft.Point(ActivePoint).y:!HaveA?PendingOffset:Draft.Points[ActivePoint].Offset;
 readonly List<int> curvePathUpgrades=new List<int>();
 internal bool CanCommit=>aiMode ? AiCanRequest : DetailedCanCommit;
 static float copiedPointWidth,copiedPointOffset;
 internal bool HasPointSettings=>copiedPointWidth>0;
 internal bool CanEditSegments=>Draft!=null&&HaveA&&HaveB&&!AiMode&&!GroupPlacement&&!GizmoHeld&&!DraggingWidth&&MovingPoint<0&&curveHandle<0;
 bool DetailedCanCommit=>aiLandingDrag<0&&aiDrag<0&&!PreviewLoading&&!AiLoading&&(!aiMode||aiProposals.Count>0)&&!DraggingWidth&&MovingPoint<0&&curveHandle<0&&HaveA&&HaveB&&Draft!=null&&preview!=null&&previewReady&&preview.NativeReady&&Draft.Solve(out _,out _,out _,out _);
 // Placement modes use temporary snap choices without overwriting saved settings.
 bool newStairPlacement;
 bool? addObjects,addNetworks,addDirections,addAlignment,addRightAngle;
 internal bool SnapObjects=>addObjects??Mod.Options.SnapObjects;
 internal bool SnapNetworks=>addNetworks??Mod.Options.SnapNetworks;
 internal bool SnapDirections=>addDirections??Mod.Options.SnapDirections;
 internal bool SnapAlignment=>addAlignment??Mod.Options.SnapAlignment;
 void ResetAddedPointSnaps(){addObjects=addNetworks=addDirections=addAlignment=addRightAngle=null;}
 void ToggleSnap(ref bool? local,bool current,Action<bool> save){if(local.HasValue)local=!current;else{save(!current);Mod.Options.ApplyAndSave();}snapGuide=null;}
 PlacementSnap.Result snapGuide;
 bool appearanceView;
 internal bool AppearancePanelIdle=>appearanceView && Draft!=null && MovingPoint<0 && !DraggingPoint && !DraggingWidth && curveHandle<0 && aiDrag<0 && aiLandingDrag<0 && !CurvePrototypeActive;
 internal void DrawGuide(){
  if(aiLandingDrag>=0){StairGuide.DrawWidth(World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>(),aiLandingGuide,Draft.Width);return;}
  if(aiMode&&aiPicked&&(aiDrag>=0||AiLoading)){DrawAiDragGuide();return;}
  if(aiMode&&aiPicked)return;
  if(CurvePrototypeActive){DrawCurvePrototype();return;}
  if(GroupPlacement||(GizmoHeld&&rotationPressed)){
   var overlay=World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>();
   var transform=RigidGuideTransform();
   StairGuide.Draw(overlay,GuideDesign,false,null,transform);
   if(GroupPlacement&&copyBranches!=null)foreach(var branch in copyBranches)
    StairGuide.Draw(overlay,branch.Design,false,null,transform);
   return;
  }
  DrawCurveHandles();
  if(Ready&&Open&&DraggingWidth&&Draft!=null)StairGuide.DrawWidth(World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>(),widthDragPlan,Draft.Width);
  else if(Ready&&Open&&HaveA&&Draft!=null&&(!appearanceView||MovingPoint>=0))
   StairGuide.Draw(World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>(),Draft,preview!=null,null);
  if(Ready&&Open)DrawInteraction();
  if(Ready&&Open&&(MovingPoint>=2||(branchPlacement&&MovingPoint==1))&&Draft!=null&&Mod.Options.ShowSnapGuides&&snapGuide!=null)StairGuide.Snap(World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>(),snapGuide,Draft.Point(MovingPoint).y);
 }
 internal string Guide {
  get{
   var shown=GuideStair;if(!Open||shown==null||Camera.main==null)return "";
   var c=Camera.main;var values=new List<float>();
   for(int i=0;i<shown.Points.Count;i++){var p=c.WorldToViewportPoint(shown.Point(i));if(p.z<=0)return "";values.Add(p.x*100);values.Add((1-p.y)*100);}
   return string.Join(",",values.ToArray().ConvertInvariant());
  }
 }
 internal void Enqueue(string command){if(command!=null&&command.Length<4096&&commands.Count<32)commands.Add(command);}
 protected override void OnCreate(){base.OnCreate();paths=new NativePaths(EntityManager,World.GetOrCreateSystemManaged<Game.Prefabs.PrefabSystem>());}
 StairRenderer Renderer=>renderer??(renderer=new StairRenderer(World.GetOrCreateSystemManaged<Game.Prefabs.PrefabSystem>(),EntityManager));
 protected override void OnUpdate(){
 using(var perf=PerformanceLog.Begin("system.update",0,false)){try{
  PerformanceLog.Tick(Stairs.Count,visuals.Values,Stairs,preview!=null);
  if(!Ready){commands.Clear();return;}
  try{
   if(restore){
    restore=false;BeginVisualRestore();curvePathUpgrades.Clear();foreach(var saved in Stairs)if(saved.HasCurves)curvePathUpgrades.Add(saved.Id);
   }
   if(curvePathUpgrades.Count>0&&paths.Available){int id=curvePathUpgrades[0];curvePathUpgrades.RemoveAt(0);var saved=Stairs.Find(x=>x.Id==id);if(saved!=null)try{paths.UpgradeLegacyCurve(saved,Stairs);}catch(Exception e){Mod.Log.Error(e,"Curve walking consolidation failed; preserving old topology stair="+id);}}
   ObserveMoveIt();
   BenchmarkTick();
   StreamVisuals();
   renderer?.TickCurves();
   HandleDefaultSelection();
   ApplyGizmo();
   while(commands.Count>0){var command=commands[0];commands.RemoveAt(0);Command(command);}
   if(aiJob!=null||previewJob!=null){
    long deadline=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/500;
    TickAutoBridge(deadline);TickPreviewJob(deadline);
   }
   FinishPendingCopy();
   if(aiCommitRequested && !PreviewLoading){
    aiCommitRequested=false;
    if(AiRouteReady&&AiDetailMatches&&DetailedCanCommit)RequestAiCommit();
   }
   if(UnityEngine.Time.unscaledTime>=nextCheck){nextCheck=UnityEngine.Time.unscaledTime+1;
    using(PerformanceLog.Begin("maintenance.alive"))foreach(var s in Stairs){
     if(paths.Alive(s)){missingPaths.Remove(s.Id);continue;}
     if(missingPaths.Add(s.Id))Mod.Log.Warn("Stair path incomplete; preserving visual/design id="+s.Id+" "+paths.Describe(s));
    }
    Connection=Draft!=null&&Draft.Id>0?paths.Connection(Stairs.Find(x=>x.Id==Draft.Id)):Stairs.Count>0?paths.Connection(Stairs[Stairs.Count-1]):"";
   }
  }catch(Exception e){Status=e is WalkingTopologyException?"walkingShape":e is ImportedAssetException?"assets":"error";Mod.Log.Error(e,"Stair Builder command failed");}
 
 }catch{perf?.Fail();throw;}}
 }
 void Activate(){
  var tools=World.GetOrCreateSystemManaged<ToolSystem>();
  if(!(tools.activeTool is StairTool))tools.activeTool=World.GetOrCreateSystemManaged<StairTool>();
 }
 void Command(string value){
  if(value.StartsWith("panelPosition:",StringComparison.Ordinal)){
   var xy=value.Substring(14).Split(',');if(xy.Length==2&&float.TryParse(xy[0],NumberStyles.Float,CultureInfo.InvariantCulture,out var px)&&float.TryParse(xy[1],NumberStyles.Float,CultureInfo.InvariantCulture,out var py)&&Layout.Finite(px)&&Layout.Finite(py)){
    Mod.Options.PanelPosition=Mathf.Clamp01(px).ToString("R",CultureInfo.InvariantCulture)+","+Mathf.Clamp01(py).ToString("R",CultureInfo.InvariantCulture);Mod.Options.ApplyAndSave();
   }return;
  }
  if(pendingCopyDesign!=null&&value!="uiSound"&&!value.StartsWith("view:")&&!value.StartsWith("hoverPoint:")){
   if(copyBranches!=null){
    if(value!="cancel"&&value!="toggle"&&value!="new")return;
    Cancel();
   }else pendingCopyDesign=null;
  }
  if(value=="toggle"){Open=!Open;if(Open)Activate();else{Cancel();var t=World.GetOrCreateSystemManaged<ToolSystem>();if(t.activeTool is StairTool)t.activeTool=World.GetOrCreateSystemManaged<DefaultToolSystem>();}return;}
  if(value=="uiSound"){PlayStairSound(5);return;}
  if(value=="detailClose"){DetailId=0;return;}
  if(value=="detailCopy"||value.StartsWith("detailCopy:",StringComparison.Ordinal)){
   int id=DetailId;if(value!="detailCopy"&&!int.TryParse(value.Substring(11),out id))return;
   var source=Stairs.Find(x=>x.Id==id);if(!Open&&source!=null)StartGroup(source,selectWhole:true);return;
  }
  if(value=="detailMove"){var source=Stairs.Find(x=>x.Id==DetailId);if(source!=null)StartGroup(source,true);return;}
  if(value=="detailEdit"){int id=DetailId;DetailId=0;if(Stairs.Exists(s=>s.Id==id)){Open=true;Activate();SelectStair(id);}return;}
  if(value=="detailDelete"){int id=DetailId;DetailId=0;if(id>0&&Stairs.Exists(x=>x.Id==id)){RemoveStair(id);PlayStairSound(3);}return;}
  if(!Open)return;var parts=value.Split(':');
  if(AutoBridgeCommand(value))return;
  if(CurveEditingCommand(value))return;
  if(CurvePrototypeCommand(value))return;
  if(DraggingWidth){if(parts[0]=="cancel")EndWidthDrag(true);return;}
  if(value.StartsWith("library:",StringComparison.Ordinal)){if(!GizmoHeld&&!DraggingWidth)LibraryCommand(value.Substring(8));return;}
  if(GizmoHeld&&parts[0]!="commit"&&parts[0]!="cancel")return;
  switch(parts[0]){
   case "undo":UndoEdit();break;
   case "redo":RedoEdit();break;
   case "copy":CopyDraft();break;
   case "moveWhole":MoveWhole();break;
   case "rotateLeft":RotateGroup(-90);break;
   case "rotateRight":RotateGroup(90);break;
   case "view":{
    bool appearance=parts.Length==2&&parts[1]=="appearance";
    if(appearanceView!=appearance){appearanceView=appearance;if(AiRouteReady)ShowAiView();}
    break;
   }
   case "gizmoMove":BeginGizmo(true);break;
   case "gizmoCopy":BeginGizmo(false);break;
   case "new":Cancel();Activate();newStairPlacement=true;addObjects=Mod.Options.SnapObjects;addNetworks=Mod.Options.SnapNetworks;addDirections=Mod.Options.SnapDirections;addAlignment=Mod.Options.SnapAlignment;Draft=new Stair{Width=Width};Draft.Points[0].Curved=curvePlacement;HaveA=HaveB=false;ActivePoint=0;MovingPoint=0;PendingOffset=0;Status="start";break;
   case "cancel":if(Draft!=null)PlayStairSound(4);if(!CancelAddedPoint()&&!CancelPointMove())Cancel();break;
   case "snapAll":{bool snapEnabled=!(SnapObjects||SnapNetworks||SnapDirections||SnapAlignment||RightAngle);addObjects=addNetworks=addDirections=addAlignment=addRightAngle=snapEnabled;Mod.Options.SnapObjects=Mod.Options.SnapNetworks=Mod.Options.SnapDirections=Mod.Options.SnapAlignment=Mod.Options.RightAngle=Mod.Options.ShowSnapGuides=snapEnabled;Mod.Options.ApplyAndSave();snapGuide=null;}break;
   case "snapObjects":ToggleSnap(ref addObjects,SnapObjects,v=>Mod.Options.SnapObjects=v);break;
   case "snapNetworks":ToggleSnap(ref addNetworks,SnapNetworks,v=>Mod.Options.SnapNetworks=v);break;
   case "rightAngle":ToggleSnap(ref addRightAngle,RightAngle,v=>Mod.Options.RightAngle=v);snapGuide=null;break;
   case "snapDirections":ToggleSnap(ref addDirections,SnapDirections,v=>Mod.Options.SnapDirections=v);snapGuide=null;break;
   case "snapAlignment":ToggleSnap(ref addAlignment,SnapAlignment,v=>Mod.Options.SnapAlignment=v);snapGuide=null;break;
   case "showSnapGuides":Mod.Options.ShowSnapGuides=!Mod.Options.ShowSnapGuides;Mod.Options.ApplyAndSave();break;
   case "addSupport":AddSupport();break;
   case "uiSound":PlayStairSound(5);break;
   case "deleteSupport":DeleteSupport();break;
   case "restoreSupports":if(Draft!=null&&MovingPoint<0){Draft.SuppressedSupports.Clear();SelectedSupport=-1;Rebuild();}break;
   case "dragPoint":if(parts.Length==3&&int.TryParse(parts[1],out int dragId)&&int.TryParse(parts[2],out int dragIndex)){if(Draft==null)SelectStair(dragId);if(Draft?.Id==dragId)ArmPointDrag(dragIndex);}break;
   case "absoluteStep":case "relativeStep":
    if(Draft!=null&&parts.Length==2&&(parts[1]=="1"||parts[1]=="-1")){
     bool relative=parts[0]=="relativeStep";
     float next=(relative?GroundHeight:WorldHeight)+(parts[1]=="1"?1:-1)*Mod.Options.EffectiveHeightStep;
     if(Mathf.Abs(next)<=10000)SetCoordinateHeight(next,relative);
    }
    break;
   case "absoluteValue":case "relativeValue":if(parts.Length==2&&float.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float coordinate)&&Layout.Finite(coordinate)&&Mathf.Abs(coordinate)<=10000)SetCoordinateHeight(coordinate,parts[0]=="relativeValue");break;
   case "setHeight":if(parts.Length==2&&float.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float valueHeight)&&Layout.Finite(valueHeight)&&Mathf.Abs(valueHeight)<=10000)SetHeight(valueHeight);break;
   case "selectPoint":if(parts.Length==3&&MovingPoint<0&&int.TryParse(parts[1],out int sid)&&int.TryParse(parts[2],out int index)){if(Draft==null)SelectStair(sid);if(Draft!=null&&Draft.Id==sid)SelectPoint(index);}break;
   case "hoverPoint":if(parts.Length==2&&int.TryParse(parts[1],out int hp))HoverPoint=hp;break;
   case "addPoint":if(Draft!=null&&HaveA&&HaveB&&MovingPoint<0&&Draft.Points.Count<32){RecordEdit();pendingAddedPoint=Draft.Copy();newStairPlacement=false;beforePointMove=null;anchorPointMove=false;pointMoveOffset=Vector3.zero;DraggingPoint=false;dragCandidate=-1;SelectedSupport=-1;Draft.AutoLandings=true;curveGuidePoint=null;selectedCurveHandle=selectedCurveSegment=-1;Draft.AppendPoint(NextCurve);ActivePoint=MovingPoint=Draft.Points.Count-1;HaveB=false;surfaceOffset=0;heightReference=1;requestedHeight=Draft.Point(ActivePoint).y;placementHeight=requestedHeight;snapGuide=null;PlayStairSound(5);Rebuild();}break;
   case "undoPoint":if(Draft!=null&&Draft.Points.Count>2&&MovingPoint<0){Draft.SuppressedSupports.RemoveWhere(key=>SupportPlan.RemovedWithLastPoint(key,Draft.Points.Count-1));SelectedSupport=-1;Draft.AddedSupports.RemoveAll(v=>v>=Draft.Points.Count-2);Draft.RemoveLastPoint();ActivePoint=Draft.Points.Count-1;MovingPoint=-1;HaveB=true;Rebuild();PlayStairSound(3);}break;
   case "commit":if(aiMode)RequestAiCommit();else Commit();break;
   case "point":if(Draft!=null&&int.TryParse(parts[1],out var p)&&p>=0&&p<Draft.Points.Count)SelectPoint(p);break;
   case "move":BeginPointMove(ActivePoint);break;
   case "branch":BeginBranch();break;
   case "addExit":BeginDeckBranch();break;
   case "level":if(Draft!=null&&HaveA&&HaveB&&MovingPoint<0&&ActivePoint>0){Draft.LevelPoint(ActivePoint);Rebuild();}break;
   case "heightStep":
    if(parts.Length==2&&float.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float step))Mod.Options.SetHeightStep(step);
    return;
   case "heightStepChange":
    if(parts.Length==2&&(parts[1]=="1"||parts[1]=="-1"))Mod.Options.SetHeightStep(Mod.Options.NextHeightStep(parts[1]=="1"));
    return;
   case "solid":if(Draft!=null&&!Draft.HasCurves){Draft.Solid=!Draft.Solid;SelectedSupport=-1;PlayStairSound(5);Rebuild();}break;
   case "railing":if(Draft!=null&&parts.Length==2&&int.TryParse(parts[1],out int rail)&&rail>=-1&&(rail<=5||rail==7||rail==8||rail==9)){if(Draft.Railing==rail)break;Draft.Railing=rail;PlayStairSound(5);Rebuild();}break;
   case "deckColor":case "railColor":
    if(Draft!=null&&parts.Length==2&&int.TryParse(parts[1],out int rgb)&&rgb>=-1&&rgb<=0xffffff){
     using(PerformanceLog.Begin("preview.color",Draft.Id,false)){aiCommitRequested=false;if(parts[0]=="deckColor")Draft.DeckColor=rgb;else Draft.RailColor=rgb;preview?.Colors.Set(Draft.DeckColor,Draft.RailColor);if(Draft.HasCurves)Rebuild();else if(AiRouteReady)RememberAiChoice();}
    }break;
   case "style":if(Draft!=null&&parts.Length==2&&int.TryParse(parts[1],out int style)&&style>=0&&style<=7){if(Draft.Style==style)break;Draft.Style=style;PlayStairSound(5);Rebuild();}break;
   case "ramp":if(Draft!=null){Draft.Ramp=!Draft.Ramp;SelectedSupport=-1;Draft.SuppressedSupports.Clear();PlayStairSound(5);Rebuild();}break;
   case "segmentRamp":
    if(CanEditSegments&&parts.Length==3&&int.TryParse(parts[1],out int segment)&&segment>=0&&segment<Draft.Points.Count-1&&
       (parts[2]=="0"||parts[2]=="1")){
     var start=Draft.Points[segment];
     bool forceRamp=parts[2]=="1";
     if(start.ForceRamp==forceRamp)break;
     start.ForceRamp=forceRamp;
     SelectedSupport=-1;
     PlayStairSound(5);
     Rebuild();
    }
    break;
   case "raise":Adjust(1);break;
   case "lower":Adjust(-1);break;
   case "copyPointSettings":case "pastePointSettings":
    if(!CanEditSegments||parts.Length!=2||!int.TryParse(parts[1],out int targetPoint)||targetPoint!=ActivePoint||targetPoint<0||targetPoint>=Draft.Points.Count)return;
    if(parts[0]=="copyPointSettings"){
     copiedPointWidth=Draft.SelectedWidth(targetPoint);
     copiedPointOffset=Draft.Points[targetPoint].Offset;
     PlayStairSound(5);return;
    }
    if(!HasPointSettings||!SetWidth(copiedPointWidth,"pointWidth",copiedPointOffset))return;
    break;
   case "pointWidth":case "shiftPointWidth":
    if(Draft!=null&&!GroupPlacement&&MovingPoint<0&&parts.Length==3&&int.TryParse(parts[1],out int widthIndex)&&widthIndex==ActivePoint&&
       widthIndex>=0&&widthIndex<Draft.Points.Count&&float.TryParse(parts[2],NumberStyles.Float,CultureInfo.InvariantCulture,out float pointValue))
     SetWidth(pointValue,parts[0]);
    break;
   case "shiftStartWidth":case "shiftEndWidth":case "shiftWidth":case "startWidth":case "endWidth":case "width":if(parts.Length==2&&float.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out var w)&&Layout.Finite(w)&&!DraggingWidth)SetWidth(w,parts[0]);break;
   case "delete":if(Draft!=null&&Draft.Id>0){RemoveStair(Draft.Id);PlayStairSound(3);Status="deleted";}break;
  }
  RecordEdit();
 }
 void SetCoordinateHeight(float value,bool relative){
  if(Draft==null)return;
  if(GroupPlacement){float targetHeight=relative?Draft.Points[0].Ground.y+value:value;groupLift+=targetHeight-Draft.A.y;PositionGroup();return;}
  var point=Draft.Points[ActivePoint];float world=relative?point.Ground.y+value:value;
  point.Offset=world-point.Ground.y;
  heightReference=relative?2:1;requestedHeight=value;
  if(MovingPoint>=0)placementHeight=world;
  if(!HaveA)PendingOffset=point.Offset;
  Rebuild();
 }
 void SetHeight(float value){if(Draft==null)return;ApplyHeightDelta(value-DisplayHeight);}
 internal void Adjust(float delta)=>ApplyHeightDelta(delta*Mod.Options.EffectiveHeightStep);
 void ApplyHeightDelta(float delta){
  if(Draft==null||aiMode)return;
  if(GroupPlacement){groupLift+=delta;PositionGroup();return;}
  if(heightReference!=0){SetCoordinateHeight(requestedHeight+delta,heightReference==2);return;}
  if(MovingPoint>=0&&HaveA)surfaceOffset+=delta;
  if(AbsolutePlacement){placementHeight+=delta;Draft.Points[ActivePoint].Offset=placementHeight.Value-Draft.Points[ActivePoint].Ground.y;}
  else if(!HaveA){float previous=PendingOffset;PendingOffset=Mathf.Clamp(PendingOffset+delta,-100,100);Draft.Points[0].Offset+=PendingOffset-previous;}
  else if(ActivePoint>0)Draft.Points[ActivePoint].Offset+=delta;
  else Draft.Points[ActivePoint].Offset=Mathf.Clamp(Draft.Points[ActivePoint].Offset+delta,-100,100);
  Rebuild();
 }
 internal void Cursor(Vector3 ground,bool click,bool surfaceHit=false){
  if(Draft==null||MovingPoint<0)return;
  if(AutoBridgeCursor(ground,click))return;
  if(GroupPlacement){CursorGroup(ground,click);return;}
  if(anchorPointMove){pointMoveOffset=Draft.Points[MovingPoint].Ground-ground;pointMoveOffset.y=0;anchorPointMove=false;}
  if(beforePointMove!=null&&!surfaceHit)ground+=pointMoveOffset;
  bool projectedBranch=false;
  if(branchPlacement){
   PlacementSnap.Branch(branchGuide,branchOrigin,branchAxis,branchDeck!=null,ground,SnapDirections,RightAngle,Mod.Options.SnapRadius);
   snapGuide=branchGuide.Lines.Count==0?null:branchGuide;
   projectedBranch=(branchGuide.Position-ground).sqrMagnitude>.000001f;
   ground=branchGuide.Position;
  }else{
   snapGuide=surfaceHit||MovingPoint<2?null:PlacementSnap.Solve(Draft,MovingPoint,ground,SnapDirections,SnapAlignment,RightAngle,Mod.Options.SnapRadius);
   if(snapGuide!=null)ground=snapGuide.Position;
  }
  float surfaceY=ground.y;
  var terrainData=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
  ground.y=Game.Simulation.TerrainUtils.SampleHeight(ref terrainData,(Unity.Mathematics.float3)ground);
  // A hit on an object at the old cursor position cannot supply the height at a different XZ.
  if(projectedBranch){
   surfaceY=ground.y;surfaceHit=false;

  }
  var prior=Draft.Point(MovingPoint);
  if(heightReference!=0)placementHeight=heightReference==2?ground.y+requestedHeight:requestedHeight;
  else if(branchPlacement&&!surfaceHit)placementHeight=branchDeck==null?(float?)(branchOrigin.y+surfaceOffset):null;
  else if((newStairPlacement||surfaceHit)&&HaveA)placementHeight=surfaceY+surfaceOffset;
  Draft.Points[MovingPoint].AtHeight(ground,placementHeight??(surfaceY+(branchPlacement?surfaceOffset:PendingOffset)));
  if(MovingPoint>0&&Draft.Points[MovingPoint-1].Curved&&beforePointMove==null){var cp=Draft.Points[MovingPoint-1];if(curveGuidePoint.HasValue){CurveSpan.SetGuide(cp,Draft.Point(MovingPoint-1),curveGuidePoint.Value,Draft.Point(MovingPoint));}else{cp.HandleOut=(Draft.Point(MovingPoint)-Draft.Point(MovingPoint-1))/3;cp.HandleIn=-cp.HandleOut;}}
  bool changed=(Draft.Point(MovingPoint)-prior).sqrMagnitude>.0001f;
  if(branchPlacement&&branchParent!=null){
   var side=branchDeck==null?Vector3.zero:BranchPlan.DeckSide(branchDeck,branchOrigin,Draft.B);
   var edge=branchDeck==null?BranchPlan.EdgeStart(branchParent,branchOrigin,Draft.B):Vector3.Dot(side,deckRight-branchOrigin)>0?deckRight:deckLeft;
   float y=Game.Simulation.TerrainUtils.SampleHeight(ref terrainData,(Unity.Mathematics.float3)edge);
   Draft.Points[0].Ground=new Vector3(edge.x,y,edge.z);Draft.Points[0].Offset=edge.y-y;
   var toTarget=Draft.B-branchOrigin;toTarget.y=0;var toEdge=edge-branchOrigin;toEdge.y=0;
   if((branchDeck==null?toTarget.magnitude:Vector3.Dot(toTarget,side))<=toEdge.magnitude+.6f){preview?.Dispose();preview=null;Status="branchSpace";return;}
  }
  if(!HaveA){Draft.GroundB=ground;}
  if(click&&HaveA&&MovingPoint>0&&Draft.Points[MovingPoint-1].Curved&&beforePointMove==null&&!curveGuidePoint.HasValue){curveGuidePoint=Draft.Point(MovingPoint);PlayStairSound(1);Status="curveEndPoint";return;}
  if(click){
   PlayStairSound(HaveA?1:0);
   if(!HaveA){surfaceOffset=0;heightReference=0;placementHeight=Draft.A.y;Draft.Points[1].AtHeight(ground,placementHeight.Value);HaveA=true;ActivePoint=MovingPoint=1;Status="end";}
   else {curveGuidePoint=null;newStairPlacement=false;DraggingPoint=false;HaveB=true;MovingPoint=-1;placementHeight=null;beforePointMove=null;pendingAddedPoint=null;branchDeck=null;branchPlacement=false;Status="adjust";}
   Rebuild();
  }else if(changed&&HaveA&&UnityEngine.Time.unscaledTime>=nextPreview){nextPreview=UnityEngine.Time.unscaledTime+.08f;Rebuild();}
 }
 void Rebuild(){
 using(var perf=PerformanceLog.Begin("preview.rebuild",0,false)){try{
  previewReady=false;ClearActionHover();
  if(Draft==null||!HaveA)return;
  if(aiMode&&aiPicked&&aiProposals.Count==0){preview?.Dispose();preview=null;Status=aiError;return;}
  // Keep the latest confirmed draft while drawing lightweight moving-point guides.
  // Never resurrect the saved original during a subsequent edit gesture.
  if(MovingPoint>=0){if(Draft.Id>0&&visuals.TryGetValue(Draft.Id,out var original))original.Root.SetActive(false);Status=Draft.Solve(out _,out _,out _,out string movingReason)?MovingPoint>0&&Draft.Points[MovingPoint-1].Curved&&beforePointMove==null?(curveGuidePoint.HasValue?"curveEndPoint":"curveGuidePoint"):"movingPoint":movingReason;return;}
  if(aiMode&&aiPicked){RebuildAiPreview();return;}
  if(Draft.Solve(out _,out _,out _,out string reason)){
   if(preview!=null&&previewDesign!=null&&previewRevision==geometryRevision&&SameRoute(previewDesign,Draft)&&previewDesign.SuppressedSupports.SetEquals(Draft.SuppressedSupports)){
    preview.Colors.Set(Draft.DeckColor,Draft.RailColor);preview.Root.SetActive(true);PreviewReuses++;
   }else{if(!ReplacePreview())return;}
   previewReady=true;RecordEdit();if(Draft.Id>0&&visuals.TryGetValue(Draft.Id,out var original))original.Root.SetActive(false);Status=beforePointMove!=null?"movingPoint":HaveB?"adjust":branchPlacement?"branchEnd":"end";}
  else {preview?.Dispose();preview=null;Status=reason;}
 
 }catch{perf?.Fail();throw;}}
 }
 internal void Pick(Ray ray){
  if(HoverPoint>=0){if(Draft==null)SelectStair(HoverStairId);SelectPoint(HoverPoint);return;}
  if(Draft==null)SelectStair(HoverStairId);
  if(Draft!=null){SelectedSupport=HoverSupport;Status=SelectedSupport>=0?"supportSelected":"adjust";}
 }
 internal void Cancel(){
  rotationPressed=false;CancelPreviewJob();ClearCopy();
  ResetAutoBridge();
  curveHandle=curveSegment=-1;curveBefore=null;nextCurveOverride=null;curveGuidePoint=null;selectedCurveHandle=selectedCurveSegment=-1;
  curvePrototype?.Clear();
  ClearPreviewHistory();
  EndWidthDrag(true);ClearWidthHover();groupSource=null;selectCopyAfterPlacement=false;
  newStairPlacement=false;ResetAddedPointSnaps();
  appearanceView=false;
  DraggingPoint=false;dragCandidate=-1;surfaceOffset=0;heightReference=0;ResetGizmo();placementHeight=null;DetailId=0;detailPressed=0;branchParent=null;ClearActionHover();branchDeck=null;branchPlacement=false;snapGuide=null;
  if(Draft!=null&&Draft.Id>0&&visuals.TryGetValue(Draft.Id,out var original))original.Root.SetActive(true);
  preview?.Dispose();preview=null;Draft=null;HaveA=HaveB=false;MovingPoint=-1;Status="select";
  beforePointMove=null;pendingAddedPoint=null;editHistory.Clear();historyOwner=null;anchorPointMove=false;SelectedSupport=HoverSupport=HoverPoint=-1;HoverStairId=0;
 }
 internal void ToolStopped(){Cancel();Open=false;}
 internal void Shutdown(){curvePathUpgrades.Clear();ResetMoveIt();ResetBenchmark();Ready=false;Open=false;commands.Clear();ClearVisuals();renderer?.Dispose();renderer=null;PerformanceLog.Flush();}
 void ClearVisuals(){previewDesign=null;geometryRevision=previewRevision=PreviewReuses=0;ResetStreaming();ResetBulldozer();missingPaths.Clear();Cancel();foreach(var v in visuals.Values)v.Dispose();visuals.Clear();}
 protected override void OnDestroy(){Shutdown();base.OnDestroy();}
 protected override void OnGamePreload(Purpose purpose,GameMode mode){base.OnGamePreload(purpose,mode);Shutdown();Stairs.Clear();nextId=1;restore=false;}
 protected override void OnGameLoadingComplete(Purpose purpose,GameMode mode){base.OnGameLoadingComplete(purpose,mode);Ready=mode==GameMode.Game;restore=Ready;Mod.Log.Info("City loaded; saved stairs="+Stairs.Count);}
 public void SetDefaults(Context context){Stairs.Clear();nextId=1;restore=true;}
 public void Serialize<TWriter>(TWriter writer) where TWriter:IWriter{using(PerformanceLog.Begin("save.write",0,true))SaveCodec.Write(writer,nextId,Stairs);}
 public void Deserialize<TReader>(TReader reader) where TReader:IReader {using(PerformanceLog.Begin("save.read",0,true)){var loaded=SaveCodec.Read(reader,out int next);Stairs.Clear();Stairs.AddRange(loaded);nextId=next;restore=true;}}

 static bool Finite(Vector3 p)=>Layout.Finite(p.x)&&Layout.Finite(p.y)&&Layout.Finite(p.z);
}
internal static class TextNumbers {internal static string[] ConvertInvariant(this float[] a)=>Array.ConvertAll(a,x=>x.ToString("F3",CultureInfo.InvariantCulture));}
}


