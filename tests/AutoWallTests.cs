using System;
using UnityEngine;
using StairBuilder;
static class AutoWallTests {
 static void Check(bool b,string s){if(!b)throw new Exception("Wall stairs: "+s);}
 internal static void Run(){
  var pad=new RoutePlan.Pad{Center=Vector3.zero,Forward=Vector3.forward,Length=2,Width=2,Openings=new[]{-Vector3.forward,Vector3.right}};
  int caps=0;foreach(var e in GirderPlan.ClosedEnds(pad,2)){caps++;Check(e.A.z>0&&Math.Abs((e.B-e.A).magnitude-1.86f)<.001,"closed turn end capped");}Check(caps==1,"one cap at corner");
  pad.Openings=new[]{-Vector3.forward,Vector3.forward};caps=0;foreach(var e in GirderPlan.ClosedEnds(pad,2))caps++;Check(caps==0,"through passage remains open");
  var scene=new AutoBridgePlan.Scene{Terrain=p=>121};
  var a=new Vector3(-794.971f,159.241f,-64.076f);var b=new Vector3(-794.961f,185.554f,-64.040f);var normal=Vector3.right;
  foreach(int style in new[]{0,1,2,3,4,5,6,7})foreach(bool reverse in new[]{false,true}){
   var start=reverse?b:a;var end=reverse?a:b;var candidates=AutoWallPlan.Build(new Stair{Style=style},start,end,normal,scene,0,out var error);
   Check(candidates.Count==6,"six choices "+style+" "+error);
   foreach(var c in candidates){var s=c.Stair;Check((s.A-start).magnitude<.001&&(s.B-end).magnitude<.001,"endpoints preserved");Check(s.Points.Count<=32,"saved point budget");
    var first=s.Point(1)-s.A;first.y=0;var last=s.Point(s.Points.Count-2)-s.B;last.y=0;
    Check(Mathf.Min(first.magnitude,last.magnitude)<=s.Width*.5f+.081f,"wall entry minimal clearance");
    Check(Mathf.Max(first.magnitude,last.magnitude)<=s.Width*1.5f+.161f,"upper landing compact");Check(RoutePlan.Build(s,out var route,out _),"turns/landings valid");
    Check(route.Runs.Count>=10,"multiple alternating flights");Check(!s.AutoLandings,"no intermediate rest pads");foreach(var rest in route.Pads)Check(rest.SupportId<200,"only turn and endpoint platforms");Check(WalkingPlan.Build(route,s.Width).Areas.Count>0,"walking plan");
    Check(SupportPlan.Build(route,s.Width,scene.Terrain,s.SuppressedSupports,s.Style>=4,s.Style,s.Ramp,s).Count==0,"no tall ground columns");
    for(int i=1;i<s.Points.Count;i++)Check(reverse?s.Point(i).y<=s.Point(i-1).y+.001:s.Point(i).y>=s.Point(i-1).y-.001,"monotone elevation");
   }
  }
  var tapered=AutoWallPlan.Build(new Stair{Width=6,EndWidth=8},a,b,normal,scene,0,out _);
  Check(tapered.Count>0&&tapered.TrueForAll(p=>p.Stair.Width==6&&p.Stair.FinishWidth==8),"AI wall stair keeps end widths");
  var checkStair=AutoWallPlan.Build(new Stair(),a,b,normal,scene,0,out _)[0].Stair;
  RoutePlan.Build(checkStair,out var cached,out _);RoutePlan.Build(checkStair,out var reused,out _);Check(object.ReferenceEquals(cached,reused),"straight wall route cached");
  checkStair.Points[1].Offset+=.1f;RoutePlan.Build(checkStair,out var changed,out _);Check(!object.ReferenceEquals(cached,changed),"wall route cache invalidated after edit");
  var editSource=AutoWallPlan.Build(new Stair(),a,b,normal,scene,0,out _)[0].Stair;
  Check(WallLandingEdit.Resize(editSource,2,.5f,out var extended),"extend individual turn");Check(extended.A==editSource.A&&extended.B==editSource.B,"landing resize preserves endpoints");Check(extended.Point(4)==editSource.Point(4),"other turns preserved");
  Check(WallLandingEdit.Resize(extended,2,-.5f,out var restored)&&(restored.Point(2)-editSource.Point(2)).magnitude<.001f,"resize reversible");Check(!WallLandingEdit.Resize(editSource,2,-20,out _),"invalid steep/reversed resize rejected");
  var slices=0;for(int i=0;i<6;i++)slices+=AutoWallPlan.Build(new Stair(),a,b,normal,scene,0,out _,null,i).Count;Check(slices==6,"one candidate per slice");
  Check(AutoWallPlan.Build(new Stair(),a,a,normal,scene,0,out _).Count==0,"zero rise");
  Console.WriteLine("PASS wall stairs: reported 26.313m rise, 8 styles, reversed endpoints, landings, support suppression and sliced search");
 }
}
