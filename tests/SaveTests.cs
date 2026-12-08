using System;
using System.Collections.Generic;
using System.IO;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using StairBuilder;
// Small I/O boundary stand-in: production codec code is compiled unchanged.
namespace Colossal.Serialization.Entities {
 public interface IWriter {void Write(int v);void Write(float v);void Write(bool v);void Write(float3 v);void Write(Entity v);}
 public interface IReader {void Read(out int v);void Read(out float v);void Read(out bool v);void Read(out float3 v);void Read(out Entity v);}
}
class SaveTape:Colossal.Serialization.Entities.IWriter,Colossal.Serialization.Entities.IReader {
 internal List<object> Values=new List<object>();int offset;internal int EntityShift;
 public void Write(int v)=>Values.Add(v);public void Write(float v)=>Values.Add(v);public void Write(bool v)=>Values.Add(v);public void Write(float3 v)=>Values.Add(v);public void Write(Entity v)=>Values.Add(v);
 public void Read(out int v)=>v=(int)Values[offset++];public void Read(out float v)=>v=(float)Values[offset++];public void Read(out bool v)=>v=(bool)Values[offset++];public void Read(out float3 v)=>v=(float3)Values[offset++];public void Read(out Entity v){v=(Entity)Values[offset++];if(v!=Entity.Null)v.Index+=EntityShift;}
}
static class SaveTests {
 static SaveTape Legacy(SaveTape source){var tape=new SaveTape{Values=source.Values.GetRange(0,source.Values.Count-3)};tape.Values[4]=(int)(float)tape.Values[4];return tape;}
 static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static void CheckPointWidths(){
  var stair=new Stair{Id=1,Width=6,GroundB=Vector3.forward*16};
  stair.Points.Add(new StairPoint{Ground=Vector3.forward*40});
  var original=stair.Copy();var history=new EditHistory();history.Record(stair);
  Require(RoutePlan.Build(stair,out var previous,out _),"uniform route");
  stair.SetPointWidths(stair.EditedWidths(1,9,false));history.Record(stair);
  Require(RoutePlan.Build(stair,out var plan,out _)&&plan!=previous&&plan.NodeWidths[0]==6&&plan.NodeWidths[1]==9&&plan.NodeWidths[2]==6,"middle width invalidates route with equal endpoints");
  Require(!EditHistory.Equal(original,stair)&&history.Undo().MaxWidth==6&&history.Redo().MaxWidth==9,"point widths retained by history");
  Require(plan.Pads.Find(p=>p.SupportId==1).PassageWidth==9&&BranchPlan.Create(stair,1).Width==9,"landing and branch use the selected width");
  var walk=WalkingPlan.Build(plan,6);Require(walk.Areas.Exists(a=>a.Outline!=null&&Array.Exists(a.Outline,v=>Math.Abs(v.x-4.2f)<.001f)),"walking corridor expands at middle point");
  var rails=RailingPlan.Build(plan,6,true);Require(rails.Posts.Exists(p=>Mathf.Abs(Mathf.Abs(p.x)-4.42f)<.001f),"rail follows wide landing");
  var tape=new SaveTape();SaveCodec.Write(tape,2,new List<Stair>{stair});
  Require((int)tape.Values[0]==13&&EditHistory.Equal(stair,SaveCodec.Read(tape,out _)[0]),"schema 13 round trip");
  Require(StairTemplate.From(stair,"points").Create().SelectedWidth(1)==9,"template point width");
  var clone=stair.Copy();clone.AppendPoint(false);
  Require(clone.SelectedWidth(1)==9&&clone.SelectedWidth(2)==6&&clone.FinishWidth==6,"append keeps previous widths");
  clone.RemoveLastPoint();clone.RemoveLastPoint();Require(clone.FinishWidth==9&&stair.FinishWidth==6,"remove promotes correct width without editing original");
  stair.SetPointWidths(stair.EditedWidths(-1,30,true));
  Require(stair.Width==29&&stair.SelectedWidth(1)==32&&stair.FinishWidth==29,"relative whole width respects widest point");
  stair.SetPointWidths(stair.EditedWidths(-1,4,false));Require(stair.Width==4&&stair.MaxWidth==4&&!stair.HasPointWidths,"absolute entry resets every point");
  var legacy=original.Copy();legacy.EndWidth=16;
  var old=new SaveTape();SaveCodec.Write(old,2,new List<Stair>{legacy});var migrated=SaveCodec.Read(old,out _)[0];
  Require((int)old.Values[0]==12&&migrated.SelectedWidth(1)==10,"v12 distance interpolation retained");
  migrated.Points[1].Ground=Vector3.forward*20;Require(migrated.SelectedWidth(1)==10,"legacy width stays on the moved point");
  migrated.Points[0].Curved=true;CurveSpan.SetGuide(migrated.Points[0],migrated.A,new Vector3(3,0,10),migrated.Point(1));
  Require(RoutePlan.Build(migrated,out var curved,out _)&&curved.Curves[0].WidthB==10&&WalkingPlan.Build(curved,6).Areas.Count==1,"curved span joins selected width");
  Console.WriteLine("PASS per-point widths: intermediate landing, walking, railing, curve, bounds, history, copy, save, template and legacy migration");
 }
 static void CheckForcedRampSegments(){
  var mixed=new Stair{Id=1,GroundB=new Vector3(0,2,6)};
  mixed.AppendPoint(false);
  mixed.GroundB=new Vector3(0,4,13);
  Require(RoutePlan.Build(mixed,out var stairs,out _)&&stairs.Runs.TrueForAll(r=>!r.Ramp),"mixed route starts with a pair of stairs");
  var history=new EditHistory();
  history.Record(mixed);
  mixed.Points[0].ForceRamp=true;
  history.Record(mixed);
  Require(RoutePlan.Build(mixed,out var plan,out _)&&plan!=stairs&&plan.Runs.Exists(r=>r.Ramp&&r.SupportId<16)&&
   plan.Runs.Exists(r=>!r.Ramp&&r.SupportId>=16),"forced steep ramp preserves the adjacent staircase and refreshes the plan");
  Require(WalkingPlan.Build(plan,mixed.Width).Areas.Count>0&&RailingPlan.Build(plan,mixed.Width,true).Posts.Count>0,"mixed ramp and stairs have walking and railing geometry");
  Require(history.Undo().ForcedRampSegments==0&&history.Redo().ForcedRampSegments==1,"undo and redo restore the segment flag");
  Require(StairTemplate.From(mixed,"mixed").Create().ForcedRampSegments==1&&mixed.Copy().ForcedRampSegments==1,"template and copy retain forced ramp");
  Require(BranchPlan.Create(mixed,0).ForcedRampSegments==0,"new branch does not inherit the parent segment override");
  var normal=new Stair{Id=2,GroundB=Vector3.forward*4};
  var tape=new SaveTape();
  SaveCodec.Write(tape,3,new List<Stair>{mixed,normal});
  var loaded=SaveCodec.Read(tape,out _);
  Require((int)tape.Values[0]==14&&loaded[0].ForcedRampSegments==1&&loaded[1].ForcedRampSegments==0,"schema14 keeps mixed records aligned");
  var oldTape=new SaveTape();
  SaveCodec.Write(oldTape,3,new List<Stair>{normal});
  Require((int)oldTape.Values[0]==9&&SaveCodec.Read(oldTape,out _)[0].ForcedRampSegments==0,"old layout keeps its existing schema");
  Require(!mixed.ReadForcedRampSegments(4)&&!mixed.ReadForcedRampSegments(-1)&&mixed.ForcedRampSegments==1,"invalid mask cannot modify an existing design");
  mixed.Points[1].ForceRamp=true;
  mixed.RemoveLastPoint();
  mixed.AppendPoint(false);
  Require(mixed.ForcedRampSegments==1,"removed ramp does not transfer to a new segment");
  Console.WriteLine("PASS selected steep ramp, adjacent stair, walking, railing, undo, template and schema14");
 }
 internal static void Run(){
  var s=new Stair{Id=1,GroundB=new Vector3(0,1.7f,5),Area=new Entity{Index=10,Version=1}};s.Points.Add(new StairPoint{Ground=new Vector3(5,2.4f,5),Offset=1});s.ExtraPaths.Add(new Entity{Index=20,Version=1});
  s.SuppressedSupports.Add(0);s.SuppressedSupports.Add(1000001);
  var tape=new SaveTape{EntityShift=100};SaveCodec.Write(tape,2,new List<Stair>{s});var list=SaveCodec.Read(tape,out int next);
  Require(next==2&&list.Count==1&&list[0].Points.Count==3&&list[0].Points[2].Offset==1&&list[0].AutoLandings,"multi point save roundtrip");
  Require(list[0].Area.Index==110&&list[0].ExtraPaths[0].Index==120,"all native references pass through reader remapping");
  Require(list[0].SuppressedSupports.SetEquals(s.SuppressedSupports),"removed supports survive save/load");
  var copy=s.Copy();copy.SuppressedSupports.Clear();Require(s.SuppressedSupports.Count==2,"support edit cancellation cannot mutate original");
  var v3=Legacy(tape);v3.Values.RemoveRange(6,4);v3.Values[0]=3;Require(!SaveCodec.Read(v3,out _)[0].Ramp,"v3 stays stairs");
  var v2=new SaveTape{Values=v3.Values.GetRange(0,v3.Values.Count-3)};v2.Values[0]=2;
  Require(SaveCodec.Read(v2,out _)[0].SuppressedSupports.Count==0,"v2 saves gain an empty support exclusion list");
  var badSupports=new SaveTape{Values=new List<object>(tape.Values)};badSupports.Values[badSupports.Values.Count-4]=0;
  bool badKeys=false;try{SaveCodec.Read(badSupports,out _);}catch(InvalidDataException){badKeys=true;}Require(badKeys,"duplicate support IDs rejected");
  var ramp=new Stair{Id=1,Ramp=true,Style=3,GroundB=new Vector3(0,1,20)};var rt=new SaveTape();SaveCodec.Write(rt,2,new List<Stair>{ramp});var restored=SaveCodec.Read(rt,out _)[0];Require(restored.Ramp&&restored.Style==3,"ramp and style saved in v5");var v4=Legacy(rt);v4.Values[0]=4;v4.Values.RemoveRange(7,3);Require(SaveCodec.Read(v4,out _)[0].Style==0,"v4 preserves classic style");
  var mixed=new Stair{Id=1,Style=1,Solid=true,Railing=3,GroundB=new Vector3(0,3,8)};var mt=new SaveTape();SaveCodec.Write(mt,2,new List<Stair>{mixed});var mr=SaveCodec.Read(mt,out _)[0];Require(mr.Solid&&mr.Railing==3&&mr.Style==1,"solid and mixed railing v6 roundtrip");Require(BranchPlan.Create(mixed,0).Solid&&BranchPlan.Create(mixed,0).Railing==3,"branch inherits foundation and rail");
  var v5=Legacy(mt);v5.Values[0]=5;v5.Values.RemoveRange(8,2);var legacy5=SaveCodec.Read(v5,out _)[0];Require(!legacy5.Solid&&legacy5.Railing==-1&&legacy5.EffectiveRailing==2,"v5 keeps existing modern appearance");
  var badRail=new SaveTape{Values=new List<object>(mt.Values)};badRail.Values[9]=99;bool railRejected=false;try{SaveCodec.Read(badRail,out _);}catch(InvalidDataException){railRejected=true;}Require(railRejected,"unknown railing rejected");
  var v6=Legacy(mt);v6.Values[0]=6;var old6=SaveCodec.Read(v6,out _)[0];Require(old6.DeckColor==-1&&old6.RailColor==-1,"v6 preserves authored colors");
  mixed.DeckColor=0x35a6ff;mixed.RailColor=0xe07836;var colored=new SaveTape();SaveCodec.Write(colored,2,new List<Stair>{mixed});var cr=SaveCodec.Read(colored,out _)[0];Require(cr.DeckColor==mixed.DeckColor&&cr.RailColor==mixed.RailColor,"both colors survive v7");
  Require(BranchPlan.Create(mixed,0).RailColor==mixed.RailColor&&BranchPlan.Create(mixed,0).DeckColor==mixed.DeckColor,"branch inherits both colors");var colorCopy=mixed.Copy();colorCopy.DeckColor=0;Require(mixed.DeckColor==0x35a6ff,"cancelled draft does not recolor original");
  foreach(int invalid in new[]{-2,0x1000000}){var corrupt=new SaveTape{Values=new List<object>(colored.Values)};corrupt.Values[corrupt.Values.Count-2]=invalid;bool colorRejected=false;try{SaveCodec.Read(corrupt,out _);}catch(InvalidDataException){colorRejected=true;}Require(colorRejected,"invalid color rejected");}
  mixed.Railing=0;Require(mixed.EffectiveRailing==0,"explicit no railing");mixed.Railing=5;Require(mixed.EffectiveRailing==5,"explicit curb");
  var steel=new Stair{Id=1,Width=1,Style=4,GroundB=new Vector3(0,3,8)};var st=new SaveTape();SaveCodec.Write(st,2,new List<Stair>{steel});var steelRead=SaveCodec.Read(st,out _)[0];Require(steelRead.Style==4&&steelRead.Width==1,"1m steel style roundtrip");
  var wood=new Stair{Id=1,Style=5,Railing=7,DeckColor=0xabcdef,GroundB=new Vector3(0,3,8)};var wt=new SaveTape();SaveCodec.Write(wt,2,new List<Stair>{wood});var wr=SaveCodec.Read(wt,out _)[0];Require(wr.Style==5&&wr.Railing==7&&wr.DeckColor==0xabcdef,"wood style, rail and color roundtrip");wood.Railing=-1;Require(wood.EffectiveRailing==7&&BranchPlan.Create(wood,0).Style==5,"wood automatic railing and branch");
  foreach(float width in new[]{1f,1.1f,2.7f,4.1f,8f,12f,32f}){var fractional=new Stair{Id=1,Width=width,GroundB=new Vector3(0,3,18)};var ft=new SaveTape();SaveCodec.Write(ft,2,new List<Stair>{fractional});Require(SaveCodec.Read(ft,out _)[0].Width==width,"fractional width roundtrip");Require(RoutePlan.Build(fractional,out var fp,out _)&&WalkingPlan.Build(fp,width).Areas.TrueForAll(a=>a.Width>=width),"fractional walking geometry");}
  var v7=new SaveTape{Values=new List<object>(colored.Values)};v7.Values.RemoveAt(v7.Values.Count-1);v7.Values[0]=7;v7.Values[4]=(int)(float)v7.Values[4];Require(SaveCodec.Read(v7,out _)[0].Width==2,"v7 integer width migrates");
  foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,.9f,32.1f}){var tapeBad=new SaveTape{Values=new List<object>(colored.Values)};tapeBad.Values[4]=invalid;bool rejectedWidth=false;try{SaveCodec.Read(tapeBad,out _);}catch(InvalidDataException){rejectedWidth=true;}Require(rejectedWidth,"invalid saved width rejected");}
  Require(WidthPolicy.Drag(2f,.36f)==2.4f&&WidthPolicy.Drag(2f,-10)==1f&&WidthPolicy.Drag(2f,40)==32f,"drag tenths and bounds");
  var fan=new Stair{Id=1,Width=6,EndWidth=8,GroundB=new Vector3(0,3.4f,9)};
  Require(RoutePlan.Build(fan,out var fanPlan,out _)&&fanPlan.Runs.Count==2,"taper with intermediate rest");
  var first=fanPlan.Runs[0];var last=fanPlan.Runs[1];var rest=fanPlan.Pads[0];
  Require(first.WidthA==6&&last.WidthB==8&&Mathf.Abs(first.WidthB-rest.WidthAt(-rest.Length*.5f))<.0001f&&Mathf.Abs(last.WidthA-rest.WidthAt(rest.Length*.5f))<.0001f,"continuous taper across the rest");
  var walk=WalkingPlan.Build(fanPlan,6);Require(walk.Areas.Count==3&&Mathf.Abs((walk.Areas[0].Outline[0]-walk.Areas[0].Outline[1]).magnitude-5.4f)<.0001f,"walking footprint follows start width without added areas");
  var bars=RailingPlan.Build(fanPlan,6,true);Require(bars.Posts.Exists(p=>Mathf.Abs(p.z-9)<.001f&&Mathf.Abs(Mathf.Abs(p.x)-3.92f)<.001f),"rail ends match taper");
  var both=new SaveTape();SaveCodec.Write(both,3,new List<Stair>{fan,new Stair{Id=2,GroundB=Vector3.forward*4}});var read=SaveCodec.Read(both,out _);
  Require(read[0].FinishWidth==8&&read[1].FinishWidth==2&&StairTemplate.From(fan,"fan").Create().FinishWidth==8,"mixed widths survive save and copy");
  fan.EndWidth=12;Require(RoutePlan.Build(fan,out var changedPlan,out _)&&changedPlan!=fanPlan&&changedPlan.Runs[1].WidthB==12,"width change invalidates route cache");
  CheckPointWidths();
  CheckForcedRampSegments();
  var second=mixed.Copy();second.Id=2;second.DeckColor=-1;second.RailColor=0xffffff;var multiple=new SaveTape();SaveCodec.Write(multiple,3,new List<Stair>{mixed,second});var pair=SaveCodec.Read(multiple,out int pairNext);Require(pairNext==3&&pair.Count==2&&pair[0].DeckColor==mixed.DeckColor&&pair[1].DeckColor==-1&&pair[1].RailColor==0xffffff,"multi-record color alignment and defaults");
  var old=new SaveTape();old.Write(1);old.Write(2);old.Write(1);old.Write(1);old.Write(2);old.Write(new float3(0,0,0));old.Write(new float3(0,3.4f,6));old.Write(0f);old.Write(0f);old.Write(Entity.Null);old.Write(Entity.Null);old.Write(Entity.Null);
  var legacy=SaveCodec.Read(old,out next)[0];Require(!legacy.AutoLandings&&legacy.Points.Count==2&&RoutePlan.Build(legacy,out var plan,out _)&&plan.Pads.Count==0,"legacy geometry does not gain landings on load");
  var bad=new SaveTape();bad.Write(2);bad.Write(2);bad.Write(1);bad.Write(1);bad.Write(2);bad.Write(true);bad.Write(1000000);
  bool rejected=false;try{SaveCodec.Read(bad,out next);}catch(InvalidDataException){rejected=true;}Require(rejected,"reject excessive point allocation");
  var manual=mixed.Copy();manual.AddedSupports.Add(.37f);var manualSecond=manual.Copy();manualSecond.Id=2;manualSecond.AddedSupports.Add(.72f);
  var manualTape=new SaveTape();SaveCodec.Write(manualTape,3,new List<Stair>{manual,manualSecond});var manualRead=SaveCodec.Read(manualTape,out _);
  Require(manualRead[0].AddedSupports.Count==1&&manualRead[1].AddedSupports.Count==2&&manualRead[1].AddedSupports[1]==.72f,"manual supports multi-record save/load");
  var independent=manual.Copy();independent.AddedSupports.Clear();Require(manual.AddedSupports.Count==1,"manual support draft isolation");
  var legacy8=new SaveTape{Values=new List<object>(colored.Values)};legacy8.Values[0]=8;legacy8.Values.RemoveAt(legacy8.Values.Count-1);Require(SaveCodec.Read(legacy8,out _)[0].AddedSupports.Count==0,"v8 has no manual supports");
  foreach(float invalid in new[]{float.NaN,-1f,32f}){var invalidTape=new SaveTape();var invalidStair=manual.Copy();invalidStair.AddedSupports[0]=invalid;SaveCodec.Write(invalidTape,2,new List<Stair>{invalidStair});bool badAnchor=false;try{SaveCodec.Read(invalidTape,out _);}catch(InvalidDataException){badAnchor=true;}Require(badAnchor,"reject invalid support anchors");}
  Console.WriteLine("PASS save v3 support exclusions, draft isolation, v1/v2 migration, native remap and corrupt count/key rejection");
 }
}

