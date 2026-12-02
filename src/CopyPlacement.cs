namespace StairBuilder {
public partial class StairSystem {
 Stair pendingCopyDesign;
 int CommitPendingCopy(){
  if(pendingCopyDesign==null||PreviewLoading)return 0;
  if(Draft==null||MovingPoint>=0||!SameRoute(pendingCopyDesign,Draft)||!previewReady||
     !Draft.SuppressedSupports.SetEquals(pendingCopyDesign.SuppressedSupports)){pendingCopyDesign=null;return 0;}
  if(!preview.NativeReady){
   if(preview.Curves.Exists(c=>c.Error!=null)){pendingCopyDesign=null;Status="error";}return 0;
  }
  pendingCopyDesign=null;int placedId=nextId;Commit();return Draft==null?placedId:0;
 }
}
}
