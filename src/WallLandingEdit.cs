using UnityEngine;
namespace StairBuilder {
internal static class WallLandingEdit {
 internal static bool Describe(Stair s,int index,out Vector3 center,out Vector3 outward,out Vector3 across){
  center=outward=across=Vector3.zero;
  if(s==null||index<1||index+2>=s.Points.Count||s.HasCurves)return false;
  var a=s.Point(index);var b=s.Point(index+1);if(Mathf.Abs(a.y-b.y)>.001f)return false;
  across=b-a;across.y=0;if(across.sqrMagnitude<.01f)return false;across.Normalize();center=(a+b)*.5f;
  outward=Vector3.Cross(Vector3.up,across);var from=center-(s.Point(index-1)+s.Point(index+2))*.5f;from.y=0;
  if(Vector3.Dot(outward,from)<0)outward=-outward;return true;
 }
 internal static bool Resize(Stair source,int index,float distance,out Stair changed){
  changed=null;if(!Layout.Finite(distance)||Mathf.Abs(distance)>20||!Describe(source,index,out _,out var direction,out _))return false;
  var s=source.Copy();s.Points[index].Ground+=direction*distance;s.Points[index+1].Ground+=direction*distance;
  if(!RoutePlan.Build(s,out var plan,out _)||plan.Gentle)return false;
  changed=s;return true;
 }
}
}
