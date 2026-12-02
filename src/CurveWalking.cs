using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal sealed class WalkingTopologyException:InvalidOperationException {internal WalkingTopologyException(string message):base(message){}}
// One corridor polygon, not one native area/location per curve sample.
internal static class CurveWalking {
 internal static WalkingPlan Build(RoutePlan plan,float width){
  var center=new List<Vector3>();
  var widths=new List<float>();
  void Add(Vector3 p,float w){p+=Vector3.up*WalkProfile.Clearance;if(center.Count==0||(center[center.Count-1]-p).sqrMagnitude>1e-8f){center.Add(p);widths.Add(w);}}
  for(int segment=0;segment<plan.Waypoints.Length-1;segment++){
   var start=plan.Waypoints[segment];var end=plan.Waypoints[segment+1];float wa=plan.NodeWidths?[segment]??width,wb=plan.NodeWidths?[segment+1]??width;Add(start,wa);
   var curve=plan.Curves.Find(c=>c.Segment==segment);
   if(curve!=null){int n=Math.Min(128,curve.Samples);for(int i=0;i<=n;i++)Add(curve.SurfaceAt(i/(float)n),curve.WidthAt(i/(float)n,width));}
   else {
    var points=new List<(Vector3 p,float w)>();foreach(var run in plan.Runs)if(run.SupportId/16==segment){points.Add((run.A,run.WidthAt(0,width)));points.Add((run.B,run.WidthAt(1,width)));}
    foreach(var pad in plan.Pads)if(pad.SupportId==100+segment){var half=pad.Forward*(pad.Length*.5f);points.Add((pad.Center-half,pad.Width-pad.WidthDelta*.5f));points.Add((pad.Center+half,pad.Width+pad.WidthDelta*.5f));}
    var axis=end-start;axis.y=0;points.Sort((a,b)=>Vector3.Dot(a.p-start,axis).CompareTo(Vector3.Dot(b.p-start,axis)));foreach(var p in points)Add(p.p,p.w);
   }
   Add(end,wb);
  }
  if(center.Count<2)throw new WalkingTopologyException("Walking corridor has no length");
  int count=center.Count;var left=new Vector3[count];var right=new Vector3[count];
  Vector3 Side(Vector3 d){d.y=0;if(d.sqrMagnitude<1e-8f)throw new WalkingTopologyException("Walking corridor has a vertical or collapsed section");return Vector3.Cross(Vector3.up,d.normalized);}
  for(int i=0;i<count;i++){
   var before=Side(i==0?center[1]-center[0]:center[i]-center[i-1]);var after=Side(i==count-1?center[i]-center[i-1]:center[i+1]-center[i]);var sum=before+after;
   if(sum.sqrMagnitude<.001f)throw new WalkingTopologyException("Walking corridor reverses at a point");
   var side=sum.normalized;float denominator=Vector3.Dot(side,after);if(denominator<.1f)throw new WalkingTopologyException("Walking corridor corner overlaps itself");
   var offset=side*((widths[i]*.5f-.30f)/denominator);left[i]=center[i]-offset;right[i]=center[i]+offset;
  }
  // Retain both sides together; 5 cm 3D tolerance preserves slope/landing changes.
  var keep=new bool[count];keep[0]=keep[count-1]=true;
  float Distance(Vector3 p,Vector3 a,Vector3 b){var d=b-a;float t=d.sqrMagnitude<1e-10f?0:Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);return (p-a-d*t).magnitude;}
  void Simplify(int a,int b){if(b-a<=1)return;int at=-1;float error=.05f;for(int i=a+1;i<b;i++){float e=Mathf.Max(Distance(left[i],left[a],left[b]),Distance(right[i],right[a],right[b]));if(e>error){error=e;at=i;}}if(at<0)return;keep[at]=true;Simplify(a,at);Simplify(at,b);}
  Simplify(0,count-1);var outline=new List<Vector3>();for(int i=0;i<count;i++)if(keep[i])outline.Add(left[i]);for(int i=count-1;i>=0;i--)if(keep[i])outline.Add(right[i]);
  if(!Simple(outline))throw new WalkingTopologyException("Walking corridor overlaps itself; adjust the curve or width");
  var result=new WalkingPlan();result.Areas.Add(new WalkingPlan.Strip{A=center[0],B=center[count-1],Width=width,Outline=outline.ToArray()});return result;
 }
 internal static bool Simple(IList<Vector3> p){
  float Cross(Vector3 a,Vector3 b,Vector3 c)=>(b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
  bool On(Vector3 a,Vector3 b,Vector3 q)=>Mathf.Abs(Cross(a,b,q))<1e-6f&&q.x>=Mathf.Min(a.x,b.x)-1e-6f&&q.x<=Mathf.Max(a.x,b.x)+1e-6f&&q.z>=Mathf.Min(a.z,b.z)-1e-6f&&q.z<=Mathf.Max(a.z,b.z)+1e-6f;
  for(int i=0;i<p.Count;i++)for(int j=i+1;j<p.Count;j++){int ni=(i+1)%p.Count,nj=(j+1)%p.Count;if(ni==j||nj==i)continue;float a=Cross(p[i],p[ni],p[j]),b=Cross(p[i],p[ni],p[nj]),c=Cross(p[j],p[nj],p[i]),d=Cross(p[j],p[nj],p[ni]);if((a*b<0&&c*d<0)||On(p[i],p[ni],p[j])||On(p[i],p[ni],p[nj])||On(p[j],p[nj],p[i])||On(p[j],p[nj],p[ni]))return false;}
  return p.Count>=4;
 }
}
}
