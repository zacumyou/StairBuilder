using System.Collections.Generic;
namespace StairBuilder {
public partial class StairSystem {
 sealed class JunctionUpdate {
  internal Stair Owner,NewPaths;
  internal Visual NewVisual;
 }
 static bool OpeningsChanged(Stair owner,Stair before,Stair after){
  bool oldNear=BranchPlan.MayTouch(owner,before),newNear=BranchPlan.MayTouch(owner,after);
  return OpeningsChanged(owner,before,after,oldNear,newNear);
 }
 static bool OpeningsChanged(Stair owner,Stair before,Stair after,bool oldNear,bool newNear){
  if(!oldNear&&!newNear)return false;
  var oldPads=new List<RoutePlan.Pad>();var newPads=new List<RoutePlan.Pad>();
  if(oldNear)BranchPlan.AddOpenings(owner,before,oldPads);
  if(newNear)BranchPlan.AddOpenings(owner,after,newPads);
  if(oldPads.Count!=newPads.Count)return true;
  for(int i=0;i<oldPads.Count;i++){
   var a=oldPads[i];var b=newPads[i];
   if(!a.Center.Equals(b.Center)||!a.Forward.Equals(b.Forward)||a.WidthDelta!=b.WidthDelta||a.Width!=b.Width||a.Length!=b.Length)return true;
  }
  return false;
 }
 // Stage against the proposed city. Failure in any neighbor leaves the installed city intact.
 bool RefreshJunctions(Stair before,Stair after){
  using(var perf=PerformanceLog.Begin("junction.refresh",(after??before).Id,false)){
   try{return UpdateConnectedStairs(before,after);}catch{perf?.Fail();throw;}
  }
 }
 bool UpdateConnectedStairs(Stair before,Stair after,List<Stair> additions=null){
  var future=new List<Stair>(Stairs);
  if(before!=null)future.Remove(before);
  if(additions!=null)future.AddRange(additions);
  else if(after!=null)future.Add(after);
  var updates=new List<JunctionUpdate>();
  bool editingAnother=after==null&&Draft!=null&&Draft.Id!=before.Id;
  bool refreshDraft=editingAnother&&OpeningsChanged(Draft,before,null);
  try{
   foreach(var neighbor in Stairs){
    bool oldNear=BranchPlan.MayTouch(neighbor,before);
    int oldEnds=oldNear?BranchPlan.EndpointContacts(neighbor,before):0,newEnds=0;
    bool railChanged=false;
    if(additions==null){
     bool newNear=BranchPlan.MayTouch(neighbor,after);
     if(!oldNear&&!newNear)continue;
     if(newNear)newEnds=BranchPlan.EndpointContacts(neighbor,after);
     railChanged=OpeningsChanged(neighbor,before,after,oldNear,newNear);
    }else foreach(var added in additions){
     if(!BranchPlan.MayTouch(neighbor,added))continue;
     newEnds|=BranchPlan.EndpointContacts(neighbor,added);
     railChanged|=OpeningsChanged(neighbor,null,added,false,true);
    }
    bool pathsChanged=(oldEnds!=newEnds||(neighbor.NativeContactMask<0&&(oldEnds|newEnds)!=0))&&
     neighbor.NativeContactMask!=BranchPlan.ContactMask(neighbor,future);
    if(!pathsChanged&&!railChanged)continue;
    var update=new JunctionUpdate{Owner=neighbor};updates.Add(update);
    if(pathsChanged){
     var replacement=neighbor.Copy();
     paths.Create(replacement,future);
     update.NewPaths=replacement;
    }
    if(railChanged){
     bool coarse=visuals.TryGetValue(neighbor.Id,out var resident)&&resident.Coarse;
     update.NewVisual=Renderer.Build(neighbor,future,coarse);
    }
   }
  }catch{
   foreach(var update in updates){
    if(update.NewPaths!=null)paths.Delete(update.NewPaths);
    update.NewVisual?.Dispose();
   }
   throw;
  }
  foreach(var update in updates){
   var owner=update.Owner;
   if(update.NewPaths!=null){
    paths.Delete(owner);
    owner.TakePathsFrom(update.NewPaths);
    missingPaths.Remove(owner.Id);
   }
   if(update.NewVisual!=null){
    if(visuals.TryGetValue(owner.Id,out var old))old.Dispose();
    visuals[owner.Id]=update.NewVisual;
    if(Draft?.Id==owner.Id)update.NewVisual.Root.SetActive(false);
   }
  }
  if(!editingAnother||refreshDraft)geometryRevision++;
  else if(OpeningsChanged(previousPreviewDesign,before,after))ClearPreviewHistory();
  return refreshDraft;
 }
}
}
