using System;
using System.Collections.Generic;
using Colossal.Collections;
using Game.Common;
using Colossal.Mathematics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Newtonsoft.Json;
namespace StairBuilder {
public partial class StairSystem {
 internal bool AiMode=>aiMode;
 IEnumerator<int> aiJob;int aiProgress,aiKind;bool aiWall;Vector3 aiWallNormal;
 internal bool AiLoading=>aiJob!=null;
 internal void ObserveAiSurface(Vector3 normal){if(aiMode&&Finite(normal)&&Mathf.Abs(normal.y)<.5f){normal.y=0;if(normal.sqrMagnitude>.01f)aiWallNormal=normal.normalized;}}
 bool aiMode;Vector3 aiStart,aiEnd;bool aiPicked;float aiClearance=5;int aiPreference,aiIndex;string aiError="";
 List<AutoBridgePlan.Proposal> aiProposals=new List<AutoBridgePlan.Proposal>();AutoBridgePlan.Scene aiScene;
 internal string AutoBridgeState=>!aiMode?"":JsonConvert.SerializeObject(new{active=aiMode,busy=AiLoading||aiDrag>=0||aiLandingDrag>=0,landing=AiLandingControl,drag=aiDrag,endpoints=AiEndpoints,wall=aiWall,progress=aiProgress,picked=aiPicked,clearance=aiClearance,preference=aiPreference,nearBuildings=aiProposals.Count>0&&aiProposals[aiIndex].NearBuildings,index=aiIndex+1,count=aiProposals.Count,error=aiError.Length>0?aiError:aiPicked&&(Status=="assets"||Status=="error"||Status=="prefabs"||Status=="limit"||Status=="walkingShape")?Status:"",deck=aiProposals.Count>0?aiProposals[aiIndex].Deck:0});
 void ResetAutoBridge(){ClearAiPreview();landingHover=default;aiLandingHover=aiLandingDrag=-1;aiLandingBefore=aiLandingCandidate=null;aiLandingGuide=null;aiDrag=-1;aiJob?.Dispose();aiJob=null;aiKind=0;aiWall=false;aiWallNormal=Vector3.zero;aiProgress=0;aiMode=aiPicked=false;aiScene=null;aiProposals.Clear();aiError="";aiIndex=0;}
 bool AutoBridgeCommand(string value){
  if(value=="aiNew"){var timer=System.Diagnostics.Stopwatch.StartNew();Command("new");aiMode=true;Draft.Style=6;Draft.Points[0].Curved=false;Status="aiStart";Mod.Log.Info("AI.open commandMs="+timer.ElapsedMilliseconds);return true;}
  if(!aiMode)return false;
  if(value=="cancel"&&(aiCommitRequested||PreviewLoading||AiLoading)){
   bool calculating=AiLoading;aiJob?.Dispose();aiJob=null;
   StopAiPreparation();
   if(calculating){
    if(restoreAiChoice!=null)restoreAiChoice();
    else {aiRouteValid=false;Status="aiNoRoute";}
   }
   else {ShowAiFallback();Status="aiReview";}
   return true;
  }
  if(LandingCommand(value))return true;
  if(value.StartsWith("aiDrag:")){if(int.TryParse(value.Substring(7),out int index))BeginAiDrag(index);return true;}
  if(aiDrag>=0){if(value=="cancel")EndAiDrag(true);return true;}
  var command=value.Split(':')[0];
  bool widthCommand=command=="width"||command=="shiftStartWidth"||command=="shiftEndWidth"||command=="shiftWidth"||command=="startWidth"||command=="endWidth";
  if(AiLoading&&!widthCommand&&value!="cancel"&&value!="new"&&!value.StartsWith("view:"))return true;
  if(value=="aiWallLeft"||value=="aiWallRight"){
   if(aiWall&&aiPicked){var along=Vector3.Cross(Vector3.up,aiWallNormal).normalized;if(Camera.main!=null&&Vector3.Dot(along,Camera.main.transform.right)<0)along=-along;var shift=along*(value=="aiWallRight"?.5f:-.5f);aiStart+=shift;aiEnd+=shift;GenerateAutoBridge(true);}return true;
  }
  if(value=="aiManual"){if(aiProposals.Count==0)return true;StopAiPreparation();ResetAutoBridge();Draft.SetPointWidths(Draft.PointWidths());Rebuild();return true;}
  if(value=="aiNext"){if(aiProposals.Count>0){aiIndex=(aiIndex+1)%aiProposals.Count;ApplyAutoBridge();}return true;}
  if(value=="aiRetry"){if(aiPicked)GenerateAutoBridge(true);return true;}
  if(value.StartsWith("aiType:")){aiWall=value=="aiType:wall";aiKind=aiWall?2:1;if(aiPicked)GenerateAutoBridge(true);return true;}
  if(value=="aiLower"||value=="aiRaise"){aiClearance=Mathf.Clamp(aiClearance+(value=="aiRaise"?.5f:-.5f),3,12);if(aiPicked)GenerateAutoBridge();return true;}
  if(value.StartsWith("aiSide:")){if(int.TryParse(value.Substring(7),out int side)&&side>=-1&&side<=1){aiPreference=side;if(aiPicked)GenerateAutoBridge();}return true;}
  // Explicitly leave proposal mode before manual geometry editing. Appearance remains live.
  if(command=="style"){if(int.TryParse(value.Substring(6),out int style)&&style>=0&&style<=7){Draft.Style=style;if(aiPicked){if(aiProposals.Count>0)ApplyAutoBridge();else GenerateAutoBridge();}}return true;}
  if(widthCommand){if(float.TryParse(value.Substring(command.Length+1),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float w)&&Layout.Finite(w))SetWidth(w,command);return true;}
  if(command=="style"||command=="railing"||command=="deckColor"||command=="railColor"||command=="view"||command=="cancel"||command=="commit"||command=="new"||command=="uiSound"||command.StartsWith("snap")||command=="rightAngle"||command=="showSnapGuides")return false;
  return true;
 }
 bool AutoBridgeCursor(Vector3 ground,bool click){
  if(!aiMode)return false;if(!Finite(ground))return true;
  var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();var p=ground;p.y=Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(float3)p);
  Draft.Points[MovingPoint].AtHeight(p,ground.y);if(!HaveA)Draft.Points[1].AtHeight(p,ground.y);
  Status=HaveA?"aiEnd":"aiStart";
  if(!click)return true;
  PlayStairSound(HaveA?1:0);
  if(!HaveA){aiStart=ground;HaveA=true;MovingPoint=ActivePoint=1;}
  else{aiEnd=ground;aiPicked=true;MovingPoint=-1;HaveB=true;if(aiKind==0){var delta=aiEnd-aiStart;aiWall=Mathf.Abs(delta.y)>2&&(aiWallNormal.sqrMagnitude>.01f||new Vector2(delta.x,delta.z).magnitude<Draft.MaxWidth+2);}
   if(aiWallNormal.sqrMagnitude<.01f&&Camera.main!=null){aiWallNormal=Camera.main.transform.position-aiEnd;aiWallNormal.y=0;aiWallNormal.Normalize();}GenerateAutoBridge(true);}
  return true;
 }
 void GenerateAutoBridge(bool scan=false){
  if(Draft==null)return;aiPreviewLatency.Restart();aiJob?.Dispose();StopAiPreparation();HideAiPreview();aiRouteValid=false;previewReady=false;aiError="";aiProgress=0;
  aiJob=PrepareAutoBridge(scan).GetEnumerator();
 }
 IEnumerable<int> PrepareAutoBridge(bool scan){
  if(scan||aiScene==null){aiScene=ReadBridgeScene();yield return 0;}
  var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();aiScene.Terrain=p=>Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(float3)p);
  var choices=new List<AutoBridgePlan.Proposal>();string error="aiNoRoute";
  for(int candidate=0;candidate<6;candidate++){
   var watch=System.Diagnostics.Stopwatch.StartNew();List<AutoBridgePlan.Proposal> part;
   using(PerformanceLog.Begin("ai.candidate"))part=aiWall?
    AutoWallPlan.Build(Draft,aiStart,aiEnd,aiWallNormal,aiScene,aiPreference,out error,reason=>Mod.Log.Info("AI.candidate "+reason),candidate,deferSupports:true):
    AutoBridgePlan.Build(Draft,aiStart,aiEnd,aiScene,aiClearance,aiPreference,out error,reason=>Mod.Log.Info("AI.candidate "+reason),candidate,deferSupports:true);
   choices.AddRange(part);aiProgress=candidate+1;Mod.Log.Info("AI.slice candidate="+(candidate+1)+" ms="+watch.ElapsedMilliseconds);yield return 0;
  }
  choices.Sort((a,b)=>a.Score.CompareTo(b.Score));aiProposals=choices;aiIndex=0;aiError=choices.Count>0?"":error;
  Mod.Log.Info("AI.result "+JsonConvert.SerializeObject(new{wall=aiWall,width=Draft.Width,style=Draft.Style,accepted=choices.Count,error=aiError}));
  if(choices.Count>0)ApplyAutoBridge();else{preview?.Dispose();preview=null;Status=aiError;}
 }
 void TickAutoBridge(long deadline){
  if(aiJob==null)return;
  try{while(System.Diagnostics.Stopwatch.GetTimestamp()<deadline){if(aiJob.MoveNext())continue;aiJob.Dispose();aiJob=null;break;}}
  catch(Exception e){aiJob?.Dispose();aiJob=null;if(restoreAiChoice!=null)restoreAiChoice();aiError="error";Mod.Log.Warn("AI.prepare failed "+e);}
 }
 void ApplyAutoBridge(){
  if(!AiLoading)aiPreviewLatency.Restart();
  var choice=aiProposals[aiIndex].Stair.Copy();choice.Style=Draft.Style;choice.Railing=Draft.Railing;choice.DeckColor=Draft.DeckColor;choice.RailColor=Draft.RailColor;
  if(RoutePlan.Build(choice,out var route,out _)){
   choice.SuppressedSupports.Clear();
   var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
   foreach(var pier in SupportPlan.Build(route,choice.Width,p=>Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(float3)p),null,choice.Style>=4,choice.Style,choice.Ramp,choice))
    if(aiWall||AutoBridgePlan.OnRoad(pier.Top,aiScene,.7f))choice.SuppressedSupports.Add(pier.Key);
  }
  Draft=choice;HaveA=HaveB=true;MovingPoint=-1;ActivePoint=0;Rebuild();Mod.Log.Info("AI.preview candidate="+(aiIndex+1)+" ready="+previewReady+" status="+Status);
 }
 struct BridgeQuery:INativeQuadTreeIterator<Entity,QuadTreeBoundsXZ>{
  internal EntityManager Manager;internal bool Buildings;internal HashSet<Entity> Seen;internal Bounds2 Bounds;internal NativeList<Entity> Entities;internal NativeList<Bounds3> Boxes;internal bool Overflow;
  public bool Intersect(QuadTreeBoundsXZ b)=>!Overflow&&MathUtils.Intersect(Bounds,b.m_Bounds.xz);
  public void Iterate(QuadTreeBoundsXZ b,Entity e){if(!Intersect(b)||Manager.HasComponent<Game.Common.Deleted>(e)||Manager.HasComponent<Game.Tools.Temp>(e))return;if(Buildings?!Manager.HasComponent<Game.Buildings.Building>(e):!Manager.HasBuffer<Game.Net.SubLane>(e))return;if(!Seen.Add(e))return;if(Entities.Length>=2048){Overflow=true;return;}Entities.Add(e);Boxes.Add(b.m_Bounds);}
 }
 AutoBridgePlan.Scene ReadBridgeScene(){
  var scene=new AutoBridgePlan.Scene{ScannedWidth=Draft.MaxWidth};var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
  scene.Terrain=p=>Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(float3)p);
  var watch=System.Diagnostics.Stopwatch.StartNew();
  var axis=aiEnd-aiStart;axis.y=0;var side=Vector3.Cross(axis.normalized,Vector3.up)*65;
  var reach=aiWall?new float2(40+Draft.MaxWidth):math.abs(((float3)side).xz)+Draft.MaxWidth*.5f+3;
  var min=math.min(((float3)aiStart).xz,((float3)aiEnd).xz)-reach;var max=math.max(((float3)aiStart).xz,((float3)aiEnd).xz)+reach;
  int owners=0,visited=0,carLanes=0;string limit="none";
  using(var entities=new NativeList<Entity>(Allocator.Temp))using(var boxes=new NativeList<Bounds3>(Allocator.Temp)){
   var query=new BridgeQuery{Manager=EntityManager,Buildings=true,Seen=new HashSet<Entity>(),Bounds=new Bounds2(min,max),Entities=entities,Boxes=boxes};
   var tree=World.GetOrCreateSystemManaged<Game.Objects.SearchSystem>().GetStaticSearchTree(true,out var deps);deps.Complete();tree.Iterate(ref query);scene.Overflow|=query.Overflow;if(query.Overflow)limit=query.Buildings?"buildings2048":"owners2048";
   for(int i=0;i<entities.Length;i++){var e=entities[i];if(EntityManager.HasComponent<Game.Common.Deleted>(e)||EntityManager.HasComponent<Game.Tools.Temp>(e))continue;
    // Conservative world bounds for buildings; trees, small props and cosmetic fences are not hard blockers.
    if(EntityManager.HasComponent<Game.Buildings.Building>(e))scene.Obstacles.Add(new AutoBridgePlan.Obstacle{Min=boxes[i].min,Max=boxes[i].max});
   }
   entities.Clear();boxes.Clear();query.Overflow=false;query.Buildings=false;query.Seen.Clear();
   var nets=World.GetOrCreateSystemManaged<Game.Net.SearchSystem>().GetNetSearchTree(true,out deps);deps.Complete();nets.Iterate(ref query);scene.Overflow|=query.Overflow;if(query.Overflow)limit=query.Buildings?"buildings2048":"owners2048";
   owners=entities.Length;var seen=new HashSet<Entity>();
   foreach(var e in entities){if(scene.Overflow)break;if(!EntityManager.HasBuffer<Game.Net.SubLane>(e)||EntityManager.HasComponent<Game.Common.Deleted>(e)||EntityManager.HasComponent<Game.Tools.Temp>(e))continue;
    
    foreach(var sub in EntityManager.GetBuffer<Game.Net.SubLane>(e,true)){var lane=sub.m_SubLane;if(++visited>32768){scene.Overflow=true;limit="visited32768";break;}if(!seen.Add(lane)||!EntityManager.HasComponent<Game.Net.CarLane>(lane)||!EntityManager.HasComponent<Game.Net.Curve>(lane))continue;
     carLanes++;
     float radius=1.75f;if(EntityManager.HasComponent<Game.Prefabs.PrefabRef>(lane)){var prefab=EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(lane).m_Prefab;if(EntityManager.HasComponent<Game.Prefabs.NetLaneData>(prefab))radius=Mathf.Max(.5f,EntityManager.GetComponentData<Game.Prefabs.NetLaneData>(prefab).m_Width*.5f);}
     var curve=EntityManager.GetComponentData<Game.Net.Curve>(lane).m_Bezier;
     int count=Mathf.Clamp(Mathf.CeilToInt((math.distance(curve.a,curve.b)+math.distance(curve.b,curve.c)+math.distance(curve.c,curve.d))/2),1,64);
     for(int i=0;i<count;i++){var a=MathUtils.Position(curve,i/(float)count);var b=MathUtils.Position(curve,(i+1)/(float)count);
      if(math.any(math.max(a.xz,b.xz)+radius<min)||math.any(math.min(a.xz,b.xz)-radius>max))continue;
      if(scene.Roads.Count>=8192){scene.Overflow=true;limit="segments8192";break;}scene.Roads.Add(new AutoBridgePlan.Road{A=a,B=b,Radius=radius+.2f});}
    }
   }
  }watch.Stop();Mod.Log.Info("AI.scan "+JsonConvert.SerializeObject(new{start=aiStart.ToString("F3"),end=aiEnd.ToString("F3"),buildings=scene.Obstacles.Count,owners,visited,carLanes,segments=scene.Roads.Count,limit,ms=watch.ElapsedMilliseconds}));return scene;
 }
}
}
