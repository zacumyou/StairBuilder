using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 IEnumerator<int> previewJob;Visual pendingPreview;Stair pendingPreviewDesign;int pendingPreviewRevision;double previewMaxSlice;System.Diagnostics.Stopwatch previewTimer;
 internal string PreviewLoadingAnchor {
  get {if((!PreviewLoading&&!AiLoading)||Draft==null||Camera.main==null)return "";Vector3 center;
   if(aiMode&&aiPicked&&Draft.Points.Count<=2)center=(aiStart+aiEnd)*.5f;
   else {var min=Draft.A;var max=min;foreach(var p in Draft.Points){var position=p.Ground+Vector3.up*p.Offset;min=Vector3.Min(min,position);max=Vector3.Max(max,position);}center=(min+max)*.5f;}
   var v=Camera.main.WorldToViewportPoint(center);return v.z>0?(v.x*100).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+","+((1-v.y)*100).ToString("F2",System.Globalization.CultureInfo.InvariantCulture):"";
  }
 }
 internal bool PreviewLoading=>previewJob!=null;
 void CancelPreviewJob(){previewJob?.Dispose();previewJob=null;pendingPreview?.Dispose();pendingPreview=null;pendingPreviewDesign=null;}
 void BeginPreviewJob(){
  CancelPreviewJob();pendingPreviewDesign=Draft.Copy();pendingPreviewRevision=geometryRevision;previewReady=false;
  previewTimer=System.Diagnostics.Stopwatch.StartNew();previewMaxSlice=0;
  previewJob=copyBranches!=null
   ?BuildCopySteps(pendingPreviewDesign,v=>pendingPreview=v).GetEnumerator()
   :Renderer.BuildSteps(pendingPreviewDesign,new List<Stair>(Stairs),false,null,v=>pendingPreview=v).GetEnumerator();
 }
 void TickPreviewJob(long deadline){
  if(previewJob==null||System.Diagnostics.Stopwatch.GetTimestamp()>=deadline)return;
  if(Draft==null||MovingPoint>=0||geometryRevision!=pendingPreviewRevision||!SameRoute(pendingPreviewDesign,Draft)||!pendingPreviewDesign.SuppressedSupports.SetEquals(Draft.SuppressedSupports)){StopAiPreparation();return;}
  var slice=System.Diagnostics.Stopwatch.StartNew();
  try{
   bool more=true;int work=0;using(PerformanceLog.Begin("preview.slice",Draft.Id))while(more&&work++<128&&System.Diagnostics.Stopwatch.GetTimestamp()<deadline)more=previewJob.MoveNext();
   previewMaxSlice=Math.Max(previewMaxSlice,slice.Elapsed.TotalMilliseconds);
   if(more)return;
   previewJob.Dispose();previewJob=null;if(pendingPreview==null)throw new InvalidOperationException("Preview job completed without result");
   ClearPreviewHistory();AdoptPreview(pendingPreview,pendingPreviewDesign,false);pendingPreview=null;pendingPreviewDesign=null;
   previewReady=true;if(aiMode){aiLight?.Visible(false);if(!appearanceView)ShowAiFallback();}RecordEdit();Status=aiMode?"aiReview":"adjust";
   if(Draft.Id>0&&visuals.TryGetValue(Draft.Id,out var original))original.Root.SetActive(false);
   Mod.Log.Info("Preview.ready totalMs="+previewTimer.ElapsedMilliseconds+" maxSliceMs="+previewMaxSlice.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
  }catch(Exception e){CancelPreviewJob();previewReady=false;aiCommitRequested=false;if(aiMode)ShowAiFallback();Status=e is ImportedAssetException?"assets":"error";Mod.Log.Warn("Preview.failed "+e);}
 }
}
}
