using UnityEngine;

namespace StairBuilder {
internal struct CopyRotationGesture {
 Vector2 startScreen;
 float startAngle;
 internal bool Dragged { get; private set; }

 internal void Begin(Vector2 screen,float angle){
  startScreen=screen;startAngle=angle;Dragged=false;
 }
 internal bool Sample(Vector2 screen,Vector3? hit,bool follow,ref Vector3 position,ref float angle){
  var delta=screen-startScreen;
  if(!Dragged)Dragged=follow?delta.sqrMagnitude>=16:Mathf.Abs(delta.x)>=4;
  if(!Dragged)return false;
  float nextAngle=(startAngle+delta.x*.5f)%360;
  var next=position;
  if(follow&&hit.HasValue)next=hit.Value;
  if(next==position&&nextAngle==angle)return false;
  position=next;angle=nextAngle;return true;
 }
}
}
