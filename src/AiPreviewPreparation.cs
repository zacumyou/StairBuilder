namespace StairBuilder {
 public partial class StairSystem {
  AiRoutePreview aiLight;
  bool aiRouteValid,aiCommitRequested,aiPrefabsAvailable;
  readonly System.Diagnostics.Stopwatch aiPreviewLatency=new System.Diagnostics.Stopwatch();
  // Restore the last accepted design and its proposal controls if a replacement scan is cancelled.
  System.Action restoreAiChoice;
  void RememberAiChoice(){
   var design=Draft.Copy();var choices=aiProposals;var scene=aiScene;
   var start=aiStart;var end=aiEnd;var wall=aiWall;var normal=aiWallNormal;
   var clearance=aiClearance;int preference=aiPreference,kind=aiKind,index=aiIndex;
   restoreAiChoice=()=>{
    Draft=design.Copy();Width=Draft.Width;aiProposals=choices;aiIndex=index;aiScene=scene;
    aiStart=start;aiEnd=end;aiWall=wall;aiWallNormal=normal;aiClearance=clearance;
    aiPreference=preference;aiKind=kind;aiError="";RebuildAiPreview();
   };
  }
  bool AiRouteReady=>aiMode&&aiRouteValid&&!AiLoading&&aiDrag<0&&aiLandingDrag<0&&HaveA&&HaveB&&Draft!=null;
  bool AiCanRequest=>AiRouteReady&&aiPrefabsAvailable&&(Draft.Id>0||Stairs.Count<10000)&&!aiCommitRequested&&aiProposals.Count>0;
  bool AiDetailMatches=>preview!=null&&previewRevision==geometryRevision&&SameRoute(previewDesign,Draft)&&previewDesign.SuppressedSupports.SetEquals(Draft.SuppressedSupports);

  void ClearAiPreview(){
   restoreAiChoice=null;aiPreviewLatency.Reset();aiLight?.Dispose();aiLight=null;aiRouteValid=false;aiCommitRequested=false;
  }
  void StopAiPreparation(){aiCommitRequested=false;CancelPreviewJob();}
  void HideAiPreview(){aiLight?.Visible(false);preview?.Root.SetActive(false);}
  void ShowAiFallback(){
   preview?.Root.SetActive(false);
   if(aiRouteValid)aiLight?.Visible(true);
  }
  void RebuildAiPreview(){
   StopAiPreparation();aiRouteValid=false;HideAiPreview();
   if(!RoutePlan.Build(Draft,out var route,out var reason)){Status=reason;return;}
   if(aiLight==null)aiLight=new AiRoutePreview();
   aiLight.Show(route,Draft);aiRouteValid=true;RecordEdit();Status="aiReview";
   RememberAiChoice();aiPrefabsAvailable=paths.Available;
   ShowAiView();
   if(!aiPrefabsAvailable)Status="prefabs";else if(Draft.Id==0&&Stairs.Count>=10000)Status="limit";
   if(aiPreviewLatency.IsRunning){
    aiPreviewLatency.Stop();
    Mod.Log.Info("AI.routePreview readyMs="+aiPreviewLatency.ElapsedMilliseconds);
   }
  }
  void ShowAiView(){
   if(appearanceView)EnsureAiDetail();
   else{
    ShowAiFallback();previewReady=AiDetailMatches;
   }
  }
  void EnsureAiDetail(){
   if(AiDetailMatches){
    previewReady=true;preview.Colors.Set(Draft.DeckColor,Draft.RailColor);
    if(appearanceView){aiLight.Visible(false);preview.Root.SetActive(true);}
   }else if(!PreviewLoading)BeginPreviewJob();
  }
  void RequestAiCommit(){
   if(!AiCanRequest)return;
   if(Draft.Id==0&&Stairs.Count>=10000){Status="limit";return;}
   if(!paths.Available){Status="prefabs";return;}
   EnsureAiDetail();
   if(AiDetailMatches&&DetailedCanCommit){
    preview.Root.SetActive(true);
    try{Commit();}catch{if(aiMode&&Draft!=null&&!appearanceView)ShowAiFallback();throw;}
   }else aiCommitRequested=true;
  }
 }
}
