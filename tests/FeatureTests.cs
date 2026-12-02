using System;
using System.IO;
using StairBuilder;
using UnityEngine;
using Unity.Entities;
static class FeatureTests {
 static int count;
 static void Check(bool ok,string message){count++;if(!ok)throw new Exception(message);}
 static void Reject(Action action,string message){bool rejected=false;try{action();}catch{rejected=true;}Check(rejected,message);}
 static void CopyRotation(){
  var gesture=new CopyRotationGesture();
  var start=new Vector3(10,3,15);var destination=new Vector3(17,5,19);
  {
   var pivot=start;var position=pivot;float angle=30;
   gesture.Begin(Vector2.zero,angle);
   bool Sample(float x,float y,Vector3? hit)=>gesture.Sample(new Vector2(x,y),hit,true,ref position,ref angle);
   Check(!Sample(1,2,start)&&!gesture.Dragged,"stationary right click stays a click");
   var offset=pivot-start;
   Check(Sample(0,8,destination)&&position==destination+offset&&angle==30,"vertical drag translates without turning");
   Check(Sample(24,9,start)&&position==pivot&&angle==42,"turn and follow in one frame");
   Check(Sample(-8,9,null)&&position==pivot&&angle==26,"missing world hit keeps last valid position");
   Check(Sample(-8,12,destination)&&position==destination+offset&&angle==26,"release at a new position with unchanged yaw");
   Check(!Sample(-8,12,destination),"stationary sample skips geometry update");
   gesture.Begin(Vector2.zero,angle);
   Check(!gesture.Dragged&&!Sample(0,0,destination)&&position==destination+offset&&angle==26,"next gesture starts at released pose");
   Check(gesture.Sample(new Vector2(12,0),start,false,ref position,ref angle)&&position==destination&&angle==32,"Gizmo rotation keeps its axis anchor");
   float remainder=0;
   Check(CopyRotationGesture.WheelSteps(30,120,ref remainder)==0&&CopyRotationGesture.WheelSteps(90,120,ref remainder)==1,"partial Windows wheel deltas make one degree");
   Check(CopyRotationGesture.WheelSteps(-2,1,ref remainder)==-2&&remainder==0,"normalized wheel preserves direction and multiple ticks");
   gesture.Begin(Vector2.zero,359);
   gesture.Nudge(2);
   Check(Sample(0,0,destination)&&angle==1&&gesture.Dragged,"wheel wraps at center and release does not cancel");
   Check(Sample(8,0,start)&&angle==5&&position==start,"drag keeps the wheel offset while following the cursor");
   gesture.Nudge(-1);
   Check(Sample(8,0,start)&&angle==4&&!Sample(8,0,start),"reverse wheel is applied once during drag");
  }
 }
 internal static void Run(){
  CopyRotation();
  var source=new Stair{Id=77,Width=5.1f,Style=5,Railing=5,DeckColor=0x123456,RailColor=0xabcdef,GroundA=new Vector3(100,30,200),GroundB=new Vector3(100,33,220),Area=new Entity{Index=42,Version=1}};
  source.AddedSupports.Add(.37f);source.SuppressedSupports.Add(200000);source.Points[0].Offset=2;
  var elevated=new Stair{Width=3,Style=6,GroundA=new Vector3(0,8,0),GroundB=new Vector3(0,8,30)};
  RoutePlan.Build(elevated,out var supportRoute,out _);
  var initial=SupportPlan.Build(supportRoute,3,p=>0,steel:true,style:6,stair:elevated);
  bool addedPier=false;
  for(int i=1;i<99;i++){
   elevated.AddedSupports.Clear();elevated.AddedSupports.Add(i/100f);
   var candidates=SupportPlan.Build(supportRoute,3,p=>0,steel:true,style:6,stair:elevated);
   var manualPier=candidates.Find(p=>p.Key==SupportPlan.ManualKey);
   if(manualPier!=null){Check(candidates.Count==initial.Count+1&&manualPier.Bottom<0&&manualPier.Top.y>7,"manual pier added below deck and reaches terrain");addedPier=true;break;}
  }
  Check(addedPier,"manual support fits between existing piers");
  Check(!SupportPlan.TryManual(supportRoute,elevated,new Vector3(0,8,15),p=>8,out _),"no support when deck rests on ground");
  var elevatedCopy=elevated.Copy();foreach(var p in elevatedCopy.Points)p.Ground+=new Vector3(100,0,200);
  RoutePlan.Build(elevatedCopy,out var movedRoute,out _);var movedSupports=SupportPlan.Build(movedRoute,3,p=>0,steel:true,style:6,stair:elevatedCopy);
  Check(movedSupports.Exists(p=>p.Key==SupportPlan.ManualKey&&p.Top.x==100&&p.Top.z>200),"manual support follows relocated route");
  var history=new EditHistory();var draft=source.Copy();history.Record(draft);
  draft.Width=4;draft.Style=6;draft.Points[1].Offset+=2;draft.AddedSupports.Add(.8f);draft.SuppressedSupports.Add(42);history.Record(draft);
  Check(history.CanUndo&&!history.CanRedo,"edit enables undo only");
  var undone=history.Undo();Check(undone.Width==source.Width&&undone.Style==source.Style&&undone.B==source.B&&!undone.SuppressedSupports.Contains(42)&&undone.AddedSupports.Count==source.AddedSupports.Count,"undo restores points style width supports");
  var redone=history.Redo();Check(EditHistory.Equal(redone,draft),"redo restores entire draft");
  redone.Points[0].Offset+=10;Check(EditHistory.Equal(history.Undo(),source),"history snapshots cannot be mutated by restored draft");
  var replacement=source.Copy();replacement.RailColor=0xff0000;history.Record(replacement);Check(!history.CanRedo,"new edit clears redo branch");
  history.Record(replacement.Copy());Check(EditHistory.Equal(history.Undo(),source),"no-op does not consume history");
  history.Clear();Check(!history.CanUndo&&!history.CanRedo,"new edit session clears history");
  string dir=Path.Combine(Path.GetFullPath("StairBuilder/tests"),"StairBuilder-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  string file=Path.Combine(dir,"templates.json");
  var library=new TemplateLibrary(file);library.Save(source,"데크 : 1");
  var copied=library.Items[0].Create();
  Check(copied.AddedSupports.Count==1&&copied.AddedSupports[0]==.37f&&copied.Id==0&&copied.Area==Entity.Null&&copied.ExtraPaths.Count==0,"copy excludes native city entities");
  Check(copied.A==Vector3.zero&&copied.B==source.B-source.A&&copied.Width==source.Width&&copied.Style==5&&copied.DeckColor==source.DeckColor&&copied.SuppressedSupports.SetEquals(source.SuppressedSupports),"template relative shape and appearance roundtrip");
  copied.Points[1].Ground+=Vector3.right;Check(source.B.x==100,"copy isolated from original");
  for(int i=1;i<50;i++)library.Save(source,"Template "+i);
  Reject(()=>library.Save(source,"51"),"limit 50");Check(new TemplateLibrary(file).Items.Count==50,"load full library");
  string id=library.Items[0].Id;source.Width=4.3f;library.Save(source,"데크 : 1",id);library.Rename(id,"Renamed");
  Check(library.Items.Count==50&&new TemplateLibrary(file).Find(id).Width==4.3f,"overwrite and rename at capacity");
  Reject(()=>library.Rename(id,"template 1"),"case insensitive duplicate");Reject(()=>library.Rename(id,"\n"),"empty invalid name");
  library.Delete(id);Check(new TemplateLibrary(file).Items.Count==49&&File.Exists(file+".bak"),"delete persisted with backup");
  library.Save(source,"Replacement");Check(library.Items.Count==50,"reuse freed slot");
  File.WriteAllText(file,"broken json");var corrupt=new TemplateLibrary(file);Check(corrupt.Failed,"corruption visible");Reject(()=>corrupt.Save(source,"No overwrite"),"corrupt library protected");Check(File.ReadAllText(file)=="broken json","original corrupt data retained");
  string blocked=Path.Combine(dir,"blocked");File.WriteAllText(blocked,"keep");var failed=new TemplateLibrary(Path.Combine(blocked,"templates.json"));Reject(()=>failed.Save(source,"write fail"),"write failure surfaced");Check(failed.Items.Count==0&&File.ReadAllText(blocked)=="keep","failed write leaves memory and file intact");
  // Remove only the unique test directory created above.
  Directory.Delete(dir,true);
  var landingRoute=new Stair{Width=8,GroundA=new Vector3(0,5,0),GroundB=new Vector3(0,5,6)};
  landingRoute.Points.Add(new StairPoint{Ground=new Vector3(0,5,12)});
  Check(RoutePlan.Build(landingRoute,out var plan,out _),"wide flat route valid");var piers=SupportPlan.Build(plan,8,_=>0);
  foreach(var pad in plan.Pads)Check(piers.Exists(x=>x.Key==pad.SupportId*1000),"wide landing central pier retained");
  foreach(float angle in new[]{45f,90f,135f}){
   var rails=new RailingPlan();var a=new RailingPlan.Bar{A=new Vector3(0,0,-5),B=Vector3.zero};var direction=new Vector3((float)Math.Sin(angle*Math.PI/180),0,(float)Math.Cos(angle*Math.PI/180));var b=new RailingPlan.Bar{A=Vector3.zero,B=direction*5};rails.Bars.Add(a);rails.Bars.Add(b);
   float sa=CurbJoin.Slope(rails,a,false),sb=CurbJoin.Slope(rails,b,true);
   foreach(float side in new[]{-.075f,.075f}){var pa=Vector3.right*side+Vector3.forward*(side*sa);var pb=Vector3.Cross(Vector3.up,direction)*side+direction*(side*sb);Check((pa-pb).sqrMagnitude<.000001f,"curb miter edges meet "+angle);}
   Check(CurbJoin.Slope(rails,a,true)==0&&CurbJoin.Slope(rails,b,false)==0,"free curb ends remain square");
  }
  Console.WriteLine("PASS "+count+" template persistence, landing and curb checks");
 }
}
