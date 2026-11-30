using System;
using System.Collections.Generic;
using System.Linq;
using StairBuilder;
using UnityEngine;
static class RailwayTests {
 static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
 internal static void Run(){
  foreach(bool ramp in new[]{false,true})foreach(float width in new[]{1f,2.7f,8f}){
   var s=new Stair{Id=1,Style=7,Railing=-1,Ramp=ramp,Width=width,GroundB=new Vector3(0,ramp?1:3,ramp?18:8)};
   Require(s.EffectiveRailing==9,"railway automatic mesh railing");
   var tape=new SaveTape();SaveCodec.Write(tape,2,new List<Stair>{s});var restored=SaveCodec.Read(tape,out _)[0];
   Require(restored.Style==7&&restored.EffectiveRailing==9&&restored.Width==width&&restored.Ramp==ramp,"railway save roundtrip");
   s.Railing=9;tape=new SaveTape();SaveCodec.Write(tape,2,new List<Stair>{s});Require(SaveCodec.Read(tape,out _)[0].Railing==9,"explicit mesh fence saved");
   var template=StairTemplate.From(s,"Railway").Create();Require(template.Style==7&&template.Railing==9&&template.Ramp==ramp,"railway template roundtrip");
   Require(RoutePlan.Build(s,out var route,out _),"railway route");
   var rail=RailingPlan.Build(route,width,true,MeshFencePlan.PostSpacing);
   foreach(var bar in rail.Bars)foreach(var sign in MeshFencePlan.Signs(bar.A,bar.B)){
    var basePoint=sign-Vector3.up*1.35f;var d=bar.B-bar.A;
    float t=Vector3.Dot(basePoint-bar.A,d)/d.sqrMagnitude;
    Require(t>0&&t<1&&(basePoint-Vector3.Lerp(bar.A,bar.B,t)).magnitude<.001f,"sign follows slope without leaving segment");
    Require(rail.Posts.All(p=>new Vector2(p.x-basePoint.x,p.z-basePoint.z).magnitude>.18f),"sign clears vertical posts");
   }
   var old=s.Copy();old.Style=6;
   var expected=SupportPlan.Build(route,width,p=>-3,steel:true,style:6,stair:old);
   var actual=SupportPlan.Build(route,width,p=>-3,steel:true,style:7,stair:s);
   Require(expected.Count==actual.Count&&expected.Zip(actual,(a,b)=>(a.Top-b.Top).magnitude<.001f).All(v=>v),"railway bearings meet matching beam depth");
  }
  Require(!MeshFencePlan.Signs(Vector3.zero,new Vector3(0,0,.6f)).Any(),"no sign on short fragments");
  Console.WriteLine("PASS railway save, explicit/automatic rail, slope signs, post clearance and supports");
 }
}
