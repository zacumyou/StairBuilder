namespace StairBuilder {
public partial class StairSystem {
 readonly EditHistory editHistory=new EditHistory();Stair historyOwner,pendingAddedPoint;bool restoringHistory;
 bool HistoryReady=>curveHandle<0&&Draft!=null&&HaveA&&HaveB&&MovingPoint<0&&!DraggingWidth&&!GizmoHeld&&!GroupPlacement;
 internal bool CanUndo=>HistoryReady&&historyOwner==Draft&&editHistory.CanUndo;
 internal bool CanRedo=>HistoryReady&&historyOwner==Draft&&editHistory.CanRedo;
 void RecordEdit(){
  if(!HistoryReady||restoringHistory)return;
  if(historyOwner!=Draft){editHistory.Clear();historyOwner=Draft;}
  editHistory.Record(Draft);
 }
 void RestoreEdit(Stair state){
  if(state==null)return;restoringHistory=true;
  try{Draft=state;historyOwner=Draft;Width=Draft.Width;HaveA=HaveB=true;ActivePoint=UnityEngine.Mathf.Clamp(ActivePoint,0,Draft.Points.Count-1);MovingPoint=-1;
   beforePointMove=null;pendingAddedPoint=null;anchorPointMove=false;DraggingPoint=false;dragCandidate=-1;SelectedSupport=HoverSupport=HoverPoint=-1;placementHeight=null;snapGuide=null;Rebuild();
  }finally{restoringHistory=false;}
 }
 bool CancelAddedPoint(){if(pendingAddedPoint==null)return false;RestoreEdit(pendingAddedPoint);return true;}
 void UndoEdit(){if(CanUndo){RestoreEdit(editHistory.Undo());PlayStairSound(5);}}
 void RedoEdit(){if(CanRedo){RestoreEdit(editHistory.Redo());PlayStairSound(5);}}
}
}
