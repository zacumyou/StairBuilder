using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 sealed class TestRenderer {
  internal int FailId=-1;
  internal readonly List<int> Builds=new List<int>();
  internal IEnumerable<int> BuildSteps(Stair stair,IEnumerable<Stair> city,bool coarse,Visual picking,Action<Visual> completed){
   yield return 0;
   completed(Build(stair,city,coarse));
  }
  internal Visual Build(Stair stair,IEnumerable<Stair> city,bool coarse){
   Builds.Add(stair.Id);
   if(stair.Id==FailId)throw new InvalidOperationException("injected neighbor failure");
   Require(RoutePlan.Build(stair,out var plan,out _),"rail route");
   var rails=RailingPlan.Build(plan,stair.Width).OpenJunctions(BranchPlan.JunctionPads(stair,city));
   string Key(Vector3 p)=>p.x.ToString("R")+","+p.y.ToString("R")+","+p.z.ToString("R");
   return new Visual{Coarse=coarse,RailPlan=rails,Rails=string.Join(";",rails.Bars.Select(b=>Key(b.A)+":"+Key(b.B)))};
  }
 }
 void ConnectedCopyScenario(){
  Stair Place(Vector3 a,Vector3 b){
   Prepare(new Stair{GroundA=a,GroundB=b});Commit();return Stairs[Stairs.Count-1];
  }
  var deck=Place(new Vector3(0,5,0),new Vector3(0,5,32));
  var side=Place(new Vector3(1,5,10),new Vector3(11,0,10));
  var tail=Place(new Vector3(11,0,10),new Vector3(21,0,10));
  var opposite=Place(new Vector3(-1,5,20),new Vector3(-11,0,20));
  Place(new Vector3(1.6f,5,15),new Vector3(11,0,15)); // near, not touching
  Place(new Vector3(1,2,7),new Vector3(11,0,7)); // same edge, lower level
  var neighbor=Place(new Vector3(95,2,30),new Vector3(106,2,30)); // will touch only the copied tail
  var oldArea=neighbor.Area;var oldVisual=visuals[neighbor.Id];
  var originalArea=deck.Area;var originalRails=visuals[deck.Id].Rails;
  int count=Stairs.Count,firstId=nextId,live=paths.Count;
  Require(CollectBranches(side).Count==3&&CollectBranches(tail).Count==3,"traverse connections in both directions");
  Require(CollectBranches(neighbor)==null,"isolated stair");
  void PrepareCopy(){
   copyBranches=CollectBranches(deck);
   Require(copyBranches.Count==3,"copy reachable stairs only");
   var anchor=new Vector3(100,6,30);var pivot=new Vector3(0,0,16);
   var turn=new Quaternion(0,.70710678f,0,.70710678f);
   var relative=StairTemplate.From(deck,"copy").Create();
   Draft=relative.Copy();
   PositionCopy(relative,Draft,anchor,pivot,turn,1,p=>2,true);
   foreach(var b in copyBranches)PositionCopy(b.Design,b.Design,anchor,pivot,turn,1,p=>2,true);
   pendingCopyDesign=Draft.Copy();
   foreach(var step in BuildCopySteps(pendingCopyDesign,v=>preview=v)){}
   previewReady=true;HaveA=HaveB=true;
  }
  PrepareCopy();var discarded=copyBranches[0].Preview;
  discarded.NativeReady=false;Require(CommitPendingCopy()==0&&Stairs.Count==count,"wait for branch detail");
  Cancel();Require(discarded.Disposed&&CommitPendingCopy()==0&&paths.Count==live,"cancel whole preview");
  PrepareCopy();paths.FailId=firstId+2;
  try{CommitPendingCopy();Require(false,"expected path failure");}catch(InvalidOperationException){}
  paths.FailId=-1;
  Require(Stairs.Count==count&&paths.Count==live&&nextId==firstId&&copyBranches==null,"no partial copy on failure");
  PrepareCopy();Renderer.FailId=neighbor.Id;
  try{CommitPendingCopy();Require(false,"expected neighbor failure");}catch(InvalidOperationException){}
  Renderer.FailId=-1;
  Require(Stairs.Count==count&&paths.Count==live&&neighbor.Area==oldArea&&!oldVisual.Disposed,"preserve neighbor on failure");
  PrepareCopy();Require(CommitPendingCopy()==firstId&&CommitPendingCopy()==0,"commit once and select root");
  Require(Stairs.Count==count+4&&nextId==firstId+4,"one new id per member");
  var copied=Stairs[count];var flight=Stairs[count+1];
  Require(flight.A==new Vector3(94,7,45)&&flight.OffsetA==5&&flight.B.y==2,"shared pivot, lift and terrain");
  Require(CollectBranches(copied).Count==4&&BranchPlan.EndpointContacts(flight,copied)==1,"copy remains connected");
  Require(neighbor.NativeContactMask==1&&oldVisual.Disposed&&paths.Alive(neighbor),"update existing neighbor at destination");
  Require(deck.Area==originalArea&&visuals[deck.Id].Rails==originalRails&&paths.Alive(side)&&paths.Alive(opposite),"original unchanged");
  for(int i=count;i<Stairs.Count;i++){
   var s=Stairs[i];
   Require(paths.Alive(s)&&s.NativeContactMask==BranchPlan.ContactMask(s,Stairs),"copied pedestrian contacts");
   Require(visuals[s.Id].Rails==new TestRenderer().Build(s,Stairs,false).Rails,"copied railing openings");
  }
  Console.WriteLine("PASS connected copy, nested branches, rotation, cancellation, rollback, walking contacts and rails");
 }
 void ConnectedScenario(){
  Stair Line(float x,float z,float x2,float z2)=>new Stair{GroundA=new Vector3(x,0,z),GroundB=new Vector3(x2,0,z2)};
  int Place(Stair s){Prepare(s);Commit();return nextId-1;}
  int main=Place(Line(0,0,0,20));
  int branch=Place(Line(1,10,11,10));
  var flight=Line(11,10,21,10);flight.OffsetB=3;
  int tail=Place(flight);
  int far=Place(Line(100,10,110,10));
  int alternate=Place(Line(1,40,11,40));
  Stair Get(int id)=>Stairs.Find(s=>s.Id==id);
  void Edit(int id,Action<Stair> change){var d=Get(id).Copy();change(d);Prepare(d);Commit();}
  var remoteArea=Get(far).Area;var tailArea=Get(tail).Area;
  float LeftX(int id)=>paths.Layouts[Get(id).Area].Areas.Min(a=>Math.Min(a.A.x,a.B.x));
  void CheckCity(string phase){
   foreach(var s in Stairs){
    Require(RoutePlan.Build(s,out _,out _),"route "+phase);
    int wanted=BranchPlan.ContactMask(s,Stairs);
    Require(s.NativeContactMask==wanted,phase+" stale walking ends on #"+s.Id+": "+s.NativeContactMask+" expected "+wanted);
    var expected=new TestRenderer().Build(s,Stairs,false);
    Require(visuals[s.Id].Rails==expected.Rails,phase+" stale rails on #"+s.Id);
   }
   Require(paths.Alive(Get(far))&&Get(far).Area==remoteArea&&Get(tail).Area==tailArea,"unrelated native handles changed: "+phase);
   Require(!Renderer.Builds.Contains(far)&&!Renderer.Builds.Contains(tail),"unrelated rail rebuild: "+phase);
   Renderer.Builds.Clear();
  }
  bool BlocksExit(int id,float z){
   float edge=Get(id).A.x+Get(id).Width*.5f-.08f;
   return visuals[id].RailPlan.Bars.Any(b=>Math.Abs(b.A.x-edge)<.001f&&Math.Abs(b.B.x-edge)<.001f&&Math.Min(b.A.z,b.B.z)<=z&&Math.Max(b.A.z,b.B.z)>=z);
  }
  var open=visuals[main].Rails;
  Renderer.Builds.Clear();
  Require(Math.Abs(LeftX(branch)-.65f)<.001f,"connected walking strip reaches platform");
  Require(!BlocksExit(main,10),"branch opening blocked");
  Edit(main,s=>s.Width=2.2f);CheckCity("small widening");
  Require(!BlocksExit(main,10)&&Math.Abs(LeftX(branch)-.65f)<.001f,"small overlap still needs the inset extension");
  Edit(main,s=>s.Width=4);CheckCity("wide overlapping landing");
  Require(!BlocksExit(main,10)&&Math.Abs(LeftX(branch)-1f)<.001f,"wide flat landing should remain open without extension");
  Edit(main,s=>s.Width=1.5f);CheckCity("narrow");
  Require(Math.Abs(LeftX(branch)-1f)<.001f,"branch kept stale 35 cm strip");
  Require(BlocksExit(main,10),"narrow disconnected landing left a railing gap");
  Edit(main,s=>s.Width=2);CheckCity("restore width");
  Require(visuals[main].Rails==open,"restored width should reopen railing");
  var oldArea=Get(main).Area;var branchArea=Get(branch).Area;int live=paths.Count;
  var changed=Get(main).Copy();changed.OffsetA=changed.OffsetB=2;Prepare(changed);
  Renderer.FailId=branch;
  try{Commit();throw new Exception("neighbor failure was not exercised");}
  catch(InvalidOperationException e)when(e.Message=="injected neighbor failure"){}
  Require(Get(main).Area==oldArea&&Get(branch).Area==branchArea&&paths.Count==live&&Draft==changed,"failed neighbor preparation modified city or lost draft");
  Renderer.FailId=-1;Cancel();Renderer.Builds.Clear();
  Edit(main,s=>{s.OffsetA=2;s.OffsetB=2;});CheckCity("raise");
  Edit(main,s=>{s.OffsetA=0;s.OffsetB=0;foreach(var point in s.Points)point.Ground+=Vector3.forward*30;});CheckCity("move route");
  Require(Math.Abs(LeftX(alternate)-.65f)<.001f,"new branch missing walking strip");
  Require(!BlocksExit(main,40),"new junction blocked");
  RemoveStair(main);CheckCity("delete");Require(Math.Abs(LeftX(alternate)-1f)<.001f,"deleted platform retained walking strip");
  Edit(far,s=>s.DeckColor=0x224466);
  Require(Get(far).Area==remoteArea,"remote appearance edit rebuilt walking paths after neighboring edits");
  // Two level landings touch the same branch end. Removing just one must retain its walking extension.
  int first=Place(Line(0,0,0,20));int second=Place(Line(0,5,0,15));
  var sharedArea=Get(branch).Area;
  RemoveStair(first);
  Require(Get(branch).Area==sharedArea&&Math.Abs(LeftX(branch)-.65f)<.001f,"alternate platform contact lost");
  RemoveStair(branch);
  Require(BlocksExit(second,10),"removed side branch left a railing gap");
  Console.WriteLine("PASS connected stairs: width, height, route transfer, deletion, rail openings and unchanged remote/tail stairs");
 }
}
}
