using UnityEngine;

namespace StairBuilder {
internal struct CopyRotationGesture {
 Vector2 startScreen;
 float startAngle;
 internal bool Dragged { get; private set; }

 internal static int WheelSteps(float delta,float tick,ref float remainder){
  remainder+=delta/tick;
  int steps=(int)remainder;
  remainder-=steps;
  return steps;
 }
 internal void Begin(Vector2 screen,float angle){
  startScreen=screen;startAngle=angle;Dragged=false;
 }
 internal void Nudge(float degrees){
  startAngle=(startAngle+degrees)%360;
  Dragged=true; // Releasing the right button after a wheel turn is not a cancel click.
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
