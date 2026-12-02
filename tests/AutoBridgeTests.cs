using System;
using UnityEngine;
using StairBuilder;
static class AutoBridgeTests {
 static void Check(bool b,string s){if(!b)throw new Exception("AI bridge: "+s);}
 internal static void Run(){
  var scene=new AutoBridgePlan.Scene{Terrain=p=>0};
  scene.Roads.Add(new AutoBridgePlan.Road{A=new Vector3(10,0,-100),B=new Vector3(10,0,100),Radius=3});
  var a=Vector3.zero;var b=new Vector3(20,0,0);
  var tapered=AutoBridgePlan.Build(new Stair{Width=6,EndWidth=8},a,b,scene,5,0,out _);
  Check(tapered.Count>0&&tapered.TrueForAll(p=>p.Stair.Width==6&&p.Stair.FinishWidth==8),"AI bridge keeps end widths");
  foreach(int style in new[]{0,1,2,3,4,5,6,7}){
   var options=new Stair{Style=style};var choices=AutoBridgePlan.Build(options,a,b,scene,5,0,out var error);
   Check(choices.Count==6,"six bounded choices "+style+" "+error);
   foreach(var c in choices){var s=c.Stair;Check(s.A==a&&s.B==b,"endpoints preserved");int top=1;while(top<s.Points.Count-2&&s.Point(top).y<s.Point(top+1).y+.0001f){if(Math.Abs(s.Point(top).y-c.Deck)<.001f)break;top++;}Check(s.Points.Count<=32&&!s.HasCurves,"compact editable route");Check(Math.Abs(s.Point(top).y-s.Point(top+1).y)<.001,"level span");Check(s.Solve(out _,out _,out _,out _),"valid layout");
    var x=s.Point(top)-s.Point(top-1);var y=s.Point(top+1)-s.Point(top);x.y=y.y=0;Check(Math.Abs(Vector3.Dot(x.normalized,y.normalized))<.001,"right angle");
    RoutePlan.Build(s,out var plan,out _);foreach(var pier in SupportPlan.Build(plan,s.Width,scene.Terrain,s.SuppressedSupports,s.Style>=4,s.Style,s.Ramp,s))Check(!AutoBridgePlan.OnRoad(pier.Top,scene,.7f),"no road piers");
   }
  }
  scene.Obstacles.Add(new AutoBridgePlan.Obstacle{Min=new Vector3(-5,-1,-70),Max=new Vector3(25,50,-3)});
  var clear=AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _);Check(clear.Count==6&&!clear[0].NearBuildings&&clear[0].Stair.Point(1).z>0,"open side preferred");
  scene.Obstacles.Add(new AutoBridgePlan.Obstacle{Min=new Vector3(-5,-1,3),Max=new Vector3(25,50,70)});
  var broad=AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _);Check(broad.Count==6&&broad.TrueForAll(c=>c.NearBuildings),"broad bounds advisory does not block previews");
  scene.Obstacles.Clear();var unequal=AutoBridgePlan.Build(new Stair(),a,new Vector3(20,2,0),scene,5,0,out _);Check(unequal.Count>0,"unequal endpoints");
  scene.Overflow=true;Check(AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out var e).Count>0&&e=="","partial scan still permits connected proposals");
  scene.Overflow=false;Check(AutoBridgePlan.Build(new Stair(),a,a,scene,5,0,out _).Count==0,"coincident endpoints");
  var preferred=AutoBridgePlan.Build(new Stair(),a,b,scene,5,1,out _);Check(preferred.Count>0&&preferred[0].Side==1&&preferred[0].Stair.Point(1).z>0,"left preference");
  var raised=AutoBridgePlan.Build(new Stair(),a,b,scene,7,0,out _);Check(raised.Count>0&&raised[0].Deck>=7.65f-.001f,"clearance adjustment");
  scene.Terrain=p=>p.z>3?20:0;var slope=AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _);Check(slope.Count>0&&slope[0].Stair.Point(1).z<0,"prefer clear terrain without rejecting all proposals");scene.Terrain=p=>0;
  var trace=new System.Collections.Generic.List<string>();
  AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _,trace.Add);Check(trace.Count==6&&trace.TrueForAll(x=>x.Contains("accepted")),"per-candidate success diagnostics");
  scene.Obstacles.Add(new AutoBridgePlan.Obstacle{Min=new Vector3(-5,-1,-70),Max=new Vector3(25,50,70)});trace.Clear();AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _,trace.Add);Check(trace.Count==6&&trace.TrueForAll(x=>x.Contains("interferenceAdvisory=True")),"per-candidate broad-bound advisory diagnostics");scene.Obstacles.Clear();
  var reported=new AutoBridgePlan.Scene{Terrain=p=>120.93f};reported.Obstacles.Add(new AutoBridgePlan.Obstacle{Min=new Vector3(-700.08f,121.03f,-103.8f),Max=new Vector3(-499.91f,250.59f,87.09f)});
  var reproduced=AutoBridgePlan.Build(new Stair{Style=6},new Vector3(-650.669f,120.932f,-87.941f),new Vector3(-642.858f,120.986f,-67.321f),reported,5,0,out _);
  Check(reproduced.Count==6&&reproduced.TrueForAll(c=>c.NearBuildings),"reported sidewalk endpoints inside broad building bounds produce proposals");
  var wideScene=new AutoBridgePlan.Scene{Terrain=p=>0};wideScene.Roads.Add(new AutoBridgePlan.Road{A=new Vector3(6,0,-100),B=new Vector3(6,0,100),Radius=5});
  var wide=AutoBridgePlan.Build(new Stair{Width=8},Vector3.zero,new Vector3(12,0,0),wideScene,5,0,out _);Check(wide.Count==6,"wide stairs may overlap traffic corridor");Check(wide.TrueForAll(c=>c.NearBuildings),"wide interference is advisory");
  Check(AutoBridgePlan.Build(new Stair{Width=8},Vector3.zero,new Vector3(9,0,0),new AutoBridgePlan.Scene{Terrain=p=>0},5,0,out _).Count==6,"removed width plus two restriction");
  var elevated=AutoBridgePlan.Build(new Stair{Style=6},Vector3.zero,new Vector3(90,13,0),new AutoBridgePlan.Scene{Terrain=p=>0},5,0,out _);Check(elevated.Count>0,"removed 80m span and 12m height-difference restriction");
  var compact=AutoBridgePlan.Build(new Stair{Width=3,Style=6},a,b,new AutoBridgePlan.Scene{Terrain=p=>0},5,0,out _);
  Check(compact.Count==6,"short-tail candidates retained");
  foreach(var choice in compact){var s=choice.Stair;Check(!s.AutoLandings,"explicit balanced rests");RoutePlan.Build(s,out var r,out _);Check(r.Runs.Count==6,"three balanced flights per side");foreach(var run in r.Runs)Check(run.Steps==11,"33 steps distributed 11/11/11");Check(s.Point(1).y>s.A.y&&s.Point(s.Points.Count-2).y>s.B.y,"both ground ends start with stairs");Check(s.A==a&&s.B==b,"balanced endpoints preserved");}
  var regular=AutoBridgePlan.Build(new Stair{Style=6},a,b,new AutoBridgePlan.Scene{Terrain=p=>0},4.45f,0,out _);Check(regular.Count==6&&regular.TrueForAll(c=>c.Stair.AutoLandings&&c.Stair.Points.Count==4),"full flights keep existing resting layout");
  var timer=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<30;i++)AutoBridgePlan.Build(new Stair(),a,b,scene,5,0,out _);timer.Stop();Console.WriteLine("AI bridge geometry checks passed; 30 six-candidate searches: "+timer.ElapsedMilliseconds+" ms (offline).");
 }
}
