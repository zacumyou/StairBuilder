using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal static class PlacementSnap {
 internal struct Line { internal Vector3 Origin,Direction; internal bool Active; }
 internal sealed class Result { internal Vector3 Position; internal readonly List<Line> Lines=new List<Line>(); }
 // An exit has no preceding segment of its own. Capture the parent frame once.
 internal static Vector3 BranchAxis(Stair parent,int point,RoutePlan.Pad deck){
  if(deck!=null)return deck.Forward;
  int segment=point>0?point-1:0;
  var axis=parent.Point(segment+1)-parent.Point(segment);
  if(parent.Points[segment].Curved)axis=CurveSpan.From(parent,segment).FlatDirection(point>0?1:0);
  axis.y=0;return axis.normalized;
 }
 internal static void Branch(Result result,Vector3 origin,Vector3 axis,bool deck,Vector3 raw,bool directions,bool rightAngle,float radius){
  result.Lines.Clear();result.Position=raw;
  if((!directions&&!rightAngle)||axis.sqrMagnitude<.0001f)return;
  var delta=raw-origin;var side=Vector3.Cross(Vector3.up,axis);
  // On a slab, a parallel exit would run along the railing. At a waypoint allow straight continuation.
  var direction=!deck&&Mathf.Abs(Vector3.Dot(delta,axis))>Mathf.Abs(Vector3.Dot(delta,side))?axis:side;
  origin.y=raw.y;
  var projected=origin+direction*Vector3.Dot(delta,direction);
  float error=(projected-raw).sqrMagnitude;
  radius=Mathf.Clamp(radius,.1f,4f);
  if(!rightAngle&&error>9*radius*radius)return;
  bool active=rightAngle||error<=radius*radius;
  if(active)result.Position=projected;
  result.Lines.Add(new Line{Origin=origin,Direction=direction,Active=active});
 }
 internal static Result Solve(Stair stair,int index,Vector3 raw,bool directions,bool alignment,bool rightAngle,float radius){
  var r=new Result{Position=raw};if(index<2||index>=stair.Points.Count)return r;
  var last=stair.Point(index-1);var axis=last-stair.Point(index-2);axis.y=0;if(axis.sqrMagnitude<.0001f)return r;axis.Normalize();
  var perpendicular=Vector3.Cross(Vector3.up,axis);radius=Mathf.Clamp(radius,.1f,4f);
  if(rightAngle)r.Position=PointSnap.RightAngle(stair,index,raw);
  var locked=r.Position-last;locked.y=0;locked=locked.sqrMagnitude>.0001f?locked.normalized:axis;
  var probe=r.Position;
  void Add(Vector3 origin,Vector3 direction,bool force=false){origin.y=raw.y;var projected=origin+direction*Vector3.Dot(probe-origin,direction);if(!force&&(projected-probe).sqrMagnitude>radius*radius*9)return;
   foreach(var line in r.Lines)if(Mathf.Abs(Vector3.Dot(line.Direction,direction))>.9999f&&Vector3.Cross(origin-line.Origin,direction).sqrMagnitude<.0001f)return;
   r.Lines.Add(new Line{Origin=origin,Direction=direction});}
  if(rightAngle)Add(last,locked,true);else if(directions){Add(last,axis);Add(last,perpendicular);}
  var first=stair.Point(1)-stair.Point(0);first.y=0;if(first.sqrMagnitude<.0001f)first=axis;first.Normalize();
  if(alignment)for(int i=0;i<stair.Points.Count;i++){if(i==index)continue;Add(stair.Point(i),first);Add(stair.Point(i),Vector3.Cross(Vector3.up,first));}
  float best=-1;int aBest=-1,bBest=-1;
  void Offer(Vector3 p,int a,int b){float distance=(p-probe).magnitude;if(distance>radius)return;if(rightAngle&&Mathf.Abs((p.x-last.x)*locked.z-(p.z-last.z)*locked.x)>.001f)return;
   float quality=(b>=0?2:1)*(1-distance/radius);if(quality<=best)return;best=quality;r.Position=p;aBest=a;bBest=b;}
  for(int i=0;i<r.Lines.Count;i++){var a=r.Lines[i];Offer(a.Origin+a.Direction*Vector3.Dot(probe-a.Origin,a.Direction),i,-1);
   for(int j=0;j<i;j++){var b=r.Lines[j];float den=a.Direction.x*b.Direction.z-a.Direction.z*b.Direction.x;if(Mathf.Abs(den)<.0001f)continue;var d=b.Origin-a.Origin;float t=(d.x*b.Direction.z-d.z*b.Direction.x)/den;Offer(a.Origin+a.Direction*t,i,j);}}
  r.Position=new Vector3(r.Position.x,raw.y,r.Position.z);
  for(int i=0;i<r.Lines.Count;i++){var line=r.Lines[i];line.Active=i==aBest||i==bBest;r.Lines[i]=line;}
  return r;
 }
}
}
