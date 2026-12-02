using System;
using System.Linq;
using StairBuilder;
using UnityEngine;

// Offline experiment only. Marker positions are hypothetical; the area outline comes from the mod.
static class WideAccessSimulation {
 static void Require(bool value,string message){if(!value)throw new Exception("Wide access: "+message);}
 static WalkingPlan.Strip Corridor(Stair stair){
  Require(RoutePlan.Build(stair,out var plan,out var error),"invalid route "+error);
  return WalkingPlan.BuildConnected(plan,stair,0).Areas.Single();
 }
 static Vector3[] Samples(Vector3 left,Vector3 right,bool multiple){
  float width=Vector3.Distance(left,right)+.6f;
  int count=!multiple||width<=8.001f?1:width<=24.001f?3:5;
  return Enumerable.Range(0,count).Select(i=>Vector3.Lerp(left,right,(i+.5f)/count)).ToArray();
 }
 // A rectangular walking area has two triangles sharing one diagonal. The native
 // area lane connects their centroids through the diagonal midpoint (collinear here).
 // The sidewalk at each end runs parallel to the mouth 2 m outside it. All its
 // marker connections are assumed valid. Costs are walking distance in metres.
 static (int used,float mean,float max,int[] histogram) Routes(Vector3[] quad,bool multiple,bool mirror,bool singleFeed){
  Vector3 a=quad[0],b=quad[1],c=quad[2],d=quad[3];
  var entry=Samples(a,b,multiple);var exit=Samples(d,c,multiple);
  var axisStart=mirror?(a+b+d)/3:(a+b+c)/3;
  var axisEnd=mirror?(b+c+d)/3:(a+c+d)/3;
  var axis=axisEnd-axisStart;
  Vector3 Attach(Vector3 marker,bool start){
   float t=Vector3.Dot(marker-axisStart,axis)/axis.sqrMagnitude;
   return axisStart+axis*Mathf.Clamp(t,start?0:.51f,start?.49f:1);
  }
  var entryLane=entry.Select(p=>Attach(p,true)).ToArray();
  var exitLane=exit.Select(p=>Attach(p,false)).ToArray();
  int[] counts=new int[entry.Length];float total=0,max=0;
  const int trips=301;
  for(int trip=0;trip<trips;trip++){
   float f=trip/(float)(trips-1);
   var from=Vector3.Lerp(a,b,singleFeed?0:f);var to=Vector3.Lerp(d,c,f);
   float best=float.PositiveInfinity;int chosen=-1;
   for(int i=0;i<entry.Length;i++)for(int j=0;j<exit.Length;j++){
    float distance=Vector3.Distance(from,entry[i])+2+Vector3.Distance(entry[i],entryLane[i])
     +Vector3.Distance(entryLane[i],exitLane[j])+Vector3.Distance(exitLane[j],exit[j])
     +2+Vector3.Distance(exit[j],to);
    if(distance<best){best=distance;chosen=i;}
   }
   float lateral=Vector3.Distance(from,entry[chosen]);
   counts[chosen]++;total+=lateral;max=Mathf.Max(max,lateral);
  }
  return (counts.Count(n=>n>0),total/trips,max,counts);
 }
 internal static void Run(){
  foreach(float width in new[]{4f,8f,16f,24f,32f}){
   var stair=new Stair{Width=width,AutoLandings=false,GroundB=new Vector3(0,2.04f,6)};
   var strip=Corridor(stair);
   var side=Vector3.Cross(Vector3.up,strip.B-strip.A).normalized*(strip.Width*.5f-.30f);
   var quad=new[]{strip.A-side,strip.A+side,strip.B+side,strip.B-side};
   var before=Routes(quad,false,false,false);var after=Routes(quad,true,false,false);
   var reverse=Routes(quad,true,true,false);var oneSide=Routes(quad,true,false,true);
   Require(Mathf.Abs(reverse.mean-after.mean)<.01f&&reverse.used==after.used,"diagonal bias");
   Require(before.used==1&&after.used==Samples(quad[0],quad[1],true).Length,"distinct entrances");
   Require(after.used==1?before.mean==after.mean:after.mean<before.mean,"approach detour");
   Require(oneSide.used==1,"single feeder should concentrate entries in this layout");
   Console.WriteLine($"Wide access {width}m (301 trips): used {before.used}->{after.used}, entry counts [{string.Join(",",after.histogram)}], mean lateral {before.mean:F2}->{after.mean:F2}m, max {before.max:F2}->{after.max:F2}m, single feeder [{string.Join(",",oneSide.histogram)}], internal lanes 1");
  }
  foreach(bool curved in new[]{false,true})foreach(bool descending in new[]{false,true}){
   var stair=new Stair{Width=6,EndWidth=32,AutoLandings=false,GroundA=new Vector3(0,descending?2:0,0),GroundB=new Vector3(0,descending?0:2,40)};
   if(curved){stair.Points[0].Curved=true;stair.Points[0].HandleOut=new Vector3(4,0,14);stair.Points[0].HandleIn=new Vector3(4,0,-14);}
   var outline=Corridor(stair).Outline;
   Vector3 a,b,c,d;
   if(curved){int n=outline.Length/2;a=outline[0];b=outline[outline.Length-1];c=outline[n];d=outline[n-1];}
   else {a=outline[0];b=outline[1];d=outline[2];c=outline[3];if(descending){(a,c)=(c,a);(b,d)=(d,b);}}
   var start=Samples(a,b,true);var end=Samples(c,d,true);
   Require(start.Length==1&&end.Length==5,"tapered endpoint marker counts");
   Require(Vector3.Distance(start[0],stair.A+Vector3.up*WalkProfile.Clearance)<.01f&&Vector3.Distance(end[2],stair.B+Vector3.up*WalkProfile.Clearance)<.01f,"center and height on real cap");
   Require(Math.Abs(Vector3.Distance(end[0],end[4])-25.12f)<.02f,"wide markers inside cap");
  }
  Console.WriteLine("Wide access: passed 6m->32m straight/curved, ascending/descending endpoint geometry");
 }
}
