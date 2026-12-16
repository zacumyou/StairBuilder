using System;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal sealed class RoutePlan {
 internal int BranchSegments;
 internal sealed class Run {internal Vector3 A,B;internal bool Ramp;internal int Steps,SupportId;internal float Rise,Tread,WidthA,WidthB;
  internal float WidthAt(float t,float fallback)=>WidthA==0?fallback:Mathf.Lerp(WidthA,WidthB,t);
 }
 internal sealed class Pad {
  internal int SupportId;internal Vector3 Center,Forward;internal float Width,Length,ConnectionDistance;internal Vector3[] Openings;
  internal float WidthDelta,PassageWidth;
  internal float WidthAt(float along)=>Width+WidthDelta*Mathf.Clamp(along/Length,-.5f,.5f);
  internal bool IsOpening(Vector3 p,Vector3 outward,float passageWidth){
   foreach(var dir in Openings){
    // A passage cuts the edge it crosses, never the parallel side rails.
    if(Vector3.Dot(outward,dir)<=.001f)continue;
    var v=p-Center;
    if(Vector3.Dot(v,dir)>0&&Mathf.Abs(Vector3.Cross(v,dir).y)<passageWidth*.5f+.04f)return true;
   }
   return false;
  }
 }
 internal readonly List<Run> Runs=new List<Run>();internal readonly List<Pad> Pads=new List<Pad>();
 internal readonly List<CurveSpan> Curves=new List<CurveSpan>();
 internal float[] NodeWidths;
 internal void SizeSegment(int firstRun,int firstPad,Vector3 a,Vector3 b,float wa,float wb){
  var axis=b-a;axis.y=0;float length2=axis.sqrMagnitude;
  float At(Vector3 p)=>length2>0?Mathf.Lerp(wa,wb,Vector3.Dot(p-a,axis)/length2):wa;
  for(int i=firstRun;i<Runs.Count;i++){var r=Runs[i];r.WidthA=At(r.A);r.WidthB=At(r.B);}
  for(int i=firstPad;i<Pads.Count;i++){var p=Pads[i];p.Width=At(p.Center);var half=p.Forward*(p.Length*.5f);p.WidthDelta=At(p.Center+half)-At(p.Center-half);p.PassageWidth=p.Width;}
 }
 internal bool Gentle;internal Vector3[] Waypoints;
 internal int Steps;internal float Rise,Tread;
 sealed class Cached {
  internal Stair Snapshot;internal RoutePlan Plan;internal string Error;internal bool Valid;
  internal bool Matches(Stair s){var a=Snapshot;if(a==null||a.FinishWidth!=s.FinishWidth||a.Width!=s.Width||a.Style!=s.Style||a.Railing!=s.Railing||a.Ramp!=s.Ramp||a.AutoLandings!=s.AutoLandings||a.Points.Count!=s.Points.Count)return false;
   for(int i=0;i<s.Points.Count;i++){var p=a.Points[i];var q=s.Points[i];if(!p.Ground.Equals(q.Ground)||p.Width!=q.Width||p.Offset!=q.Offset||p.Curved!=q.Curved||p.ForceRamp!=q.ForceRamp||p.VerticalOut!=q.VerticalOut||p.VerticalIn!=q.VerticalIn||!p.HandleOut.Equals(q.HandleOut)||!p.HandleIn.Equals(q.HandleIn))return false;}return true;
  }
 }
 static readonly ConditionalWeakTable<Stair,Cached> cache=new ConditionalWeakTable<Stair,Cached>();
 internal static bool Build(Stair s,out RoutePlan plan,out string error){
  var saved=cache.GetValue(s,_=>new Cached());
  if(!saved.Matches(s)){saved.Valid=BuildUncached(s,out saved.Plan,out saved.Error);saved.Snapshot=new Stair{EndWidth=s.EndWidth,Width=s.Width,Style=s.Style,Railing=s.Railing,Ramp=s.Ramp,AutoLandings=s.AutoLandings,Points=s.Points.ConvertAll(p=>p.Copy())};}
  plan=saved.Plan;error=saved.Error;return saved.Valid;
 }
 internal static bool BuildUncached(Stair s,out RoutePlan plan,out string error){
  plan=new RoutePlan();plan.Waypoints=new Vector3[s.Points.Count];for(int i=0;i<s.Points.Count;i++)plan.Waypoints[i]=s.Point(i);error="range";if(s.Points.Count<2||s.Points.Count>32||!WidthPolicy.Valid(s.Width)||!WidthPolicy.Valid(s.FinishWidth))return false;
  var directions=new Vector3[s.Points.Count-1];
  var junction=new bool[s.Points.Count];
  for(int i=0;i<s.Points.Count;i++){var p=s.Point(i);if(!Layout.Finite(p.x)||!Layout.Finite(p.y)||!Layout.Finite(p.z))return false;}
  for(int i=0;i<directions.Length;i++){var v=s.Point(i+1)-s.Point(i);v.y=0;if(s.Points[i].Curved){var c=CurveSpan.From(s,i);if(!c.Valid()){error="range";return false;}directions[i]=c.FlatDirection(0);}else{if(v.magnitude<.6f-.00001f||v.magnitude>100)return false;directions[i]=v.normalized;}}
  var widths=s.PointWidths();
  foreach(float width in widths)if(!WidthPolicy.Valid(width))return false;
  plan.NodeWidths=widths;
  for(int i=1;i<s.Points.Count-1;i++){
   var before=s.Points[i-1].Curved?CurveSpan.From(s,i-1).FlatDirection(1):directions[i-1];var after=directions[i];float dot=Vector3.Dot(before,after);
   if(dot<-.5f&&!s.Points[i-1].Curved&&!s.Points[i].Curved){error="turn";return false;}
   // A short straight flat extension needs no full-width turning platform.
   bool ShortFlat(int a,int b){var d=s.Point(b)-s.Point(a);return Mathf.Abs(d.y)<.001f&&new Vector2(d.x,d.z).magnitude<widths[i]+.6f;}
   if(dot>.9999f&&(ShortFlat(i-1,i)||ShortFlat(i,i+1)))continue;
   junction[i]=true;
   float extent=widths[i]*(Mathf.Abs(dot)+Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up,before),after)));
   plan.Pads.Add(new Pad{SupportId=i,Center=s.Point(i),Forward=before,PassageWidth=widths[i],ConnectionDistance=widths[i]*.5f,Width=Mathf.Max(widths[i],extent),Length=Mathf.Max(widths[i],extent),Openings=new[]{-before,after}});
  }
  for(int segment=0;segment<directions.Length;segment++){
   float wa=widths[segment],wb=widths[segment+1];
   int firstRun=plan.Runs.Count,firstPad=plan.Pads.Count;
   if(s.Points[segment].Curved){var c=CurveSpan.From(s,segment).Trim(junction[segment]?wa*.5f:0,junction[segment+1]?wb*.5f:0);if(c==null){error="landingSpace";return false;}float by=c.B.y-Mathf.Lerp(c.A.y,c.D.y,1f/3),cy=c.C.y-Mathf.Lerp(c.A.y,c.D.y,2f/3);c.LinearHeight(s.Point(segment).y,s.Point(segment+1).y);c.B.y+=by;c.C.y+=cy;c.WidthA=wa;c.WidthB=wb;if(!c.Prepare(s,out error))return false;if(c.Profile!=null){plan.Steps+=c.Profile.Steps;plan.Rise+=c.Profile.Rise*c.Profile.Steps;plan.Tread+=c.Profile.Tread*c.Profile.Steps;plan.Gentle|=c.Profile.Gentle;}plan.Curves.Add(c);continue;}
   var a=s.Point(segment);var b=s.Point(segment+1);var direction=directions[segment];
   if(junction[segment])a+=direction*(wa*.5f);
   if(junction[segment+1])b-=direction*(wb*.5f);
   float length=Vector3.Dot(b-a,direction),height=Mathf.Abs(b.y-a.y);
   // Flat connectors may simply fill the small gap between adjacent turning pads.
   if(length<(height<.001f?.001f:.6f)-.00001f){error="landingSpace";return false;}
   if(height<.001f){if(length>=.6f)plan.BranchSegments|=1<<segment;plan.Pads.Add(new Pad{SupportId=100+segment,Center=(a+b)*.5f,Forward=direction,ConnectionDistance=length*.5f,Width=s.Width,Length=length,Openings=new[]{-direction,direction}});plan.SizeSegment(firstRun,firstPad,a,b,wa,wb);continue;}
   bool forceRamp=s.Points[segment].ForceRamp;
   if(s.Ramp||forceRamp){
    int flights=s.AutoLandings?Math.Max(1,Mathf.CeilToInt(length/9f)):1;
    float travel=length-(flights-1)*1.5f;
    if(travel<=0||(!forceRamp&&height/travel>1f/12f+.00001f)){error="rampSlope";return false;}
    var origin=a.y<=b.y?a:b;var finish=a.y<=b.y?b:a;var along=finish-origin;along.y=0;along.Normalize();
    for(int k=0;k<flights;k++){
     var from=origin+along*(k*(travel/flights+1.5f))+Vector3.up*(height*k/flights);
     var to=from+along*(travel/flights)+Vector3.up*(height/flights);
     plan.Runs.Add(new Run{Ramp=true,SupportId=segment*16+k,A=from,B=to});
     if(k<flights-1)plan.Pads.Add(new Pad{SupportId=200+segment*16+k+1,Center=to+along*.75f,Forward=along,ConnectionDistance=.75f,Width=s.Width,Length=1.5f,Openings=new[]{-along,along}});
    }
    plan.SizeSegment(firstRun,firstPad,a,b,wa,wb);continue;
   }
   int count=Math.Max(1,(int)Math.Round(height/.17f));int rests=s.AutoLandings?(count-1)/15:0;
   bool insertRests=s.AutoLandings;
   float runLength=length-rests*1.5f;
   if(!Layout.Solve(runLength,height,s.Width,out int n,out float rise,out float tread,out error)){
    int candidate=Math.Max(1,(int)Math.Round(height/.17f));
    if(height<=30&&length<=100&&height/length<=.17f/.60f&&(height<.12f||runLength/candidate>.60f)){
     plan.Runs.Add(new Run{Ramp=true,SupportId=segment*16,A=a.y<=b.y?a:b,B=a.y<=b.y?b:a});
     plan.Gentle=true;plan.SizeSegment(firstRun,firstPad,a,b,wa,wb);continue;
    }
    if(!Layout.FitCompactFlight(length,height,s.Width,out n,out rise,out tread))return false;
    insertRests=false;
   }
   var low=a.y<=b.y?a:b;var high=a.y<=b.y?b:a;var forward=high-low;forward.y=0;forward.Normalize();
   int completed=0;var cursor=low;
   while(completed<n){
    int steps=insertRests?Math.Min(15,n-completed):n;
    var end=cursor+forward*(steps*tread)+Vector3.up*(steps*rise);
    plan.Runs.Add(new Run{SupportId=segment*16+completed/15,A=cursor,B=end,Steps=steps,Rise=rise,Tread=tread});completed+=steps;cursor=end;
    if(completed<n){plan.Pads.Add(new Pad{SupportId=200+segment*16+completed/15,Center=cursor+forward*.75f,Forward=forward,ConnectionDistance=.75f,Width=s.Width,Length=1.5f,Openings=new[]{-forward,forward}});cursor+=forward*1.5f;}
   }
   plan.SizeSegment(firstRun,firstPad,a,b,wa,wb);plan.Steps+=n;plan.Rise+=rise*n;plan.Tread+=tread*n;
  }
  if(plan.Steps>720){error="range";return false;}
  if(plan.Steps>0){plan.Rise/=plan.Steps;plan.Tread/=plan.Steps;}error="";return true;
 }
}
}
