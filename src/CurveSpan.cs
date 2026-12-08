using System;
using UnityEngine;
namespace StairBuilder {
// Handles are relative to their endpoints, so ordinary translations preserve the curve.
internal sealed class CurveSpan {
 internal Vector3 A,B,C,D;internal int Segment;internal Stair Source;internal RoutePlan Profile;internal float SourceLength,WidthA,WidthB;
 internal float WidthAt(float t,float fallback)=>WidthA==0?fallback:WidthA==WidthB?WidthA:Mathf.Lerp(WidthA,WidthB,SourceFraction(t));
 internal Vector3 At(float t){float u=1-t;return A*(u*u*u)+B*(3*u*u*t)+C*(3*u*t*t)+D*(t*t*t);}
 internal Vector3 Direction(float t){float u=1-t;var v=(B-A)*(3*u*u)+(C-B)*(6*u*t)+(D-C)*(3*t*t);if(v.sqrMagnitude<1e-8f)v=At(Mathf.Min(1,t+.001f))-At(Mathf.Max(0,t-.001f));return v.sqrMagnitude<1e-8f?Vector3.forward:v.normalized;}
 internal float Length{get{float n=0;var p=A;for(int i=1;i<=128;i++){var q=At(i/128f);n+=(q-p).magnitude;p=q;}return n;}}
 internal static void SetGuide(StairPoint point,Vector3 start,Vector3 guide,Vector3 end){point.HandleOut=(guide-start)*(2f/3);point.HandleIn=(guide-end)*(2f/3);point.HandleOut.y=point.HandleIn.y=0;}
 internal static CurveSpan From(Stair s,int i){var c=new CurveSpan{A=s.Point(i),B=s.Point(i)+s.Points[i].HandleOut,C=s.Point(i+1)+s.Points[i].HandleIn,D=s.Point(i+1),Segment=i};c.LinearHeight(c.A.y,c.D.y);c.B.y+=s.Points[i].VerticalOut;c.C.y+=s.Points[i].VerticalIn;return c;}
 internal void LinearHeight(float a,float d){A.y=a;D.y=d;B.y=Mathf.Lerp(a,d,1f/3);C.y=Mathf.Lerp(a,d,2f/3);}
 internal Vector3 FlatDirection(float t){var v=Direction(t);v.y=0;return v.sqrMagnitude<1e-8f?Vector3.forward:v.normalized;}
 internal float HorizontalLength{get{float n=0;var p=A;for(int i=1;i<=128;i++){var q=At(i/128f);var d=q-p;d.y=0;n+=d.magnitude;p=q;}return n;}}
 internal bool Valid()=>Finite(A)&&Finite(B)&&Finite(C)&&Finite(D)&&HorizontalLength>1e-5f;
 internal bool Prepare(Stair style,out string error){
  error="";float height=D.y-A.y;bool vertical=Mathf.Abs(B.y-Mathf.Lerp(A.y,D.y,1f/3))>.001f||Mathf.Abs(C.y-Mathf.Lerp(A.y,D.y,2f/3))>.001f;if(Mathf.Abs(height)<.001f&&!vertical&&WidthA==WidthB)return true;
  SourceLength=HorizontalLength;
  Source=new Stair{Width=WidthA==0?style.Width:WidthA,EndWidth=WidthB,Style=style.Style,Railing=style.Railing,Ramp=style.Ramp,AutoLandings=style.AutoLandings,GroundB=new Vector3(0,height,SourceLength)};
  bool forceRamp=style.Points[Segment].ForceRamp;
  Source.Points[0].ForceRamp=forceRamp;
  if(vertical){if(!VerticalCurvePlan.Build(this,style,forceRamp,out Profile,out error))return false;Profile.SizeSegment(0,0,Vector3.zero,Source.GroundB,Source.Width,Source.FinishWidth);Source.RenderPlan=Profile;return true;}
  return RoutePlan.Build(Source,out Profile,out error);
 }
 // Native BuildCurveMatrix stores a cubic longitudinal coordinate in its w row.
 internal float SourceFraction(float t){float length=SourceLength>0?SourceLength:HorizontalLength;var b=B-A;var d=D-C;b.y=d.y=0;float u=1-t;return Mathf.Clamp01(3*u*u*t*b.magnitude/length+3*u*t*t*(1-d.magnitude/length)+t*t*t);}
 internal Vector3 SurfaceAt(float t){
  var p=At(t);if(Profile==null)return p;float z=SourceFraction(t)*SourceLength,y=Mathf.Lerp(0,D.y-A.y,SourceFraction(t));
  foreach(var run in Profile.Runs){float lo=Mathf.Min(run.A.z,run.B.z),hi=Mathf.Max(run.A.z,run.B.z);if(z>=lo-.0001f&&z<=hi+.0001f){y=Mathf.Lerp(run.A.y,run.B.y,(z-run.A.z)/(run.B.z-run.A.z));break;}}
  foreach(var pad in Profile.Pads)if(Mathf.Abs(z-pad.Center.z)<=pad.Length*.5f+.0001f){y=pad.Center.y;break;}
  p.y=A.y+y;return p;
 }
 static bool Finite(Vector3 p)=>Layout.Finite(p.x)&&Layout.Finite(p.y)&&Layout.Finite(p.z);
 internal CurveSpan Trim(float start,float end){
  if(start==0&&end==0)return this;
  float total=Length,lo=0,hi=1;if(total<=start+end+.01f)return null;
  float n=0;var p=A;for(int i=1;i<=256;i++){var q=At(i/256f);float d=(q-p).magnitude;if(n<start&&n+d>=start)lo=(i-1+(start-n)/Mathf.Max(d,1e-8f))/256f;if(n<total-end&&n+d>=total-end)hi=(i-1+(total-end-n)/Mathf.Max(d,1e-8f))/256f;n+=d;p=q;}
  Vector3 Derivative(float t){float u=1-t;return (B-A)*(3*u*u)+(C-B)*(6*u*t)+(D-C)*(3*t*t);}
  return new CurveSpan{A=At(lo),D=At(hi),B=At(lo)+Derivative(lo)*((hi-lo)/3),C=At(hi)-Derivative(hi)*((hi-lo)/3),Segment=Segment};
 }
 internal int Samples=>Math.Max(8,Math.Min(512,(int)Math.Ceiling(Length/.5f)));
}
}
