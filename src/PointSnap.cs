using UnityEngine;
namespace StairBuilder {
internal static class PointSnap {
 // Orthogonal snap chooses the closest axis, including straight continuation.
 internal static Vector3 RightAngle(Stair stair,int index,Vector3 cursor){
  if(index<2||index>=stair.Points.Count)return cursor;
  var previous=stair.Point(index-1);var before=previous-stair.Point(index-2);before.y=0;
  if(before.sqrMagnitude<.0001f)return cursor;
  var perpendicular=Vector3.Cross(Vector3.up,before.normalized);
  var axis=before.normalized;var delta=cursor-previous;
  var direction=Mathf.Abs(Vector3.Dot(delta,axis))>=Mathf.Abs(Vector3.Dot(delta,perpendicular))?axis:perpendicular;
  var result=previous+direction*Vector3.Dot(delta,direction);
  result.y=cursor.y;return result;
 }
}
}
