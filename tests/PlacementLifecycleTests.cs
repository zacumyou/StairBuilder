using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

namespace StairBuilder {
// Compile the production commit/delete methods against observable engine boundaries.
public partial class StairSystem {
 readonly List<Stair> Stairs=new List<Stair>();
 readonly Dictionary<int,Visual> visuals=new Dictionary<int,Visual>();
 readonly HashSet<int> missingPaths=new HashSet<int>();
 readonly TestPaths paths=new TestPaths();
 int nextId=1,geometryRevision,MovingPoint=-1,GizmoCommits,SelectedSupport,HoverSupport,HoverPoint,HoverStairId;
 bool HaveA,HaveB,PreviewLoading,previewReady;
 bool DetailedCanCommit=>preview!=null&&Draft!=null&&Draft.Solve(out _,out _,out _,out _);
 bool GizmoHeld=>false;
 string Status,Connection;
 Stair Draft;
 Stair previousPreviewDesign=>null;
 void Rebuild(){Prepare(Draft); }
 Visual preview;
 void ResetGizmo(){}
 void ResetAutoBridge(){}
 void ClearPreviewHistory(){}
 void PlayStairSound(int sound){}
 void Cancel(){ClearCopy();preview?.Dispose();preview=null;Draft=null;}
 readonly TestRenderer Renderer=new TestRenderer();
 sealed class Visual {
  internal sealed class Node {internal string name;internal void SetActive(bool active){}}
  internal Node Root=new Node();
  internal bool NativeReady=true;internal sealed class Curve{internal string Error;}internal readonly List<Curve> Curves=new List<Curve>();
  internal bool Coarse; internal string Rails;internal RailingPlan RailPlan;
  internal int RendererCount=>1;
  internal int PickVertexCount=>0;
  internal bool Disposed;
  internal void Dispose(){Require(!Disposed,"visual disposed twice");Disposed=true;}
 }
 sealed class TestPaths {
  readonly HashSet<Entity> live=new HashSet<Entity>();
  int next=1;
  internal int Creates,Deletes;
  internal readonly Dictionary<Entity,WalkingPlan> Layouts=new Dictionary<Entity,WalkingPlan>();
  internal bool FailNext;
  internal int FailId=-1;
  internal bool Available=>true;
  internal bool Alive(Stair s)=>live.Contains(s.Area)&&live.Contains(s.AccessA)&&live.Contains(s.AccessB)&&s.ExtraPaths.TrueForAll(live.Contains);
  internal int Count=>live.Count;
  internal void LoseEntity(Entity entity)=>live.Remove(entity);
  Entity New(){var e=new Entity{Index=next++,Version=1};live.Add(e);return e;}
  internal void Create(Stair s,List<Stair> neighbors){
   Require(RoutePlan.Build(s,out var plan,out _),"route invalid");
   s.NativeContactMask=BranchPlan.ContactMask(s,neighbors);
   var walking=WalkingPlan.BuildConnected(plan,s,s.NativeContactMask);
   Require(walking.Areas.Count>0,"empty walking layout");
   if(FailNext||s.Id==FailId){FailNext=false;throw new InvalidOperationException("injected path failure");}
   s.Area=New();s.AccessA=New();s.AccessB=New();s.ExtraPaths=new List<Entity>();
   for(int i=1;i<walking.Areas.Count;i++)s.ExtraPaths.Add(New());
   if(s.Style==3)s.ExtraPaths.Add(New());
   Layouts[s.Area]=walking;Creates++;
  }
  internal void Delete(Stair s){
   Layouts.Remove(s.Area);foreach(var e in s.ExtraPaths)live.Remove(e);
   live.Remove(s.Area);live.Remove(s.AccessA);live.Remove(s.AccessB);Deletes++;
  }
  internal string Connection(Stair s)=>Alive(s)?"linksFound":"missing";
 }
 static class PerformanceLog {
  internal sealed class Scope:IDisposable {internal void Fail(){}public void Dispose(){}}
  internal static Scope Begin(string key,int id,bool log)=>null;
  internal static void Event(string key,int id,int count){}
 }
 static class Mod {internal static class Log {internal static void Info(string text){}}}
 static void Require(bool ok,string message){if(!ok)throw new Exception("Placement lifecycle: "+message);}
 void Prepare(Stair design){Draft=design;preview=Renderer.Build(design,Stairs,false);HaveA=HaveB=true;}
 void Apply(Action<Stair> edit){
  var design=Stairs[0].Copy();edit(design);Prepare(design);var display=preview;
  Commit();Require(Draft==null&&ReferenceEquals(visuals[design.Id],display)&&!display.Disposed,"preview transfer");
 }
 internal static void RunPlacementLifecycle(){
  new StairSystem().ConnectedCopyScenario();
  var system=new StairSystem();system.Simulate();new StairSystem().CheckRepair();new StairSystem().ConnectedScenario();new StairSystem().FloatingCopyScenario();new StairSystem().PointWidthScenario();
 }
 void PointWidthScenario(){
  var design=new Stair{Width=6,GroundB=Vector3.forward*16};
  design.Points.Add(new StairPoint{Ground=Vector3.forward*40});Prepare(design);Commit();
  var first=Stairs[0];var oldArea=first.Area;var oldRails=visuals[first.Id].Rails;
  Apply(s=>s.SetPointWidths(s.EditedWidths(1,9,false)));
  var wide=Stairs[0];Require(wide.Area!=oldArea&&visuals[wide.Id].Rails!=oldRails,"middle width edit updates installed paths and rails");
  var shortRun=new Stair{Width=2,GroundB=new Vector3(0,1.7f,6)};
  shortRun.Points.Add(new StairPoint{Ground=new Vector3(15,1.7f,6)});
  Require(RoutePlan.Build(shortRun,out _,out _),"valid base before rejected edit");
  var invalid=shortRun.Copy();invalid.SetPointWidths(invalid.EditedWidths(1,16,false));
  Require(!RoutePlan.Build(invalid,out _,out string error)&&error=="landingSpace"&&shortRun.SelectedWidth(1)==2,"oversized landing rejected without altering original");
 }
 void FloatingCopyScenario(){
  Prepare(new Stair{Width=6,EndWidth=8,GroundB=new Vector3(0,3.4f,9)});Commit();
  var original=Stairs[0];var clone=StairTemplate.From(original,"copy").Create();
  foreach(var point in clone.Points)point.Ground+=Vector3.right*20;
  Prepare(clone);pendingCopyDesign=clone.Copy();PreviewLoading=true;
  Require(CommitPendingCopy()==0&&pendingCopyDesign!=null&&Stairs.Count==1,"floating copy waits for renderer");
  PreviewLoading=false;previewReady=true;preview.NativeReady=false;
  Require(CommitPendingCopy()==0&&pendingCopyDesign!=null,"floating copy waits for native curves");
  preview.NativeReady=true;Require(CommitPendingCopy()==2&&CommitPendingCopy()==0&&Stairs.Count==2&&Stairs[0]==original&&Stairs[1].FinishWidth==8,"floating copy commits once and preserves original");
  Prepare(clone.Copy());pendingCopyDesign=Draft.Copy();Draft.EndWidth=9;
  Require(CommitPendingCopy()==0&&pendingCopyDesign==null&&Draft!=null,"edited copy stays a draft");
  pendingCopyDesign=Draft.Copy();preview.NativeReady=false;preview.Curves.Add(new Visual.Curve{Error="failed"});
  Require(CommitPendingCopy()==0&&pendingCopyDesign==null&&Stairs.Count==2&&Draft!=null,"failed copy is recoverable");
  Console.WriteLine("PASS floating copy waits for detail and native preparation, commits once, retains edited or failed draft");
 }
 void CheckRepair(){
  Prepare(new Stair{GroundB=new Vector3(0,2,8)});Commit();
  var first=Stairs[0];var resident=visuals[1];
  resident.Dispose();visuals.Remove(1); // A saved design may not yet have a resident mesh.
  paths.LoseEntity(first.AccessA);
  Apply(s=>s.RailColor=0x446688);
  Require(paths.Creates==2&&paths.Alive(Stairs[0])&&!paths.Alive(first),"repair missing entity while visual is not resident");
  var before=Stairs[0];before.NativeContactMask=-1; // Loaded references have unknown end caps.
  Apply(s=>s.Solid=true);
  Require(paths.Creates==3&&!paths.Alive(before),"stale end caps must be rebuilt");
  Prepare(Stairs[0].Copy());missingPaths.Add(1);var abandoned=preview;
  RemoveStair(1);
  Require(abandoned.Disposed&&Draft==null&&missingPaths.Count==0&&paths.Count==0,"delete during edit");
  Console.WriteLine("PASS nonresident visual, missing access, junction revision and deletion during edit");
 }
 void Simulate(){
  var design=new Stair{GroundB=new Vector3(0,0,20)};
  design.Points[0].Curved=true;
  design.Points[0].HandleOut=new Vector3(8,0,6);
  design.Points[0].HandleIn=new Vector3(8,0,-6);
  design.Points.Add(new StairPoint{Ground=new Vector3(0,3,30)});
  design.Points.Add(new StairPoint{Ground=new Vector3(18,3,30)});
  design.Points.Add(new StairPoint{Ground=new Vector3(18,6,45)});
  Prepare(design);Commit();Require(Stairs.Count==1&&paths.Alive(Stairs[0]),"creation");
  Apply(s=>s.Width=2.5f);
  int before=paths.Creates,junctions=geometryRevision;
  Apply(s=>s.Style=7);Apply(s=>s.Railing=9);
  Apply(s=>{s.SuppressedSupports.Add(0);s.AddedSupports.Add(.5f);});
  Apply(s=>{s.DeckColor=0x225588;s.RailColor=0xbb7744;});Apply(s=>{});
  Console.WriteLine("Complex stair: 5 appearance/no-op commits, native rebuilds="+(paths.Creates-before)+", junction refreshes="+(geometryRevision-junctions));
  Require(paths.Creates==before&&geometryRevision==junctions,"appearance edits rebuilt paths or neighbors");
  var tape=new SaveTape();SaveCodec.Write(tape,nextId,Stairs);
  var restored=SaveCodec.Read(tape,out nextId);
  Stairs.Clear();Stairs.AddRange(restored);
  var saved=Stairs[0];Require(saved.Points.Count==5&&saved.HasCurves&&saved.Style==7&&saved.Width==2.5f&&saved.Railing==9&&saved.RailColor==0xbb7744&&saved.DeckColor==0x225588&&saved.SuppressedSupports.Contains(0)&&saved.AddedSupports.Count==1&&paths.Alive(saved),"save round-trip");
  var oldVisual=visuals[saved.Id];var edit=saved.Copy();edit.OffsetB+=.3f;Prepare(edit);
  paths.FailNext=true;
  try{Commit();throw new Exception("failure injection missed");}catch(InvalidOperationException ex)when(ex.Message=="injected path failure"){}
  Require(ReferenceEquals(Draft,edit)&&ReferenceEquals(Stairs[0],saved)&&!oldVisual.Disposed&&paths.Alive(saved),"failed change preserved original and draft");
  Commit();Require(oldVisual.Disposed&&paths.Alive(Stairs[0])&&!paths.Alive(saved),"retry");
  before=paths.Creates;Apply(s=>s.Style=3);Apply(s=>s.Style=0);
  Require(paths.Creates==before+2,"tunnel transitions require native updates");
  var last=visuals[1];RemoveStair(1);RemoveStair(1);
  var empty=new SaveTape();SaveCodec.Write(empty,nextId,Stairs);
  Require(SaveCodec.Read(empty,out int next).Count==0&&next==2&&last.Disposed&&paths.Count==0&&visuals.Count==0,"deletion and empty save");
  Console.WriteLine("PASS mixed stair: create, reshape, appearance, save/load, failed edit, retry, tunnel lighting, delete. Native creates/deletes: "+paths.Creates+"/"+paths.Deletes);
 }
}
}
