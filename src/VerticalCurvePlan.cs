using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
// Piecewise flights follow the vertical Bezier; each authored tread remains level.
internal static class VerticalCurvePlan {
 internal static bool Build(CurveSpan curve,Stair style,bool forceRamp,out RoutePlan plan,out string error){
  plan=new RoutePlan();error="range";float length=curve.SourceLength;if(length<.6f||length>100)return false;
  float Height(float z){float lo=0,hi=1;for(int k=0;k<22;k++){float mid=(lo+hi)*.5f;if(curve.SourceFraction(mid)<z/length)lo=mid;else hi=mid;}return curve.At((lo+hi)*.5f).y-curve.A.y;}
  int count=Math.Max(1,Mathf.CeilToInt(length/1.5f));float step=length/count;var y=new float[count+1];var rest=new bool[count];
  for(int i=0;i<=count;i++){y[i]=Height(i*step);if(!Layout.Finite(y[i])||Mathf.Abs(y[i])>30)return false;}y[0]=0;y[count]=curve.D.y-curve.A.y;
  if(style.AutoLandings)for(int i=3;i<count-1;i+=4){rest[i]=true;y[i]=y[i+1]=Height((i+.5f)*step);}
  for(int i=0;i<count;i++){
   var a=new Vector3(0,y[i],i*step);var b=new Vector3(0,y[i+1],(i+1)*step);float height=Mathf.Abs(b.y-a.y);
   if(rest[i]||height<.001f){plan.Pads.Add(new RoutePlan.Pad{SupportId=200+i,Center=(a+b)*.5f,Forward=Vector3.forward,Width=style.Width,Length=step,ConnectionDistance=step*.5f,Openings=new[]{Vector3.back,Vector3.forward}});continue;}
   var run=new RoutePlan.Run{SupportId=i,A=a.y<=b.y?a:b,B=a.y<=b.y?b:a};
   if(style.Ramp||forceRamp){if(!forceRamp&&height/step>1f/12+.00001f){error="rampSlope";return false;}run.Ramp=true;}
   else if(Layout.Solve(step,height,style.Width,out int n,out float rise,out float tread,out error)){run.Steps=n;run.Rise=rise;run.Tread=tread;plan.Steps+=n;plan.Rise+=rise*n;plan.Tread+=tread*n;}
   else if(height/step<=.17f/.6f){run.Ramp=true;plan.Gentle=true;}
   else if(Layout.FitCompactFlight(step,height,style.Width,out n,out rise,out tread)){
    run.Steps=n;run.Rise=rise;run.Tread=tread;plan.Steps+=n;plan.Rise+=rise*n;plan.Tread+=tread*n;
   }else return false;
   plan.Runs.Add(run);
  }
  if(plan.Steps>0){plan.Rise/=plan.Steps;plan.Tread/=plan.Steps;}error="";return true;
 }
}
}
