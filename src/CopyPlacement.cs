using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 Stair pendingCopyDesign;
 sealed class CopyBranch {
  internal Stair Design;
  internal int Parent;
  internal Visual Preview;
 }
 List<CopyBranch> copyBranches;

 // Use the same junctions as the railing openings. A crossing or a nearby
 // flight is not a branch. Visit a shared flight only once, even in a cycle.
 List<CopyBranch> CollectBranches(Stair source){
  if(source.Id<=0)return null;
  var seen=new HashSet<int>{source.Id};
  var queue=new List<Stair>{source};
  var branches=new List<CopyBranch>();
  for(int i=0;i<queue.Count;i++){
   var parent=queue[i];
   foreach(var stair in Stairs){
    if(seen.Contains(stair.Id)||!BranchPlan.MayTouch(parent,stair)||BranchPlan.Shared(parent,stair).Count==0)continue;
    seen.Add(stair.Id);queue.Add(stair);
    var design=StairTemplate.From(stair,"copy").Create();
    // All designs use the selected stair's origin, never their own pivots.
    for(int p=0;p<design.Points.Count;p++)design.Points[p].Ground=stair.Point(p)-source.A;
    branches.Add(new CopyBranch{Design=design,Parent=i});
   }
  }
  return branches.Count==0?null:branches;
 }
 static void PositionCopy(Stair source,Stair target,Vector3 anchor,Vector3 pivot,Quaternion rotation,float lift,Func<Vector3,float> ground,bool settle){
  for(int i=0;i<target.Points.Count;i++){
   var p=anchor+pivot+rotation*(source.Point(i)-pivot)+Vector3.up*lift;
   var point=target.Points[i];
   float y=i==0||settle?ground(p):point.Ground.y;
   point.AtHeight(new Vector3(p.x,y,p.z),p.y);
   point.HandleOut=rotation*source.Points[i].HandleOut;
   point.HandleIn=rotation*source.Points[i].HandleIn;
  }
 }
 void ClearCopy(){
  pendingCopyDesign=null;
  if(copyBranches!=null)foreach(var branch in copyBranches)branch.Preview?.Dispose();
  copyBranches=null;
 }
 // Build the entire set against the same proposed city, on the existing
 // time-sliced preview job. No member is installed until all are ready.
 IEnumerable<int> BuildCopySteps(Stair root,Action<Visual> ready){
  var future=new List<Stair>(Stairs){root};
  foreach(var branch in copyBranches){
   var parent=branch.Parent==0?root:copyBranches[branch.Parent-1].Design;
   if(BranchPlan.Shared(parent,branch.Design).Count==0)throw new InvalidOperationException("Copied stair lost its junction");
   future.Add(branch.Design);
  }
  foreach(var branch in copyBranches)
   foreach(var step in Renderer.BuildSteps(branch.Design,future,false,null,v=>branch.Preview=v))yield return step;
  foreach(var step in Renderer.BuildSteps(root,future,false,null,ready))yield return step;
 }
 void StageCopyPaths(Stair root){
  var additions=new List<Stair>{root};
  foreach(var branch in copyBranches){
   branch.Design.Id=root.Id+additions.Count;
   additions.Add(branch.Design);
  }
  var future=new List<Stair>(Stairs);future.AddRange(additions);
  int created=0;
  try{
   foreach(var stair in additions){paths.Create(stair,future);created++;}
   UpdateConnectedStairs(null,root,additions);
  }catch{
   for(int i=0;i<created;i++)paths.Delete(additions[i]);
   throw;
  }
 }
 void InstallCopyBranches(){
  foreach(var branch in copyBranches){
   int id=branch.Design.Id;
   branch.Preview.Root.name="Stair Builder "+id;
   visuals[id]=branch.Preview;
   Stairs.Add(branch.Design);nextId++;
  }
  Mod.Log.Info("Copied "+copyBranches.Count+" connected stair branches");
  copyBranches=null;
 }
 int CommitPendingCopy(){
  if(pendingCopyDesign==null||PreviewLoading)return 0;
  if(Draft==null||MovingPoint>=0||!SameRoute(pendingCopyDesign,Draft)||!previewReady||
     !Draft.SuppressedSupports.SetEquals(pendingCopyDesign.SuppressedSupports)){
   if(copyBranches!=null){var reason=Status;Cancel();Status=reason;}
   else pendingCopyDesign=null;
   return 0;
  }
  if(copyBranches!=null){
   if(Stairs.Count+1+copyBranches.Count>10000){Cancel();Status="limit";return 0;}
   if(preview.Curves.Exists(c=>c.Error!=null)||copyBranches.Exists(b=>b.Preview.Curves.Exists(c=>c.Error!=null))){
    Cancel();Status="error";return 0;
   }
   if(!preview.NativeReady||copyBranches.Exists(b=>!b.Preview.NativeReady))return 0;
   if(!paths.Available){Cancel();Status="prefabs";return 0;}
  }else if(!preview.NativeReady){
   if(preview.Curves.Exists(c=>c.Error!=null)){pendingCopyDesign=null;Status="error";}return 0;
  }
  pendingCopyDesign=null;int placedId=nextId;
  try{Commit();}finally{if(copyBranches!=null)Cancel();}
  return Draft==null&&nextId>placedId?placedId:0;
 }
}
}
