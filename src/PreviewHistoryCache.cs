namespace StairBuilder {
public partial class StairSystem {
 Visual previousPreview;Stair previousPreviewDesign;int previousPreviewRevision;
 void ClearPreviewHistory(){previousPreview?.Dispose();previousPreview=null;previousPreviewDesign=null;}
 void ReplacePreview(){
  bool reuse=previousPreview!=null&&previousPreviewRevision==geometryRevision&&SameRoute(previousPreviewDesign,Draft)&&previousPreviewDesign.SuppressedSupports.SetEquals(Draft.SuppressedSupports);
  // Build first: failures leave the currently visible geometry intact.
  var replacement=reuse?previousPreview:Renderer.Build(Draft,Stairs);
  if(reuse){previousPreview=null;previousPreviewDesign=null;}else ClearPreviewHistory();
  if(preview!=null){
   // One bounded dormant visual only; never retain all undo states.
   if(previewDesign!=null&&preview.PickVertexCount<=250000&&preview.RendererCount<=128){
    previousPreview=preview;previousPreviewDesign=previewDesign;previousPreviewRevision=previewRevision;previousPreview.Root.SetActive(false);
   }else preview.Dispose();
  }
  preview=replacement;previewDesign=Draft.Copy();previewRevision=geometryRevision;
  preview.Colors.Set(Draft.DeckColor,Draft.RailColor);preview.Root.SetActive(true);
  if(reuse){PreviewReuses++;PerformanceLog.Event("history.previewReused",Draft.Id,1);}
 }
}
}
