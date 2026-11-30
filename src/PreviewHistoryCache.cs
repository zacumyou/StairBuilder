namespace StairBuilder {
public partial class StairSystem {
 Visual previousPreview;Stair previousPreviewDesign;int previousPreviewRevision;
 void ClearPreviewHistory(){previousPreview?.Dispose();previousPreview=null;previousPreviewDesign=null;}
 bool ReplacePreview(){
  bool reuse=previousPreview!=null&&previousPreviewRevision==geometryRevision&&SameRoute(previousPreviewDesign,Draft)&&previousPreviewDesign.SuppressedSupports.SetEquals(Draft.SuppressedSupports);
  // Build first: failures leave the currently visible geometry intact.
  if(!reuse){BeginPreviewJob();return false;}
  CancelPreviewJob();var replacement=previousPreview;
  if(reuse){previousPreview=null;previousPreviewDesign=null;}else ClearPreviewHistory();
  AdoptPreview(replacement,Draft,reuse);return true;
 }
 void AdoptPreview(Visual replacement,Stair design,bool reuse){
  if(preview!=null){
   // One bounded dormant visual only; never retain all undo states.
   if(previewDesign!=null&&preview.PickVertexCount<=250000&&preview.RendererCount<=128){
    previousPreview=preview;previousPreviewDesign=previewDesign;previousPreviewRevision=previewRevision;previousPreview.Root.SetActive(false);
   }else preview.Dispose();
  }
  preview=replacement;previewDesign=design.Copy();previewRevision=geometryRevision;
  preview.Colors.Set(Draft.DeckColor,Draft.RailColor);preview.Root.SetActive(true);
  if(reuse){PreviewReuses++;PerformanceLog.Event("history.previewReused",Draft.Id,1);}
 }
}
}
