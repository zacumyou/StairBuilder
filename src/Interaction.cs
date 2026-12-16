using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 internal bool RightAngle=>addRightAngle??Mod.Options.RightAngle;
 internal int HoverStairId,HoverSupport=-1,HoverPoint=-1,SelectedSupport=-1;
 internal bool DraggingPoint;int dragCandidate=-1;Vector2 dragOrigin;float surfaceOffset;
 internal void ArmPointDrag(int index){if(Draft==null||!HaveB||MovingPoint>=0||UnityEngine.InputSystem.Mouse.current==null)return;SelectPoint(index,false);dragCandidate=index;dragOrigin=UnityEngine.InputSystem.Mouse.current.position.ReadValue();}
 internal void PollPointDrag(Vector2 position,bool held){
  if(dragCandidate<0)return;
  if(!held){dragCandidate=-1;return;}
  if((position-dragOrigin).sqrMagnitude<36)return;
  int index=dragCandidate;dragCandidate=-1;BeginPointMove(index);DraggingPoint=MovingPoint>=0;
 }
 internal void AbortDrag(){EndWidthDrag(true);ClearWidthHover();dragCandidate=-1;if(DraggingPoint)CancelPointMove();DraggingPoint=false;}
 StairPoint beforePointMove;bool anchorPointMove;Vector3 pointMoveOffset;
 internal Stair GuideStair=>Draft??(HoverStairId>0?Stairs.Find(s=>s.Id==HoverStairId):null);
 internal int GuideId=>GuideStair?.Id??0;
 internal int GuideCount=>GuideStair?.Points.Count??0;
 float nextHoverScan, lastHoverScan;
 Ray lastHoverRay;
 Vector2 lastHoverScreen;
 Stair lastHoverDraft;
 internal void Hover(Ray ray,Vector2 screen,bool click){
  float now=UnityEngine.Time.realtimeSinceStartup;
  if(!click && ReferenceEquals(lastHoverDraft,Draft) && now>=lastHoverScan){
   bool stationary=ray.origin==lastHoverRay.origin && ray.direction==lastHoverRay.direction && screen==lastHoverScreen;
   if(now<nextHoverScan || (stationary && now-lastHoverScan<(actionHover.Pinned ? .25f : .2f)))return;
  }
  lastHoverDraft=Draft;lastHoverRay=ray;lastHoverScreen=screen;lastHoverScan=now;nextHoverScan=now+.04f;
 using(var perf=PerformanceLog.Begin("selection.hover",0,false)){try{
  if(GizmoHeld){ClearActionHover();HoverSupport=HoverPoint=-1;HoverStairId=0;return;}
  HoverSupport=-1;
  Vector3? slabHit=null;bool top=false;
  if(Draft!=null){
   if(preview!=null&&preview.Hit(ray,out float hit,out HoverSupport,out var normal)){
    slabHit=ray.GetPoint(hit);top=normal.y>.95f;
   }
   HoverStairId=Draft.Id;
  }
  else{
   int old=HoverStairId;HoverStairId=0;float best=float.PositiveInfinity;
   foreach(var pair in visuals)if(pair.Value.Hit(ray,out float d,out int support)&&d<best){
    best=d;HoverStairId=pair.Key;HoverSupport=support;
   }
   // Keep a visible handle target when the cursor crosses its mesh boundary.
   if(HoverStairId==0&&PointUnderCursor(Stairs.Find(s=>s.Id==old),screen)>=0)HoverStairId=old;
  }
  HoverPoint=MovingPoint<0?PointUnderCursor(GuideStair,screen):-1;
  if(HoverPoint>=0)HoverSupport=-1;
  HoverWidth(screen);
  UpdateActionHover(slabHit,top,screen,now,click);
 
 }catch{perf?.Fail();throw;}}
 }
 static int PointUnderCursor(Stair stair,Vector2 screen){
  if(stair==null||Camera.main==null)return -1;
  int found=-1;float best=22f*22f;
  for(int i=0;i<stair.Points.Count;i++){
   var p=Camera.main.WorldToScreenPoint(stair.Point(i));if(p.z<=0)continue;
   float d=(new Vector2(p.x,p.y)-screen).sqrMagnitude;if(d<best){best=d;found=i;}
  }return found;
 }
 void SelectStair(int id){
  if(Draft!=null)return;
  var source=Stairs.Find(s=>s.Id==id);if(source==null)return;
  Draft=source.Copy();Width=Draft.Width;HaveA=HaveB=true;ActivePoint=0;MovingPoint=-1;
  SelectedSupport=-1;Rebuild();
 }
 bool branchPlacement;Stair branchParent;Vector3 branchOrigin;
 int branchSourceIndex;
 internal bool CanBranch {
  get{
   if(Draft==null||Draft.Id<=0||!HaveA||!HaveB||MovingPoint>=0||GizmoHeld)return false;
   if(branchSourceIndex<0||branchSourceIndex>=Stairs.Count||Stairs[branchSourceIndex].Id!=Draft.Id)
    branchSourceIndex=Stairs.FindIndex(s=>s.Id==Draft.Id);
   var source=branchSourceIndex<0?null:Stairs[branchSourceIndex];
   return source!=null&&source.DeckColor==Draft.DeckColor&&source.RailColor==Draft.RailColor&&SameRoute(source,Draft)&&source.SuppressedSupports.SetEquals(Draft.SuppressedSupports);
  }
 }
 void SelectPoint(int index,bool sound=true){
  if(Draft==null||MovingPoint>=0||index<0||index>=Draft.Points.Count)return;
  selectedCurveHandle=selectedCurveSegment=-1;curveGuidePoint=null;
  heightReference=0;ActivePoint=index;SelectedSupport=HoverSupport=-1;Status="pointSelected";if(sound)PlayStairSound(5);
 }
 RoutePlan.Pad branchDeck,hoverDeck;
 Vector3 deckRight,deckLeft,branchAxis;
 readonly PlacementSnap.Result branchGuide=new PlacementSnap.Result();
 Vector2 actionScreen;Vector3 hoverOrigin,hoverHit;Stair hoverOwner;
 FloatingHover actionHover;
 void ClearActionHover(){
  actionHover=default;hoverOwner=supportOwner=null;hoverDeck=null;supportCandidate=-1;
 }
 void UpdateActionHover(Vector3? hit,bool top,Vector2 screen,float now,bool click){
  if(click||!CanEditSegments||DraggingPoint||!previewReady){ClearActionHover();return;}
  if(actionHover.Pinned){
   var p=Camera.main.WorldToScreenPoint(hoverHit);
   if(hoverOwner!=Draft||p.z<=0||(new Vector2(p.x,p.y)-actionScreen).sqrMagnitude>16)ClearActionHover();
  }
  bool eligible=hit.HasValue&&HoverPoint<0&&HoverSupport<0;
  bool acquire=actionHover.Update(screen,now,Screen.height/1080f,eligible);
  if(!actionHover.Pinned){hoverDeck=null;supportCandidate=-1;return;}
  if(!acquire)return;
  hoverOwner=Draft;hoverHit=hit.Value;actionScreen=screen;
  supportCandidate=-1;
  UpdateSupportHover(hoverHit,HoverSupport);
  hoverDeck=top&&Draft.Id>0?BranchPlan.DeckAt(preview?.SupportRoute,hoverHit):null;
  if(hoverDeck==null)return;
  hoverOrigin=BranchPlan.DeckOrigin(hoverDeck,hit.Value,hoverDeck.Width);
  var data=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
  if(!BranchPlan.Elevated(hoverOrigin,Game.Simulation.TerrainUtils.SampleHeight(ref data,(Unity.Mathematics.float3)hoverOrigin))){hoverDeck=null;return;}

 }
 internal string DeckAction=>Open&&CanEditSegments&&hoverDeck!=null&&hoverOwner==Draft?ActionAnchor(hoverHit,"addExit"):"";
 void BeginDeckBranch(){
  if(DeckAction.Length!=0)BeginBranch(hoverDeck.SupportId-100);
 }
 void BeginBranch(int segment=-1){
  if(!CanBranch||!CanEditSegments)return;
  RoutePlan.Pad deck=null;
  if(segment>=0){
   if(!RoutePlan.Build(Draft,out var plan,out _))return;
   deck=BranchPlan.Deck(plan,segment);
   if(deck==null||BranchPlan.DeckAt(plan,hoverHit)!=deck)return;
  }
  var parent=Draft.Copy();
  var origin=deck==null?Draft.Point(ActivePoint):hoverOrigin;
  var branch=BranchPlan.Create(Draft,deck==null?ActivePoint:segment);
  if(deck!=null){
   var right=Vector3.Cross(Vector3.up,deck.Forward);
   deckRight=BranchPlan.EdgeStart(Draft,origin,origin+right);
   deckLeft=BranchPlan.EdgeStart(Draft,origin,origin-right);
   branch.Width=deck.Width;
   foreach(var point in branch.Points)point.AtHeight(origin,origin.y);
  }
  branchAxis=PlacementSnap.BranchAxis(Draft,ActivePoint,deck);
  Cancel();Draft=branch;Width=branch.Width;HaveA=true;HaveB=false;ActivePoint=MovingPoint=1;
  surfaceOffset=0;heightReference=0;branchDeck=deck;placementHeight=deck==null?(float?)origin.y:null;branchPlacement=true;branchParent=parent;branchOrigin=origin;Status="branchEnd";Activate();
 }
 void BeginPointMove(int index){
  if(Draft==null||!HaveA||!HaveB||GizmoHeld||index<0||index>=Draft.Points.Count)return;
  selectedCurveHandle=selectedCurveSegment=-1;curveGuidePoint=null;
  ActivePoint=MovingPoint=index;SelectedSupport=HoverSupport=HoverPoint=-1;beforePointMove=Draft.Points[index].Copy();
  surfaceOffset=0;heightReference=0;placementHeight=Draft.Point(index).y;anchorPointMove=true;Status="movingPoint";PlayStairSound(5);
 }
 bool CancelPointMove(){
  if(beforePointMove==null||Draft==null||MovingPoint<0)return false;
  beforePointMove.Width=Draft.Points[MovingPoint].Width;
  Draft.Points[MovingPoint]=beforePointMove;beforePointMove=null;anchorPointMove=false;
  DraggingPoint=false;dragCandidate=-1;MovingPoint=-1;placementHeight=null;heightReference=0;Rebuild();return true;
 }
 void DeleteSupport(){
  if(Draft==null||SelectedSupport<0||MovingPoint>=0)return;
  if(SelectedSupport>=SupportPlan.ManualKey){int index=SelectedSupport-SupportPlan.ManualKey;if(index<Draft.AddedSupports.Count)Draft.AddedSupports.RemoveAt(index);}
  else Draft.SuppressedSupports.Add(SelectedSupport);SelectedSupport=HoverSupport=-1;
  Rebuild();Status="supportRemoved";PlayStairSound(3);
 }
 void DrawInteraction(){
  var overlay=World.GetOrCreateSystemManaged<Game.Rendering.OverlayRenderSystem>();
  if(Draft==null){
   var hovered=GuideStair;
   if(hovered!=null)StairGuide.Draw(overlay,hovered,true,new Color(.8f,.95f,1f,.65f));
  }
  var visual=Draft!=null?preview:visuals.TryGetValue(HoverStairId,out var v)?v:null;
  if(visual==null)return;
  foreach(var pier in visual.Supports){
   if(pier.Key==SelectedSupport&&Draft!=null)StairGuide.Support(overlay,pier,new Color(.25f,.9f,1f,.95f));
   else if(pier.Key==HoverSupport)StairGuide.Support(overlay,pier,new Color(1f,.9f,.5f,.9f));
  }
 }
}
}


