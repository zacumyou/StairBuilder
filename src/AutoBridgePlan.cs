using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
// Bounded deterministic proposal search. No game entities or saved data are mutated here.
internal static class AutoBridgePlan {
 internal sealed class Obstacle { internal Vector3 Min,Max; }
 internal sealed class Road { internal Vector3 A,B; internal float Radius; }
 internal sealed class Scene {
  internal float ScannedWidth; internal readonly List<Obstacle> Obstacles=new List<Obstacle>(); internal readonly List<Road> Roads=new List<Road>(); internal readonly List<Road> NearbyRoads=new List<Road>();
  internal readonly List<Obstacle> NearbyBuildings=new List<Obstacle>();
  internal List<Road> RoadsAlong(Vector3 a,Vector3 b,float margin){
   if(Roads.Count<16)return Roads;
   NearbyRoads.Clear();
   float x0=Mathf.Min(a.x,b.x)-margin,x1=Mathf.Max(a.x,b.x)+margin,z0=Mathf.Min(a.z,b.z)-margin,z1=Mathf.Max(a.z,b.z)+margin;
   foreach(var r in Roads){
    if(Mathf.Max(r.A.x,r.B.x)+r.Radius<x0||Mathf.Min(r.A.x,r.B.x)-r.Radius>x1||
       Mathf.Max(r.A.z,r.B.z)+r.Radius<z0||Mathf.Min(r.A.z,r.B.z)-r.Radius>z1)continue;
    NearbyRoads.Add(r);
   }
   return NearbyRoads;
  }
  internal List<Obstacle> BuildingsAlong(Vector3 a,Vector3 b,float margin){
   if(Obstacles.Count<16)return Obstacles;
   NearbyBuildings.Clear();
   float x0=Mathf.Min(a.x,b.x)-margin,x1=Mathf.Max(a.x,b.x)+margin,z0=Mathf.Min(a.z,b.z)-margin,z1=Mathf.Max(a.z,b.z)+margin;
   float bottom=Mathf.Min(a.y,b.y)-.65f,top=Mathf.Max(a.y,b.y)+2.2f;
   foreach(var o in Obstacles)if(o.Max.x>=x0&&o.Min.x<=x1&&o.Max.z>=z0&&o.Min.z<=z1&&o.Max.y>=bottom&&o.Min.y<=top)NearbyBuildings.Add(o);
   return NearbyBuildings;
  }
  internal Func<Vector3,float> Terrain; internal bool Overflow; }
 internal sealed class Proposal { internal Stair Stair; internal float Score,Deck; internal int Side;internal bool NearBuildings; }
 internal static float DistanceXZ(Vector3 p,Vector3 a,Vector3 b){p.y=a.y=b.y=0;var d=b-a;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);return (p-a-d*t).magnitude;}
 internal static bool OnRoad(Vector3 p,Scene scene,float margin=0){foreach(var r in scene.Roads)if(DistanceXZ(p,r.A,r.B)<r.Radius+margin)return true;return false;}
 internal static List<Proposal> Build(Stair source,Vector3 a,Vector3 b,Scene scene,float clearance,int preference,out string error,Action<string> report=null,int only=-1,bool deferSupports=false){
  var found=new List<Proposal>();error="aiNoRoute";
  if(scene.Overflow)report?.Invoke("advisory: partial scene scan; connection proposals remain enabled");
  if(!Finite(a)||!Finite(b)||!Layout.Finite(clearance)||clearance<3||clearance>12||!WidthPolicy.Valid(source.Width))return found;
  var cross=b-a;cross.y=0;float span=cross.magnitude;if(span<.6f||span>100)return found;
  var side=Vector3.Cross(cross/span,Vector3.up);float baseY=Mathf.Max(a.y,b.y);
  // Include nearby elevated road surfaces; the clearance is measured below the slab allowance.
  // Nearby elevated roads do not force the entire bridge above every road level.
  float maxWidth=source.MaxWidth;int index=0;
  foreach(int sign in new[]{1,-1})foreach(float tread in new[]{.30f,.36f,.42f}){
   if(only>=0&&index++!=only)continue;
   float deck=baseY+clearance+.65f;Stair candidate=null;RoutePlan route=null;bool valid=false;
   for(int pass=0;pass<3;pass++){
    float rise=Mathf.Max(deck-a.y,deck-b.y);int n=Math.Max(1,(int)Math.Round(rise/.17f));
    float length=n*tread+((n-1)/15)*1.5f+maxWidth*.5f;
    length=Mathf.Min(length,100f);
    int stepsA=Math.Max(1,(int)Math.Round((deck-a.y)/.17f)),stepsB=Math.Max(1,(int)Math.Round((deck-b.y)/.17f));
    bool balanced=ShortTail(stepsA)||ShortTail(stepsB);
    var c=a+side*(length*sign);var d=b+side*(length*sign);c.y=d.y=deck;
    candidate=new Stair{Width=source.Width,EndWidth=source.EndWidth,Style=source.Style,Railing=source.Railing,DeckColor=source.DeckColor,RailColor=source.RailColor,AutoLandings=!balanced};
    var points=new List<Vector3>{a,c,d,b};
    if(balanced){
     points=BalancedApproach(a,c,maxWidth);
     var other=BalancedApproach(b,d,maxWidth);other.Reverse();points.AddRange(other);
    }
    candidate.Points.Clear();foreach(var p in points){float ground=scene.Terrain(p);if(!Layout.Finite(ground))return found;var point=new StairPoint();point.AtHeight(new Vector3(p.x,ground,p.z),p.y);candidate.Points.Add(point);}
    float required=baseY+clearance+.65f;
    var deckRoads=scene.RoadsAlong(c,d,maxWidth*.5f);
    int samples=Mathf.CeilToInt(span);for(int i=0;i<=samples;i++){var p=Vector3.Lerp(c,d,i/(float)samples);required=Mathf.Max(required,scene.Terrain(p)+clearance+.65f);foreach(var road in deckRoads)if(DistanceXZ(p,road.A,road.B)<road.Radius+maxWidth*.5f)required=Mathf.Max(required,Mathf.Max(road.A.y,road.B.y)+clearance+.65f);}
    if(required>deck+.02f&&pass<2&&required-Mathf.Min(a.y,b.y)<=30){deck=required;continue;}
    valid=RoutePlan.Build(candidate,out route,out _);break;
   }
   if(!valid||candidate==null||route==null){report?.Invoke("side="+sign+" tread="+tread+" rejected: layout/height convergence deck="+deck);continue;}
   float score=0;bool nearBuildings=false;bool blocked=false;string rejection="";
   // Actual trimmed flights and landings, rather than the untrimmed waypoint slopes.
   foreach(var run in route.Runs)if(!Clear(run.A,run.B,Mathf.Max(run.WidthA,run.WidthB),scene,clearance,ref score,ref nearBuildings,out rejection)){blocked=true;break;}
   if(!blocked)foreach(var pad in route.Pads)if(!Clear(pad.Center-pad.Forward*pad.Length*.5f,pad.Center+pad.Forward*pad.Length*.5f,pad.Width+Mathf.Abs(pad.WidthDelta)*.5f,scene,clearance,ref score,ref nearBuildings,out rejection)){blocked=true;break;}
   if(blocked){report?.Invoke("side="+sign+" tread="+tread+" rejected: "+rejection);continue;}
   // Never put the auto-generated span piers in the road corridor. Corner supports remain when outside it.
   if(!deferSupports)foreach(var pier in SupportPlan.Build(route,candidate.Width,scene.Terrain,null,candidate.Style>=4,candidate.Style,candidate.Ramp,candidate))
    if(OnRoad(pier.Top,scene,.7f))candidate.SuppressedSupports.Add(pier.Key);
   float travel=0;for(int i=0;i<candidate.Points.Count-1;i++)travel+=(candidate.Point(i+1)-candidate.Point(i)).magnitude;
   score+=travel+(preference!=0&&sign!=preference?10000:0);
   report?.Invoke("side="+sign+" tread="+tread+" accepted deck="+deck+" score="+score+" interferenceAdvisory="+nearBuildings);
   found.Add(new Proposal{Stair=candidate,Score=score,Deck=deck,Side=sign,NearBuildings=nearBuildings});
  }
  found.Sort((x,y)=>x.Score.CompareTo(y.Score));if(found.Count>0)error="";return found;
 }
 // Persist explicit intermediate rests, so ordinary editing/save paths need no AI flags.
 // At most seven flights per approach keeps the complete route under 32 points.
 static List<Vector3> BalancedApproach(Vector3 low,Vector3 top,float width){
  var result=new List<Vector3>{low};var delta=top-low;delta.y=0;float length=delta.magnitude;var direction=delta/length;
  int steps=Math.Max(1,(int)Math.Round((top.y-low.y)/.17f)),flights=Math.Min(7,(steps+14)/15);
  float tread=(length-width*.5f-(flights-1)*1.5f)/steps,rise=(top.y-low.y)/steps;
  int completed=0;
  for(int i=0;i<flights-1;i++){
   completed+=steps/flights+(i<steps%flights?1:0);
   var end=low+direction*(completed*tread+i*1.5f)+Vector3.up*(completed*rise);
   result.Add(end);result.Add(end+direction*1.5f);
  }
  result.Add(top);return result;
 }
 static bool ShortTail(int steps)=>steps>15&&steps%15>0&&steps%15<6;
 static bool Finite(Vector3 p)=>Layout.Finite(p.x)&&Layout.Finite(p.y)&&Layout.Finite(p.z);
 internal static bool Clear(Vector3 a,Vector3 b,float width,Scene scene,float clearance,ref float score,ref bool nearBuildings,out string reason){
  reason="";
  int n=Math.Max(1,Mathf.CeilToInt((b-a).magnitude/.75f));n=Math.Min(n,160);
  var roads=scene.RoadsAlong(a,b,width*.5f);
  var buildings=scene.BuildingsAlong(a,b,width*.5f+.4f);
  var across=Vector3.Cross(Vector3.up,b-a).normalized*(width*.5f);
  for(int i=0;i<=n;i++){var p=Vector3.Lerp(a,b,i/(float)n);float ground=scene.Terrain(p);if(!Layout.Finite(ground)){nearBuildings=true;ground=p.y;score+=100;}else if(ground>p.y+.25f){nearBuildings=true;score+=20+ground-p.y;}
   foreach(var road in roads)if(DistanceXZ(p,road.A,road.B)<road.Radius+width*.5f && p.y-.65f<Mathf.Max(road.A.y,road.B.y)+clearance-.02f && p.y+2.2f>Mathf.Min(road.A.y,road.B.y)){nearBuildings=true;score+=20;break;}
   foreach(var o in buildings){float margin=width*.5f+.4f;if(p.x<o.Min.x-margin||p.x>o.Max.x+margin||p.z<o.Min.z-margin||p.z>o.Max.z+margin||p.y+2.2f<o.Min.y||p.y-.65f>o.Max.y)continue;
    // Spatial-tree AABBs can contain entire courtyards and adjacent sidewalks.
    // They rank proposals, but do not establish a physical collision.
    nearBuildings=true;score+=20f;break;}
   for(int sign=-1;sign<=1;sign+=2){var edge=p+across*sign;float edgeHeight=scene.Terrain(edge);if(!Layout.Finite(edgeHeight)||edgeHeight>p.y+.25f){nearBuildings=true;score+=20;}}
   score+=Mathf.Max(0,p.y-ground)*.002f;
  }return true;
 }
}
}
