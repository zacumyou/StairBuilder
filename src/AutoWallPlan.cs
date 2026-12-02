using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal static class AutoWallPlan {
 internal static List<AutoBridgePlan.Proposal> Build(Stair style,Vector3 start,Vector3 end,Vector3 normal,AutoBridgePlan.Scene scene,int preference,out string error,Action<string> report=null,int only=-1,bool deferSupports=false){
  var results=new List<AutoBridgePlan.Proposal>();error="aiWallRange";
  if(scene.Overflow)report?.Invoke("wall advisory: partial scene scan");
  normal.y=0;if(normal.sqrMagnitude<.01f)return results;normal.Normalize();
  float height=Mathf.Abs(end.y-start.y);var drift=end-start;drift.y=0;
  if(!Layout.Finite(height)||height<2||height>44||drift.magnitude>40||Mathf.Abs(Vector3.Dot(drift,normal))>1.5f)return results;
  int flights=Math.Max(2,Mathf.CeilToInt(height/3.2f));if(flights%2!=0)flights++;if(flights>14)return results;
  var low=start.y<end.y?start:end;var high=start.y<end.y?end:start;
  float rise=height/flights;int steps=Math.Max(1,(int)Math.Round(rise/.17f));
  int index=0;
  foreach(int sign in new[]{1,-1})foreach(float tread in new[]{.30f,.36f,.42f}){
   if(only>=0&&index++!=only)continue;
   float length=steps*tread+style.MaxWidth;
   float offset=Mathf.Max(.6f,style.MaxWidth*.5f+.08f),spacing=style.MaxWidth+.08f;
   var along=Vector3.Cross(Vector3.up,normal)*sign;
   var s=new Stair{Width=style.Width,EndWidth=style.EndWidth,Style=style.Style,Railing=style.Railing,DeckColor=style.DeckColor,RailColor=style.RailColor,AutoLandings=false};s.Points.Clear();
   void Add(Vector3 p){float y=scene.Terrain(p);var point=new StairPoint();point.AtHeight(new Vector3(p.x,y,p.z),p.y);s.Points.Add(point);}
   Add(low);Add(low+normal*offset);
   for(int i=0;i<flights;i++){
    var p=Vector3.Lerp(low,high,(i+1)/(float)flights)+along*(i%2==0?length:0)+normal*(offset+(i%2)*spacing);
    Add(p);if(i<flights-1)Add(p+normal*(i%2==0?spacing:-spacing));
   }
   Add(high);if(start.y>end.y)s.Points.Reverse();
   if(!RoutePlan.Build(s,out var route,out var why)){report?.Invoke("wall side="+sign+" rejected layout="+why);continue;}
   float score=0;bool near=false,blocked=false;string reason="";
   foreach(var run in route.Runs)if(!AutoBridgePlan.Clear(run.A,run.B,Mathf.Max(run.WidthA,run.WidthB),scene,3,ref score,ref near,out reason)){blocked=true;break;}
   if(!blocked)foreach(var pad in route.Pads)if(!AutoBridgePlan.Clear(pad.Center-pad.Forward*pad.Length*.5f,pad.Center+pad.Forward*pad.Length*.5f,pad.Width+Mathf.Abs(pad.WidthDelta)*.5f,scene,3,ref score,ref near,out reason)){blocked=true;break;}
   if(blocked){report?.Invoke("wall side="+sign+" rejected "+reason);continue;}
   // Wall stairs retain landings/rails, but never generate full-height ground piers.
   if(!deferSupports)foreach(var pier in SupportPlan.Build(route,s.Width,scene.Terrain,null,s.Style>=4,s.Style,s.Ramp,s))s.SuppressedSupports.Add(pier.Key);
   float travel=0;for(int i=1;i<s.Points.Count;i++)travel+=(s.Point(i)-s.Point(i-1)).magnitude;
   score+=travel+(preference!=0&&sign!=preference?10000:0);
   results.Add(new AutoBridgePlan.Proposal{Stair=s,Score=score,Deck=high.y,Side=sign,NearBuildings=near});
   report?.Invoke("wall side="+sign+" accepted flights="+flights+" points="+s.Points.Count+" tread="+tread);
  }
  results.Sort((a,b)=>a.Score.CompareTo(b.Score));error=results.Count>0?"":"aiNoRoute";return results;
 }
}
}
