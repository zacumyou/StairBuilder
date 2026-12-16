using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal static class BranchPlan {
 internal static Stair Create(Stair source,int point){
  var origin=source.Points[point].Copy();origin.Width=0;origin.Curved=false;origin.ForceRamp=false;origin.VerticalOut=origin.VerticalIn=0;origin.HandleOut=origin.HandleIn=Vector3.zero;
  return new Stair{Width=RoutePlan.Build(source,out var route,out _)?route.NodeWidths[point]:source.Width,Style=source.Style,Solid=source.Solid,Railing=source.Railing,DeckColor=source.DeckColor,RailColor=source.RailColor,Ramp=source.Ramp,AutoLandings=true,Points=new List<StairPoint>{origin.Copy(),origin.Copy()}};
 }
 internal static RoutePlan.Pad Deck(RoutePlan plan,int segment){
  if(segment<0||segment>=31||(plan.BranchSegments&(1<<segment))==0)return null;
  foreach(var pad in plan.Pads)if(pad.SupportId==100+segment)return pad;
  return null;
 }
 // Reuse the nearest visible mesh hit. Ignore rails, undersides and tapered edges outside the slab.
 internal static RoutePlan.Pad DeckAt(RoutePlan plan,Vector3 hit){
  if(plan==null||plan.BranchSegments==0)return null;
  foreach(var pad in plan.Pads){
   int i=pad.SupportId-100;
   if(i<0||i>=31||(plan.BranchSegments&(1<<i))==0)continue;
   var d=hit-pad.Center;float along=Vector3.Dot(d,pad.Forward);
   if(Mathf.Abs(d.y)<=.09f&&Mathf.Abs(along)<=pad.Length*.5f&&Mathf.Abs(Vector3.Cross(d,pad.Forward).y)<=pad.WidthAt(along)*.5f)return pad;
  }
  return null;
 }
 internal static bool Elevated(Vector3 anchor,float ground)=>anchor.y-ground>.3f;
 internal static Vector3 DeckSide(RoutePlan.Pad deck,Vector3 origin,Vector3 target){
  var side=Vector3.Cross(Vector3.up,deck.Forward);
  return Vector3.Dot(target-origin,side)<0?-side:side;
 }
 internal static Vector3 DeckOrigin(RoutePlan.Pad deck,Vector3 target,float width){
  float limit=Mathf.Max(0,(deck.Length-width)*.5f);
  float distance=Vector3.Dot(target-deck.Center,deck.Forward);
  return deck.Center+deck.Forward*Mathf.Clamp(distance,-limit,limit);
 }
 internal static Vector3 EdgeStart(Stair parent,Vector3 origin,Vector3 target){
  var direction=target-origin;direction.y=0;if(direction.sqrMagnitude<.0001f||!RoutePlan.Build(parent,out var plan,out _))return origin;direction.Normalize();
  // Follow the ray through the union of existing flat pads; never add geometry.
  float reach=0;bool changed=true;
  for(int pass=0;pass<plan.Pads.Count&&changed;pass++){
   changed=false;
   foreach(var pad in plan.Pads){
    if(Mathf.Abs(pad.Center.y-origin.y)>.02f)continue;
    var right=Vector3.Cross(Vector3.up,pad.Forward);var d=origin-pad.Center;float enter=float.NegativeInfinity,exit=float.PositiveInfinity;
    bool Slab(float position,float travel,float half){if(Mathf.Abs(travel)<.000001f)return Mathf.Abs(position)<=half+.001f;float a=(-half-position)/travel,b=(half-position)/travel;if(a>b){float t=a;a=b;b=t;}enter=Mathf.Max(enter,a);exit=Mathf.Min(exit,b);return exit>=enter;}
    float x=Vector3.Dot(d,right),dx=Vector3.Dot(direction,right),z=Vector3.Dot(d,pad.Forward),dz=Vector3.Dot(direction,pad.Forward);
    float slope=pad.WidthDelta/(2*pad.Length);
    bool Side(float sign){
     float offset=sign*x-slope*z-pad.Width*.5f,travel=sign*dx-slope*dz;
     if(Mathf.Abs(travel)<.000001f)return offset<=.001f;
     if(travel>0)exit=Mathf.Min(exit,-offset/travel);else enter=Mathf.Max(enter,-offset/travel);
     return exit>=enter;
    }
    if(Side(-1)&&Side(1)&&Slab(Vector3.Dot(d,pad.Forward),Vector3.Dot(direction,pad.Forward),pad.Length*.5f)&&enter<=reach+.01f&&exit>reach){reach=exit;changed=true;}
   }
  }
  return origin+direction*reach;
 }
 internal static bool OnEdge(RoutePlan.Pad pad,Vector3 p){
  if(!Contains(pad,p))return false;var d=p-pad.Center;var right=Vector3.Cross(Vector3.up,pad.Forward);
  return Mathf.Abs(Mathf.Abs(Vector3.Dot(d,right))-pad.WidthAt(Vector3.Dot(d,pad.Forward))*.5f)<.02f||Mathf.Abs(Mathf.Abs(Vector3.Dot(d,pad.Forward))-pad.Length*.5f)<.02f;
 }
 // Contacts involve waypoints or straight landing rectangles. Their corners fit inside
 // the waypoint box expanded by twice the width, including diagonal turning pads.
 static void ContactBounds(Stair stair,out Vector3 min,out Vector3 max){
  min=max=stair.A;
  foreach(var point in stair.Points){
   var p=point.Ground+Vector3.up*point.Offset;
   min=Vector3.Min(min,p);max=Vector3.Max(max,p);
  }
  var margin=new Vector3(stair.MaxWidth*2+.03f,.03f,stair.MaxWidth*2+.03f);
  min-=margin;max+=margin;
 }
 internal static bool MayTouch(Stair a,Stair b){
  if(a==null||b==null||a==b||(a.Id>0&&a.Id==b.Id))return false;
  ContactBounds(a,out var amin,out var amax);ContactBounds(b,out var bmin,out var bmax);
  return amin.x<=bmax.x&&amax.x>=bmin.x&&amin.z<=bmax.z&&amax.z>=bmin.z&&amin.y<=bmax.y&&amax.y>=bmin.y;
 }
 internal static int EndpointContacts(Stair owner,Stair platform){
  return (EdgeContact(owner,0,platform)?1:0)|(EdgeContact(owner,owner.Points.Count-1,platform)?2:0);
 }
 internal static int ContactMask(Stair owner,IEnumerable<Stair> neighbors){
  int mask=0;
  if(neighbors!=null)foreach(var other in neighbors){
   if(!MayTouch(owner,other))continue;
   if((mask&1)==0&&EdgeContact(owner,0,other))mask|=1;
   if((mask&2)==0&&EdgeContact(owner,owner.Points.Count-1,other))mask|=2;
   if(mask==3)break;
  }
  return mask;
 }
 internal static bool EdgeContact(Stair endpointOwner,int index,Stair platform){
  if(endpointOwner==platform||(endpointOwner.Id>0&&endpointOwner.Id==platform.Id)||!RoutePlan.Build(platform,out var plan,out _))return false;
  var point=endpointOwner.Point(index);var into=endpointOwner.Point(index==0?1:index-1)-point;into.y=0;if(into.sqrMagnitude<.0001f)return false;into.Normalize();
  foreach(var pad in plan.Pads){
   if(!Contains(pad,point))continue;
   if(OnEdge(pad,point)&&!Contains(pad,point+into*.05f))return true;
   // After a small widening the endpoint can lie inside the deck but outside
   // its walking strip, which is inset 30 cm on each side.
   var right=Vector3.Cross(Vector3.up,pad.Forward);
   float side=Vector3.Dot(point-pad.Center,right);
   if(Mathf.Abs(side)>pad.WidthAt(Vector3.Dot(point-pad.Center,pad.Forward))*.5f-.30f&&side*Vector3.Dot(right,into)>0)return true;
  }
  return false;
 }
 static bool RailContact(Stair owner,int endpoint,Stair platform){
  if(EdgeContact(owner,endpoint,platform))return true;
  int adjacent=endpoint==0?1:endpoint-1;
  if(owner.Points[System.Math.Min(endpoint,adjacent)].Curved)return false;
  var start=owner.Point(endpoint);var next=owner.Point(adjacent);
  if(Mathf.Abs(start.y-next.y)>=.02f||!RoutePlan.Build(platform,out var plan,out _))return false;
  // A widening can put the start of a level branch inside a landing. The
  // branch still passes through the perimeter and needs an opening there.
  return plan.Pads.Exists(p=>Contains(p,start)&&!Contains(p,next));
 }
 internal static List<Vector3> Shared(Stair a,Stair b){
  var found=new List<Vector3>();
  if(a==b||(a.Id>0&&a.Id==b.Id))return found;
  for(int i=0;i<a.Points.Count;i++)for(int j=0;j<b.Points.Count;j++){
   // A branch endpoint meets an existing waypoint; ordinary crossings do not join.
   if(i!=0&&i!=a.Points.Count-1&&j!=0&&j!=b.Points.Count-1)continue;
   if((a.Point(i)-b.Point(j)).sqrMagnitude<.0001f)found.Add(a.Point(i));
  }
  foreach(int i in new[]{0,a.Points.Count-1})if(RailContact(a,i,b))found.Add(a.Point(i));
  foreach(int j in new[]{0,b.Points.Count-1})if(RailContact(b,j,a))found.Add(b.Point(j));
  return found;
 }
 internal static bool Contains(RoutePlan.Pad pad,Vector3 p){
  var d=p-pad.Center;var right=Vector3.Cross(Vector3.up,pad.Forward);
  return Mathf.Abs(d.y)<.02f&&Mathf.Abs(Vector3.Dot(d,right))<=pad.WidthAt(Vector3.Dot(d,pad.Forward))*.5f+.02f&&Mathf.Abs(Vector3.Dot(d,pad.Forward))<=pad.Length*.5f+.02f;
 }
 internal static List<RoutePlan.Pad> JunctionPads(Stair s,IEnumerable<Stair> neighbors){
  var pads=new List<RoutePlan.Pad>();if(neighbors==null)return pads;
  foreach(var other in neighbors)if(MayTouch(s,other))AddOpenings(s,other,pads);
  return pads;
 }
 internal static void AddOpenings(Stair s,Stair other,List<RoutePlan.Pad> pads){
   var shared=Shared(s,other);if(shared.Count==0||!RoutePlan.Build(other,out var plan,out _))return;
   foreach(var pad in plan.Pads)if(shared.Exists(p=>Contains(pad,p)))pads.Add(pad);
   // Railing cut only: a direct sloped branch does not need a physical flat pad.
   foreach(var joint in shared)foreach(int endpoint in new[]{0,other.Points.Count-1}){
    if((other.Point(endpoint)-joint).sqrMagnitude>=.0001f)continue;
    var direction=other.Point(endpoint==0?1:endpoint-1)-joint;direction.y=0;if(direction.sqrMagnitude<.0001f)continue;direction.Normalize();
    float length=s.MaxWidth*2f;
    pads.Add(new RoutePlan.Pad{Center=joint+direction*(length*.5f-.1f),Forward=direction,Width=endpoint==0?other.Width:other.FinishWidth,Length=length+.2f,Openings=new Vector3[0]});
   }

 }
}
}
