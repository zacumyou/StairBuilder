using UnityEngine;
namespace StairBuilder {
// Screen coordinates use the bottom-left origin. Retain the previous action
// while crossing a gap, even when the ray no longer hits its source mesh.
internal struct FloatingHover {
 Vector2 sample,anchor;
 float since;
 bool pending;
 internal bool Pinned;
 internal bool Update(Vector2 cursor,float now,float scale,bool eligible){
  float unit=Mathf.Max(.75f,scale);
  float delay=.2f;
  if(Pinned){
   var d=(cursor-anchor)/unit;
   if(d.sqrMagnitude>144*144)this=default;
   else if(d.sqrMagnitude<=6*6){
    pending=false;return false;
   }
   else if(d.y>3&&d.y<76&&Mathf.Abs(d.x)<55)delay=.65f;
  }
  if(!pending||(cursor-sample).sqrMagnitude>9*unit*unit){
   sample=cursor;since=now;pending=true;return false;
  }
  if(now-since<delay)return false;
  pending=false;Pinned=eligible;anchor=cursor;
  return eligible;
 }
}
}
