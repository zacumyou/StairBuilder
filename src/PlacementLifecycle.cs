namespace StairBuilder {
public partial class StairSystem {
 static bool SameLayout(Stair a,Stair b){
  if(a==null||b==null||a.FinishWidth!=b.FinishWidth||a.Width!=b.Width||a.Ramp!=b.Ramp||a.AutoLandings!=b.AutoLandings||a.Points.Count!=b.Points.Count)return false;
  for(int i=0;i<a.Points.Count;i++){
   var p=a.Points[i];var q=b.Points[i];
   if(!p.Ground.Equals(q.Ground)||p.Width!=q.Width||p.Offset!=q.Offset||p.Curved!=q.Curved||p.ForceRamp!=q.ForceRamp||p.VerticalOut!=q.VerticalOut||p.VerticalIn!=q.VerticalIn||!p.HandleOut.Equals(q.HandleOut)||!p.HandleIn.Equals(q.HandleIn))return false;
  }
  return true;
 }
 static bool SameRoute(Stair a,Stair b){
  if(!SameLayout(a,b)||a.Style!=b.Style||a.Solid!=b.Solid||a.Railing!=b.Railing)return false;
  if(a.HasCurves&&(a.DeckColor!=b.DeckColor||a.RailColor!=b.RailColor))return false;
  if(a.AddedSupports.Count!=b.AddedSupports.Count)return false;
  for(int i=0;i<a.AddedSupports.Count;i++)if(a.AddedSupports[i]!=b.AddedSupports[i])return false;
  return true;
 }
 void Commit(){
 using(var perf=PerformanceLog.Begin("commit",Draft?.Id??0,true)){try{
  if(!DetailedCanCommit||MovingPoint>=0||(copyBranches!=null&&pendingCopyDesign!=null))return;
  if(Draft.Id==0&&Stairs.Count>=10000){Status="limit";return;}
  if(!paths.Available){Status="prefabs";return;}
  int index=Draft.Id>0?Stairs.FindIndex(item=>item.Id==Draft.Id):-1;
  if(Draft.Id>0&&index<0){Status="missing";return;}
  var old=index>=0?Stairs[index]:null;
  var s=Draft.Copy();
  if(old==null)s.Id=nextId;
  var visual=preview;
  bool sameLayout=SameLayout(old,s);
  // Tunnel lights belong to the native path set. A junction edit can also change its end caps.
  bool reusePaths=sameLayout&&old.NativeContactMask>=0&&
   (old.Style==3)==(s.Style==3)&&paths.Alive(old);
  if(copyBranches!=null){
   StageCopyPaths(s);
  }else if(reusePaths){
   s.TakePathsFrom(old);
  }else{
   paths.Create(s,Stairs);
   try{if(!sameLayout)RefreshJunctions(old,s);}
   catch{paths.Delete(s);throw;}
   if(old!=null)paths.Delete(old);
  }
  if(old!=null){
   Stairs.RemoveAt(index);
   if(visuals.TryGetValue(s.Id,out var previous))previous.Dispose();
  }else nextId++;
  Stairs.Add(s);
  if(copyBranches!=null)InstallCopyBranches();
  if(GizmoHeld){GizmoCommits++;ResetGizmo();}
  ClearPreviewHistory();visuals[s.Id]=visual;preview=null;visual.Root.name="Stair Builder "+s.Id;PerformanceLog.Event("commit.previewReused",s.Id,1);Draft=null;HaveA=HaveB=false;MovingPoint=-1;
  SelectedSupport=HoverSupport=HoverPoint=-1;HoverStairId=0;
  missingPaths.Remove(s.Id);PerformanceLog.Event("commit.success",s.Id,Stairs.Count);
  ResetAutoBridge();PlayStairSound(2);Status=old==null?"created":"applied";Connection=reusePaths?paths.Connection(s):"linksPending";Mod.Log.Info("Committed stair "+s.Id+" renderers="+visual.RendererCount+" pickVertices="+visual.PickVertexCount+" width="+s.Width+" A="+s.A+" B="+s.B);
 
 }catch{perf?.Fail();throw;}}
 }
 internal void RemoveStair(int id){
  var s=Stairs.Find(x=>x.Id==id);if(s==null)return;
  bool refreshDraft=RefreshJunctions(s,null);
  if(Draft?.Id==id)Cancel();paths.Delete(s);Stairs.Remove(s);missingPaths.Remove(id);
  if(visuals.TryGetValue(id,out var visual)){visual.Dispose();visuals.Remove(id);}if(refreshDraft)Rebuild();Mod.Log.Info("Deleted whole stair "+id);
 }
}
}
