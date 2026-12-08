using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Unity.Entities;
using StairBuilder;
static class CurveIntegrationTests {
 static void Check(bool value,string label){if(!value)throw new Exception("Curve: "+label);}
 internal static void Run(){
  var s=new Stair{Id=1,Style=7,GroundB=new Vector3(0,0,20),Area=new Entity{Index=4,Version=1}};
  s.Points[0].Curved=true;s.Points[0].HandleOut=new Vector3(8,0,6);s.Points[0].HandleIn=new Vector3(8,0,-6);
  Check(RoutePlan.Build(s,out var plan,out _)&&plan.Curves.Count==1&&plan.Runs.Count==0,"native span instead of chord");
  var fan=s.Copy();fan.Width=6;fan.EndWidth=8;
  Check(RoutePlan.Build(fan,out var fanRoute,out _)&&fanRoute.Curves[0].Source.FinishWidth==8,"native curved deck receives taper");
  var corridor=WalkingPlan.Build(fanRoute,6).Areas[0].Outline;int mid=corridor.Length/2;
  Check(Mathf.Abs(Vector3.Distance(corridor[0],corridor[corridor.Length-1])-5.4f)<.001f&&Mathf.Abs(Vector3.Distance(corridor[mid-1],corridor[mid])-7.4f)<.001f,"curved walking boundaries follow both endpoints");
  var c=plan.Curves[0];Check(c.At(0)==s.A&&c.At(1)==s.B,"endpoints");
  var walk=WalkingPlan.Build(plan,s.Width);Check(walk.Areas.Count==1&&walk.Junctions.Count==0,"one curve polygon and no internal locations");Check(walk.Areas[0].Outline.Length>4&&walk.Areas[0].Outline.Length<60&&CurveWalking.Simple(walk.Areas[0].Outline),"simplified simple curve boundary");
  Console.WriteLine("Single curved span: areas="+walk.Areas.Count+" boundaryNodes="+walk.Areas[0].Outline.Length+" internalLocations="+walk.Junctions.Count);
  Check(!CurveWalking.Simple(new[]{new Vector3(0,0,0),new Vector3(2,0,2),new Vector3(0,0,2),new Vector3(2,0,0)}),"self-crossing area rejected");
  foreach(float bend in new[]{-8f,-3f,0f,3f,8f}){
   var shape=s.Copy();shape.Points[0].HandleOut=new Vector3(bend,0,6);shape.Points[0].HandleIn=new Vector3(-bend,0,-6);Check(RoutePlan.Build(shape,out var shapePlan,out _),"S curve route");var shapeWalk=WalkingPlan.Build(shapePlan,shape.Width);Check(shapeWalk.Areas.Count==1&&shapeWalk.Junctions.Count==0&&CurveWalking.Simple(shapeWalk.Areas[0].Outline),"S curve one area without dense locations");
  }
  var chain=new Stair{Id=12,GroundB=new Vector3(0,0,10)};
  foreach(bool curved in new[]{true,true,false,true}){int oldCount=chain.Points.Count;var oldFlags=chain.Points.ConvertAll(p=>p.Curved);chain.AppendPoint(curved);chain.Points[oldCount].Ground=new Vector3(0,0,oldCount*10);var point=chain.Points[oldCount-1];point.HandleOut=Vector3.forward*(10f/3);point.HandleIn=-point.HandleOut;for(int i=0;i<oldCount-1;i++)Check(chain.Points[i].Curved==oldFlags[i],"append preserves prior segments");Check(chain.LastSegmentCurved==curved&&!chain.Points[oldCount].Curved,"next segment mode only applies to extension");}
  Check(RoutePlan.Build(chain,out var chainPlan,out _)&&chainPlan.Curves.Count==3&&WalkingPlan.Build(chainPlan,chain.Width).Areas.Count==1,"straight curve curve straight curve chain");
  var chainSave=new SaveTape();SaveCodec.Write(chainSave,13,new List<Stair>{chain});var chainRead=SaveCodec.Read(chainSave,out _)[0];for(int i=0;i<chain.Points.Count;i++)Check(chainRead.Points[i].Curved==chain.Points[i].Curved,"mixed extensions save");
  var guided=new Stair{GroundB=new Vector3(10,0,10)};guided.Points[0].Curved=true;var guide=new Vector3(0,0,10);CurveSpan.SetGuide(guided.Points[0],guided.A,guide,guided.B);Check((CurveSpan.From(guided,0).At(.5f)-(guided.A*.25f+guide*.5f+guided.B*.25f)).sqrMagnitude<1e-8f,"start guide end quadratic-to-cubic conversion");
  var copy=s.Copy();copy.Points[0].HandleOut=Vector3.zero;Check(s.Points[0].HandleOut.x==8,"copy isolation");
  var straight=new Stair{Id=2,GroundB=new Vector3(0,2,10)};
  var tape=new SaveTape{EntityShift=100};SaveCodec.Write(tape,3,new List<Stair>{s,straight});Check((int)tape.Values[0]==10,"curve schema");
  var read=SaveCodec.Read(tape,out var next);Check(next==3&&read.Count==2&&read[0].Points[0].HandleOut==s.Points[0].HandleOut&&!read[1].HasCurves&&read[0].Area.Index==104,"mixed records and entity remap");
  var old=new SaveTape();SaveCodec.Write(old,3,new List<Stair>{straight});Check((int)old.Values[0]==9,"straight schema unchanged");
  var template=StairTemplate.From(s,"curve");var restored=template.Create();Check(restored.HasCurves&&restored.Style==7&&restored.Points[0].HandleIn==s.Points[0].HandleIn,"template handles and style");
  template.Curves[1]=float.NaN;bool rejected=false;try{template.Create();}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid template handle");
  var bad=s.Copy();bad.Points[0].HandleOut=new Vector3(float.NaN,0,0);var corrupt=new SaveTape();SaveCodec.Write(corrupt,2,new List<Stair>{bad});rejected=false;try{SaveCodec.Read(corrupt,out _);}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid saved handle");
  s.Points.Add(new StairPoint{Ground=new Vector3(0,3,30)});Check(RoutePlan.Build(s,out var mixed,out _)&&mixed.Curves.Count==1&&mixed.Runs.Count>0&&mixed.Pads.Count>0,"curve landing stair junction");
  var mixedWalk=WalkingPlan.Build(mixed,s.Width);Check(mixedWalk.Areas.Count==1,"curve landing and straight stairs form one area");Console.WriteLine("Curve + landing + straight stairs: areas="+mixedWalk.Areas.Count+" boundaryNodes="+mixedWalk.Areas[0].Outline.Length+" internalLocations="+mixedWalk.Junctions.Count);
  foreach(float height in new[]{6f,-6f}){
   var graded=new Stair{Id=1,Style=7,GroundB=new Vector3(0,height,16)};graded.Points[0].Curved=true;graded.Points[0].HandleOut=new Vector3(3,0,5);graded.Points[0].HandleIn=new Vector3(3,0,-5);
   Check(RoutePlan.Build(graded,out var gp,out var ge),"graded stair plan: "+ge);var gc=gp.Curves[0];Check(gp.Steps>0&&gc.Profile.Runs.Exists(r=>!r.Ramp)&&gc.Profile.Pads.Count>0,"curved treads and rest landings");
   Check(Mathf.Abs(gc.SurfaceAt(0).y)<.0001f&&Mathf.Abs(gc.SurfaceAt(1).y-height)<.0001f,"graded endpoints");
   var gw=WalkingPlan.Build(gp,graded.Width);Check(gw.Areas.Count==1&&gw.Junctions.Count==0&&CurveWalking.Simple(gw.Areas[0].Outline),"one graded polygon with no internal locations");
   var outline=gw.Areas[0].Outline;int half=outline.Length/2;for(int i=0;i<half;i++)Check(Vector3.Distance(outline[i],outline[outline.Length-1-i])>=graded.Width-.601f,"corridor width preserved");
   var save=new SaveTape();SaveCodec.Write(save,2,new List<Stair>{graded});var loaded=SaveCodec.Read(save,out _)[0];Check(loaded.B.y==height&&loaded.HasCurves,"graded save");
   Check(StairTemplate.From(graded,"grade").Create().B.y==height,"graded template");
   graded.Points[1].Offset+=1;Check(graded.Point(0).y==0&&RoutePlan.Build(graded,out _,out _),"independent endpoint height");
  }
  for(int style=0;style<=7;style++){
   var vertical=new Stair{Id=1,Style=style,GroundB=new Vector3(0,0,24)};vertical.Points[0].Curved=true;vertical.Points[0].HandleOut=new Vector3(3,0,8);vertical.Points[0].HandleIn=new Vector3(3,0,-8);vertical.Points[0].VerticalOut=2;vertical.Points[0].VerticalIn=2;
   Check(RoutePlan.Build(vertical,out var vp,out var ve),"vertical style "+style+": "+ve);Check(vp.Curves[0].SurfaceAt(.5f).y>.8f&&Mathf.Abs(vp.Curves[0].SurfaceAt(1).y)<.001f,"handle height changes interior only");Check(vp.Curves[0].Source.RenderPlan!=null&&WalkingPlan.Build(vp,2).Areas.Count==1,"vertical profile and walking corridor");
   var tape11=new SaveTape();SaveCodec.Write(tape11,2,new List<Stair>{vertical});Check((int)tape11.Values[0]==11&&SaveCodec.Read(tape11,out _)[0].Points[0].VerticalOut==2,"schema11 vertical round trip");var badVertical=vertical.Copy();badVertical.Points[0].VerticalIn=float.NaN;var badVerticalTape=new SaveTape();SaveCodec.Write(badVerticalTape,2,new List<Stair>{badVertical});bool invalidHeight=false;try{SaveCodec.Read(badVerticalTape,out _);}catch(InvalidDataException){invalidHeight=true;}Check(invalidHeight,"invalid vertical save rejected");Check(StairTemplate.From(vertical,"vertical").Create().Points[0].VerticalIn==2,"vertical template round trip");var isolated=vertical.Copy();isolated.Points[0].VerticalOut=0;Check(vertical.Points[0].VerticalOut==2,"vertical copy isolation");
  }
  Console.WriteLine("PASS all 8 styles variable vertical profiles, schema11, templates and single walking area");
  var ramp=new Stair{Id=1,Ramp=true,GroundB=new Vector3(0,1,24)};ramp.Points[0].Curved=true;ramp.Points[0].HandleOut=new Vector3(3,0,8);ramp.Points[0].HandleIn=new Vector3(3,0,-8);
  Check(RoutePlan.Build(ramp,out var rp,out _)&&rp.Curves[0].Profile.Runs.TrueForAll(r=>r.Ramp),"curved ramp with rests");
  ramp.GroundB=new Vector3(0,10,24);Check(!RoutePlan.Build(ramp,out _,out var reason)&&reason=="rampSlope","ramp slope validation retained");
  var forced=ramp.Copy();forced.Ramp=false;forced.Points[0].ForceRamp=true;
  Check(RoutePlan.Build(forced,out var forcedPlan,out _)&&forcedPlan.Curves[0].Profile.Runs.TrueForAll(r=>r.Ramp),"forced curve uses the steep ramp profile");
  forced.Points[0].VerticalOut=1;
  Check(RoutePlan.Build(forced,out var gradedForced,out _)&&gradedForced.Curves[0].Profile.Runs.TrueForAll(r=>r.Ramp),"forced vertical curve remains step-free");
  ramp.GroundB=new Vector3(0,1,24);Check(RoutePlan.Build(ramp,out var cached,out _),"cache fixture");
  Check(RoutePlan.Build(ramp,out var same,out _)&&object.ReferenceEquals(cached,same),"unchanged route reuses plan");
  foreach(Action mutate in new Action[]{()=>ramp.Points[0].HandleOut+=Vector3.right,()=>ramp.Points[1].Offset+=.1f,()=>ramp.Width+=.1f,()=>ramp.Style=7,()=>ramp.Railing=9,()=>ramp.AutoLandings=false,()=>ramp.Ramp=false}){
   mutate();RoutePlan.Build(ramp,out var changed,out _);Check(!object.ReferenceEquals(cached,changed),"geometry input invalidates cache");cached=changed;
  }
  ramp.Ramp=true;RoutePlan.Build(ramp,out cached,out _);ramp.DeckColor=0xabcdef;RoutePlan.Build(ramp,out same,out _);Check(object.ReferenceEquals(cached,same),"tint does not recompute route");
  const int iterations=2000;var watch=System.Diagnostics.Stopwatch.StartNew();long allocated=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<iterations;i++)RoutePlan.BuildUncached(ramp,out _,out _);long uncachedBytes=GC.GetAllocatedBytesForCurrentThread()-allocated;double uncachedMs=watch.Elapsed.TotalMilliseconds;
  watch.Restart();allocated=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<iterations;i++)RoutePlan.Build(ramp,out _,out _);long cachedBytes=GC.GetAllocatedBytesForCurrentThread()-allocated;double cachedMs=watch.Elapsed.TotalMilliseconds;
  Check(cachedBytes<uncachedBytes/10,"repeat planning allocation reduction");Console.WriteLine($"Curve route microbenchmark {iterations}: uncached={uncachedMs:F2}ms/{uncachedBytes}B cached={cachedMs:F2}ms/{cachedBytes}B (not game FPS)");
  Console.WriteLine("PASS ascending/descending curved steps, landings, ramps, independent heights, graded save/template and walking seams");
  Console.WriteLine("PASS curve save v10, legacy v9, copy, template, walking seams and mixed stair junction");
 }
}
