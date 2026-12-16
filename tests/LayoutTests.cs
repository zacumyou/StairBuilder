using System;
using StairBuilder;
using UnityEngine;
class Tests {
 static int checks;
 static void Check(bool condition,string label){checks++;if(!condition)throw new Exception(label);}
 static void Main(string[] args){
  foreach(float scale in new[]{.75f,1f,1.5f,2f}){
   var pin=new FloatingHover();
   Check(!pin.Update(Vector2.zero,0,scale,true)&&!pin.Update(Vector2.zero,.19f,scale,true),"no transient toolbar");
   Check(pin.Update(Vector2.zero,.21f,scale,true),"dwell");
   for(int k=1;k<=30;k++)Check(!pin.Update(new Vector2(k*.65f,k)*scale,.21f+k*.05f,scale,k%2==0)&&pin.Pinned,"slow approach over gap");
   Check(!pin.Update(Vector2.right*scale*60,2,scale,true)&&pin.Update(Vector2.right*scale*60,2.22f,scale,true),"switch after dwell");
   Check(!pin.Update(Vector2.right*scale*220,3,scale,false)&&!pin.Pinned,"leave target");
   Check(!pin.Update(Vector2.zero,4,scale,false)&&!pin.Update(Vector2.zero,4.3f,scale,false)&&!pin.Pinned,"no hit");
  }
  if(Array.IndexOf(args,"--wide-access")>=0){WideAccessSimulation.Run();return;}
  foreach(float width in new[]{1f,2f,6f,8f})
   foreach(float height in new[]{2f,3.4f,5f,8f})
    foreach(float run in new[]{3f,6f,10f,16f})
     foreach(bool allowRest in new[]{false,true}){
      var bridge=new Stair{Width=width,AutoLandings=allowRest,GroundB=new Vector3(0,height,run+width/2)};
      bridge.Points.Add(new StairPoint{Ground=new Vector3(24,height,run+width/2)});
      bridge.Points.Add(new StairPoint{Ground=new Vector3(24,0,0)});
      Check(RoutePlan.Build(bridge,out var route,out var reason),"compact footbridge "+reason);
      Check(WalkingPlan.Build(route,width).Areas.Count>0,"compact footbridge walking areas");
      foreach(var flight in route.Runs)
       if(!flight.Ramp)Check(Math.Abs(flight.Steps*flight.Rise-(flight.B.y-flight.A.y))<.001f,"compact flight endpoints");
     }
  AutoBridgeTests.Run();AutoWallTests.Run(); RailwayTests.Run();
  foreach(int width in new[]{1,2,3,4}){
   Check(Layout.Solve(3.6f,2.04f,width,out int n,out float h,out float d,out _),"standard flight");
   Check(n==12&&Math.Abs(n*h-2.04f)<1e-5f&&Math.Abs(n*d-3.6f)<1e-5f,"both endpoints fit");
   Check(Layout.Solve(5.1f,3f,width,out n,out h,out d,out _),"rounded riser count");
   Check(n==18&&Math.Abs(n*h-3)<1e-5f,"height not rounded away");
  }
  foreach(var pair in new[]{(1f,8f),(30f,1f),(1f,0f),(.1f,1f),(101f,10f),(float.NaN,3f),(3f,float.PositiveInfinity)})
   Check(!Layout.Solve(pair.Item1,pair.Item2,2,out _,out _,out _,out _),"invalid dimensions");
  Check(!Layout.Solve(3.6f,2.04f,32.1f,out _,out _,out _,out _),"unsupported width");
  for(int count=1;count<=180;count++){
   var p=Layout.Posts(count);Check(p[0]==0&&p[p.Length-1]==count-1,"terminal posts");
   for(int i=1;i<p.Length;i++)Check(p[i]>p[i-1]&&p[i]-p[i-1]<=4,"post interval and uniqueness");
  }
  var source=new Stair{AutoLandings=false,Id=12,GroundA=new Vector3(0,30,0),GroundB=new Vector3(0,35,5),OffsetA=2,OffsetB=0,Width=3};
  var draft=source.Copy();draft.OffsetA+=1;draft.GroundB=new Vector3(0,40,6);draft.Width=4;
  Check(source.OffsetA==2&&source.GroundB.y==35&&source.Width==3,"draft cancellation retains source");
  Check(draft.A.y==33,"PageUp is local ground plus offset");
  draft.OffsetA-=1;Check(draft.A.y==32,"PageDown inverse");
  Check(source.Solve(out _,out _,out _,out _),"ascending valid");
  var reverse=source.Copy();reverse.GroundA=source.GroundB;reverse.GroundB=source.GroundA;reverse.OffsetA=source.OffsetB;reverse.OffsetB=source.OffsetA;
  Check(reverse.Solve(out _,out _,out _,out _),"descending valid");
  Check(reverse.Low==source.Low&&reverse.High==source.High,"descending geometry normalization");
  var sixteen=new Stair{GroundB=new Vector3(0,2.72f,6.3f)};
  Check(RoutePlan.Build(sixteen,out var plan,out _),"sixteen with landing");
  Check(plan.Runs.Count==2&&plan.Runs[0].Steps==15&&plan.Runs[1].Steps==1&&plan.Pads.Count==1,"max fifteen steps");
  Check(Math.Abs(plan.Pads[0].Length-1.5f)<.001f,"landing length");
  Check((plan.Runs[1].B-sixteen.B).magnitude<.001f,"landing preserves endpoint");
  var fifteen=new Stair{GroundB=new Vector3(0,2.55f,4.5f)};
  Check(RoutePlan.Build(fifteen,out plan,out _)&&plan.Pads.Count==0&&plan.Runs.Count==1,"exactly fifteen no landing");
  var thirtyone=new Stair{GroundB=new Vector3(0,5.27f,12.3f)};
  Check(RoutePlan.Build(thirtyone,out plan,out _)&&plan.Pads.Count==2&&plan.Runs.Count==3,"thirty one two landings");
  foreach(var run in plan.Runs)Check(run.Steps<=15,"flight limit");
  var corner=new Stair{Width=2,GroundB=new Vector3(0,1.7f,5)};corner.Points.Add(new StairPoint{Ground=new Vector3(5,3.4f,5)});
  Check(RoutePlan.Build(corner,out plan,out _)&&plan.Runs.Count==2&&plan.Pads.Count==1,"L shaped route");
  Check((plan.Runs[0].B-new Vector3(0,1.7f,4)).magnitude<.001f,"corner entry reserve");
  Check((plan.Runs[1].A-new Vector3(1,1.7f,5)).magnitude<.001f,"corner exit reserve");
  var clone=corner.Copy();clone.Points[1].Ground=Vector3.one;clone.ExtraPaths.Add(default);Check(corner.Points[1].Ground.z==5&&corner.ExtraPaths.Count==0,"deep copy route and native refs");
  foreach(float width in new[]{1f,2f,4f,8f})foreach(float flatLength in new[]{.6f,.8f,1f}){
   var shortFlat=new Stair{Width=width,GroundA=Vector3.zero,GroundB=new Vector3(0,5,15)};
   Check(RoutePlan.Build(shortFlat,out var originalPlan,out _),"baseline 5m stair");
   shortFlat.Points.Add(new StairPoint{Ground=new Vector3(0,5,15+flatLength)});
   Check(RoutePlan.Build(shortFlat,out var extendedFlat,out _),"short elevated flat extension builds at every width");
   Check(extendedFlat.Steps==originalPlan.Steps&&Math.Abs(extendedFlat.Tread-originalPlan.Tread)<.00001f,"extension does not shorten or reshape preceding stair");
   Check(extendedFlat.Pads.Exists(p=>p.SupportId==101&&Math.Abs(p.Length-flatLength)<.0001f&&p.Center.y==5),"flat extension retains requested height and length");
   var shortWalk=WalkingPlan.Build(extendedFlat,width);
   Check(shortWalk.Areas.Exists(a=>Math.Abs(a.B.z-(15+flatLength))<.001f&&Math.Abs(a.B.y-(5+WalkProfile.Clearance))<.0001f),"walking corridor reaches short extension endpoint");
  }
  var shortRoute=new Stair{GroundB=new Vector3(0,3.4f,2)};Check(RoutePlan.Build(shortRoute,out plan,out _)&&plan.Runs.Count==1&&plan.Pads.Count==0,"compact stair without intermediate rest");
  var gesture=new BulldozerGesture();Check(gesture.Step(1,true,true,true,false,false,out int remove)&&remove==-1,"bulldozer captures press");Check(gesture.Step(1,true,false,false,true,true,out remove)&&remove==1,"bulldozer releases same target");
  gesture.Step(1,true,true,true,false,false,out remove);gesture.Step(2,true,false,false,true,true,out remove);Check(remove==-1,"drag to another stair cancels deletion");
  Check(!gesture.Step(1,true,true,true,false,true,out remove),"respect another tool capture");
  foreach(int width in new[]{1,2,3,4}){
   var flat=new Stair{Width=width,GroundA=new Vector3(0,5,0),GroundB=new Vector3(0,5,20)};
   Check(RoutePlan.Build(flat,out plan,out _)&&plan.Steps==0&&plan.Pads.Count==1,"standalone elevated walkway");
   Check(Layout.Finite(plan.Rise)&&Layout.Finite(plan.Tread),"flat metrics finite");
   var pad=plan.Pads[0];float side=width*.5f-.08f;
   foreach(float z in new[]{-9f,-1f,0f,1f,9f}){
    Check(!pad.IsOpening(pad.Center+new Vector3(side,0,z),Vector3.right,width),"right side retains rail");
    Check(!pad.IsOpening(pad.Center+new Vector3(-side,0,z),-Vector3.right,width),"left side retains rail");
   }
   Check(pad.IsOpening(pad.Center+Vector3.forward*9.92f,Vector3.forward,width),"walkway exit open");
   var bridge=new Stair{Width=width,GroundA=Vector3.zero,GroundB=new Vector3(0,5.1f,15)};
   bridge.Points.Add(new StairPoint{Ground=new Vector3(25,4.8f,15)});
   bridge.LevelPoint(2);
   bridge.Points.Add(new StairPoint{Ground=new Vector3(25,0,0)});
   Check(bridge.Point(2).y==bridge.Point(1).y&&Math.Abs(bridge.Points[2].Offset-.3f)<.001f,"level uses world height across uneven ground");
   Check(RoutePlan.Build(bridge,out plan,out _)&&plan.Runs.Count==4&&plan.Pads.Count==5,"up flat down overpass");
   Check(plan.Runs.TrueForAll(r=>r.Steps<=15),"overpass flight limit");
   var bend=plan.Pads[0];
   Check(bend.IsOpening(bend.Center-Vector3.forward*(width*.5f-.08f),-Vector3.forward,width),"bend entrance open");
   Check(bend.IsOpening(bend.Center+Vector3.right*(width*.5f-.08f),Vector3.right,width),"bend exit open");
   Check(!bend.IsOpening(bend.Center+Vector3.forward*(width*.5f-.08f),Vector3.forward,width),"bend outer end fenced");
   Check(!bend.IsOpening(bend.Center-Vector3.right*(width*.5f-.08f),-Vector3.right,width),"bend outer side fenced");
  }
  Check(RoutePlan.Build(thirtyone,out plan,out _),"walk profile source");
  foreach(var run in plan.Runs){
   var walk=WalkProfile.Run(run);
   Check(walk.Count==2,"one native area per flight; no tiny riser transitions");
   Check((walk[1]-walk[0]).magnitude>.2f,"native flight exceeds node tolerance");
   Check((walk[walk.Count-1]-(run.B+Vector3.up*WalkProfile.Clearance)).magnitude<.001f,"walk endpoint matches landing height");
  }
  foreach(var pad in plan.Pads){
   var walk=WalkProfile.Pad(pad);
   Check(walk.Count==3&&walk[0].y==walk[1].y&&walk[1].y==walk[2].y,"landing center and end nodes are coplanar");
  }
  foreach(int width in new[]{1,2,3,4})foreach(float angle in new[]{0f,45f,90f,-90f,110f}){
   var route=new Stair{Width=width,GroundB=new Vector3(0,2.72f,10)};
   var direction=new Vector3((float)Math.Sin(angle*Math.PI/180),0,(float)Math.Cos(angle*Math.PI/180));
   route.Points.Add(new StairPoint{Ground=route.B+direction*15});
   route.Points.Add(new StairPoint{Ground=route.Point(2)+direction*10-Vector3.up*2.72f});
   Check(RoutePlan.Build(route,out plan,out _),"railing connected route");
   var rails=RailingPlan.Build(plan,width);int openEnds=0;
   var ends=new System.Collections.Generic.List<Vector3>();
   foreach(var bar in rails.Bars)foreach(var p in new[]{bar.A,bar.B})if(!ends.Exists(x=>(x-p).sqrMagnitude<.000001f))ends.Add(p);
   foreach(var p in ends){
    int degree=0;foreach(var bar in rails.Bars){if((bar.A-p).sqrMagnitude<.000001f)degree++;if((bar.B-p).sqrMagnitude<.000001f)degree++;}
    Check(degree==1||degree==2,"no crossing or duplicate joint bars");
    if(degree==1)openEnds++;
   }
   if(openEnds!=4){Console.WriteLine($"RAIL width={width} angle={angle} ends={openEnds}");foreach(var p in ends){int degree=0;foreach(var bar in rails.Bars){if((bar.A-p).sqrMagnitude<.000001f)degree++;if((bar.B-p).sqrMagnitude<.000001f)degree++;}if(degree==1)Console.WriteLine(p);}}
   Check(openEnds==4,"only four terminal rail ends; no internal gaps");
   for(int i=0;i<rails.Posts.Count;i++)for(int j=i+1;j<rails.Posts.Count;j++)Check((rails.Posts[i]-rails.Posts[j]).sqrMagnitude>=.000001f,"shared corner posts unique");
  }
  var flatSupport=new Stair{Width=3,GroundA=new Vector3(0,5,0),GroundB=new Vector3(0,5,24)};
  Check(RoutePlan.Build(flatSupport,out plan,out _),"elevated flat support route");
  var piers=SupportPlan.Build(plan,3,_=>0);
  Check(piers.Count>=3,"long flat span gets distributed piers");
  var steelPiers=SupportPlan.Build(plan,3,_=>0,null,true);Check(steelPiers.Count>piers.Count,"steel uses closer support bays");var removedSteel=steelPiers[0].Key;Check(!SupportPlan.Build(plan,3,_=>0,new System.Collections.Generic.HashSet<int>{removedSteel},true).Exists(p=>p.Key==removedSteel),"steel frame suppression survives rebuild");
  foreach(var pier in piers)Check(pier.Bottom<0&&pier.ShaftTop.y>pier.Bottom,"pier reaches below ground");
  Check(SupportPlan.Build(plan,3,_=>5).Count==0,"ground supported deck needs no piers");
  flatSupport.Points.Add(new StairPoint{Ground=new Vector3(12,5,24)});
  Check(RoutePlan.Build(flatSupport,out plan,out _),"corner support route");
  piers=SupportPlan.Build(plan,3,p=>p.x*.03f);
  Check(piers.Exists(p=>Math.Abs(p.Top.x)<.01&&Math.Abs(p.Top.z-24)<.01),"corner has priority support");
  for(int i=0;i<piers.Count;i++)for(int j=i+1;j<piers.Count;j++){
   var delta=piers[i].Top-piers[j].Top;Check(new Vector2(delta.x,delta.z).magnitude>=2.55f-.001f,"nearby support candidates merged across pads");
  }
  int removed=piers[0].Key;
  var suppressed=SupportPlan.Build(plan,3,p=>p.x*.03f,new System.Collections.Generic.HashSet<int>{removed});
  Check(suppressed.Count==piers.Count-1&&!suppressed.Exists(p=>p.Key==removed),"removed support stays absent without replacement");
  var extended=flatSupport.Copy();extended.Points.Add(new StairPoint{Ground=new Vector3(12,5,36)});
  Check(RoutePlan.Build(extended,out var extendedPlan,out _),"extend existing supported route");
  var extendedPiers=SupportPlan.Build(extendedPlan,3,_=>0,new System.Collections.Generic.HashSet<int>{100000});
  Check(!extendedPiers.Exists(p=>p.Key==100000)&&extendedPlan.Pads.Exists(p=>p.SupportId==100),"earlier segment support identity survives an appended corner");
  Check(!SupportPlan.RemovedWithLastPoint(100000,3)&&SupportPlan.RemovedWithLastPoint(102000,3),"removing last point preserves earlier exclusions");
  var snapped=PointSnap.RightAngle(flatSupport,2,new Vector3(15,7,30));
  Check(Math.Abs(snapped.z-24)<.001f&&Math.Abs(snapped.x-15)<.001f&&snapped.y==7,"third point projects onto perpendicular and retains ground sample");
  Check(PointSnap.RightAngle(flatSupport,1,new Vector3(5,7,9))==new Vector3(5,7,9),"first segment remains free");
  var continueRaw=flatSupport.Point(1)+new Vector3(.2f,2,10);
  var continueSnap=PlacementSnap.Solve(flatSupport,2,continueRaw,true,true,true,.75f).Position;
  Check(Math.Abs(continueSnap.x-flatSupport.Point(1).x)<.001f&&Math.Abs(continueSnap.z-continueRaw.z)<.001f&&continueSnap.y==continueRaw.y,"orthogonal snap permits straight continuation and retains height");
  var movedEnd=flatSupport.Copy();movedEnd.Points[movedEnd.Points.Count-1].Ground+=new Vector3(2,0,0);var retained=movedEnd.B;
  movedEnd.Points.Add(movedEnd.Points[movedEnd.Points.Count-1].Copy());
  var previous=movedEnd.Point(movedEnd.Points.Count-2);var heading=previous-movedEnd.Point(movedEnd.Points.Count-3);heading.y=0;heading.Normalize();
  var extension=PlacementSnap.Solve(movedEnd,movedEnd.Points.Count-1,previous+heading*8,true,true,true,.75f);
  Check((extension.Position-(previous+heading*8)).sqrMagnitude<.0001f&&movedEnd.Point(movedEnd.Points.Count-2)==retained,"append after moved endpoint retains endpoint and permits straight extension");
  var inclinedSupport=new Stair{Width=2,AutoLandings=false,GroundA=new Vector3(0,2,0),GroundB=new Vector3(0,8,15)};
  Check(RoutePlan.Build(inclinedSupport,out plan,out _),"flight without flat landing");
  piers=SupportPlan.Build(plan,2,_=>0);
  Check(piers.Count>=2,"flight without landing gets spaced supports");
  var guideSnap=PlacementSnap.Solve(flatSupport,2,new Vector3(15,7,24.2f),true,false,false,.75f);
  Check(Math.Abs(guideSnap.Position.z-24)<.001f&&guideSnap.Lines.Exists(l=>l.Active),"direction snap activates nearby perpendicular guide");
  Check(PlacementSnap.Solve(flatSupport,2,new Vector3(15,7,26),true,false,false,.75f).Position==new Vector3(15,7,26),"outside tolerance remains free");
  Check(PlacementSnap.Solve(flatSupport,2,new Vector3(15,7,24.2f),false,false,false,.75f).Position==new Vector3(15,7,24.2f),"disabled snaps preserve cursor");
  Check(PlacementSnap.Solve(flatSupport,1,new Vector3(1,7,24),true,true,false,.75f).Lines.Count==0,"guides start at third point");
  guideSnap=PlacementSnap.Solve(flatSupport,2,new Vector3(15,7,30),true,true,true,.75f);
  Check(Math.Abs(guideSnap.Position.z-24)<.001f&&guideSnap.Position.y==7,"strict right angle wins over alignment and keeps height");
  var aligned=new Stair{GroundA=new Vector3(0,0,0),GroundB=new Vector3(10,0,0)};
  aligned.Points.Add(aligned.Points[1].Copy());aligned.Points[2].Ground=new Vector3(10,0,10);aligned.Points.Add(aligned.Points[2].Copy());
  guideSnap=PlacementSnap.Solve(aligned,3,new Vector3(.2f,7,10.2f),false,true,false,.75f);
  Check((guideSnap.Position-new Vector3(0,7,10)).sqrMagnitude<.0001f&&guideSnap.Lines.FindAll(l=>l.Active).Count==2,"alignment intersection across previous points");
  var parent=new Stair{GroundA=new Vector3(0,5,-12),GroundB=new Vector3(0,5,0)};parent.Id=99;parent.Points.Add(new StairPoint{Ground=new Vector3(0,5,12)});
  var median=new Stair{Id=102,GroundA=new Vector3(-14,5,0),GroundB=new Vector3(14,5,0),Width=2};
  Check(RoutePlan.Build(median,out var medianPlan,out _)&&medianPlan.BranchSegments==1,"level deck accepts access");
  var deck=BranchPlan.Deck(medianPlan,0);
  {
   var result=new PlacementSnap.Result();
   for(int angle=0;angle<360;angle+=5){
    float rad=angle*Mathf.Deg2Rad;
    var axis=new Vector3(Mathf.Cos(rad),0,Mathf.Sin(rad));
    var normal=Vector3.Cross(Vector3.up,axis);
    var center=new Vector3(1200,8,-2400);
    var bridge=new Stair{Id=71,GroundA=center-axis*14,GroundB=center+axis*14,Width=2};
    Check(RoutePlan.Build(bridge,out var route,out _),"rotated parent");
    var slab=BranchPlan.Deck(route,0);
    var basis=PlacementSnap.BranchAxis(bridge,0,slab);
    foreach(int sign in new[]{-1,1}){
     var foot=center+normal*(sign*11)-Vector3.up*5;
     var raw=foot+axis*6;
     PlacementSnap.Branch(result,center,basis,true,raw,true,true,.75f);
     Check((result.Position-foot).magnitude<.002f&&result.Position.y==raw.y&&result.Lines.Count==1&&result.Lines[0].Active,"locked branch");
     var start=BranchPlan.EdgeStart(bridge,center,center+BranchPlan.DeckSide(slab,center,result.Position));
     Check(Mathf.Abs(Vector3.Dot(result.Position-start,basis))<.002f,"perpendicular at attachment");
     var child=new Stair{Id=72,GroundA=start,GroundB=result.Position,Width=2};
     Check(BranchPlan.ContactMask(child,new[]{bridge})==1&&RoutePlan.Build(child,out var snappedPlan,out _)&&WalkingPlan.BuildConnected(snappedPlan,child,1).Areas.Count>0,"snapped walk");
     PlacementSnap.Branch(result,center,basis,true,raw,true,false,.75f);
     Check(result.Position==raw&&result.Lines.Count==0,"outside snap radius");
     PlacementSnap.Branch(result,center,basis,true,foot+axis*.5f,true,false,.75f);
     Check((result.Position-foot).magnitude<.002f&&result.Lines[0].Active,"soft snap");
     PlacementSnap.Branch(result,center,basis,true,raw,false,false,.75f);
     Check(result.Position==raw&&result.Lines.Count==0,"disabled");
     PlacementSnap.Branch(result,center,PlacementSnap.BranchAxis(bridge,1,null),false,center+axis*10+normal,true,true,.75f);
     Check((result.Position-center-axis*10).magnitude<.002f,"point continuation");
    }
   }
   var watch=System.Diagnostics.Stopwatch.StartNew();
   long allocated=GC.GetAllocatedBytesForCurrentThread();
   for(int n=0;n<100000;n++)PlacementSnap.Branch(result,deck.Center,deck.Forward,true,new Vector3(n%7,0,10),true,true,.75f);
   allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
   Console.WriteLine($"Branch snap 100k {watch.Elapsed.TotalMilliseconds:F2} ms {allocated} bytes");
  }
  Check(BranchPlan.DeckAt(medianPlan,new Vector3(0,5,1.1f))==null&&BranchPlan.DeckAt(medianPlan,new Vector3(0,4.8f,0))==null,"outside and underside");
  Check(!BranchPlan.Elevated(deck.Center,5)&&BranchPlan.Elevated(deck.Center,0),"ground filter");
  var taperedDeck=new RoutePlan.Pad{SupportId=100,Length=10,Width=4,WidthDelta=4,Forward=Vector3.right};
  var taperPlan=new RoutePlan{BranchSegments=1};taperPlan.Pads.Add(taperedDeck);
  Check(BranchPlan.DeckAt(taperPlan,new Vector3(-4,0,2))==null&&BranchPlan.DeckAt(taperPlan,new Vector3(4,0,2))==taperedDeck,"tapered hit");
  var hoverTimer=System.Diagnostics.Stopwatch.StartNew();
  long hoverBytes=System.GC.GetAllocatedBytesForCurrentThread();
  int foundDecks=0;
  for(int j=0;j<100000;j++)if(BranchPlan.DeckAt(medianPlan,new Vector3(j%25-12,5,0))!=null)foundDecks++;
  hoverBytes=System.GC.GetAllocatedBytesForCurrentThread()-hoverBytes;
  System.Console.WriteLine($"100k deck hits {foundDecks} in {hoverTimer.Elapsed.TotalMilliseconds:F2}ms, {hoverBytes} allocated bytes");
  Check(foundDecks==100000,"hover hits");
  var exits=new System.Collections.Generic.List<Stair>();
  foreach(float x in new[]{-7f,0f,7f})foreach(int side in new[]{-1,1}){
   var target=new Vector3(x+2,0,side*10);
   var hover=new Vector3(x,5,.45f);var anchor=BranchPlan.DeckOrigin(BranchPlan.DeckAt(medianPlan,hover),hover,2);
   var exit=BranchPlan.Create(median,0);
   exit.Id=200+exits.Count;
   exit.GroundA=BranchPlan.EdgeStart(median,anchor,anchor+BranchPlan.DeckSide(deck,anchor,target));
   Check(Mathf.Abs(exit.A.x-x)<.001f&&exit.A.z*side>.99f,"fixed opening on chosen side");
   exit.GroundB=target;
   Check(BranchPlan.ContactMask(exit,new[]{median})==1,"median exit connects only at deck");
   Check(RoutePlan.Build(exit,out var exitPlan,out _)&&WalkingPlan.BuildConnected(exitPlan,exit,1).Areas.Count>0,"exit walk");
   exits.Add(exit);
  }
  Check(BranchPlan.JunctionPads(median,exits).Count==6,"six independent access openings");
  exits.RemoveAt(2);
  Check(BranchPlan.JunctionPads(median,exits).Count==5,"remove one access");
  median.OffsetB=2;
  Check(RoutePlan.Build(median,out var slope,out _)&&slope.BranchSegments==0,"changed deck clears access mask");
  var branch=BranchPlan.Create(parent,1);branch.Points[1].Ground=new Vector3(12,0,0);
  Check(branch.Id==0&&branch.A==parent.Point(1)&&branch.Points[0]!=parent.Points[1],"branch owns new data and exact elevated origin");
  Check(branch.Points.Count==2&&branch.B==new Vector3(12,0,0),"branch contains only selected origin and user endpoint");
  Check(RoutePlan.Build(branch,out var branchPlan,out _),"direct branch slope is valid");
  Check(RoutePlan.Build(parent,out var parentPlan,out _),"parent landing valid");
  var openings=BranchPlan.JunctionPads(parent,new[]{branch});Check(openings.Count>0,"branch entrance opens parent landing");
  var closedRails=RailingPlan.Build(parentPlan,2);var openRails=closedRails.OpenJunctions(openings);
  bool CrossesExit(RailingPlan.Bar bar)=>Math.Abs(bar.A.x-.92f)<.001f&&Math.Abs(bar.B.x-.92f)<.001f&&Math.Min(bar.A.z,bar.B.z)<.8f&&Math.Max(bar.A.z,bar.B.z)>-.8f;
  Check(closedRails.Bars.Exists(CrossesExit)&&!openRails.Bars.Exists(CrossesExit),"junction railing opens only passage width");
  Check(openRails.Bars.Exists(b=>Math.Abs(b.A.x+.92f)<.001f&&Math.Abs(b.B.x+.92f)<.001f),"opposite landing railing retained");
  var movedBranch=branch.Copy();foreach(var p in movedBranch.Points)p.Offset+=2;
  Check(BranchPlan.JunctionPads(parent,new[]{movedBranch}).Count==0,"different elevation does not open railing");
  Check(BranchPlan.JunctionPads(parent,new[]{parent.Copy()}).Count==0,"editing self does not cut own railing");
  Check(BranchPlan.JunctionPads(parent,Array.Empty<Stair>()).Count==0,"deleted branch restores closed railing plan");
  RoutePlan.Build(parent,out var slabPlan,out _);var slabSupports=SupportPlan.Build(slabPlan,parent.Width,_=>0);
  Check(slabSupports.Count>0&&slabSupports.TrueForAll(p=>Math.Abs(p.Top.y-(5-.153f+.015f))<.0001f&&Math.Abs(p.Up.y-1)<.0001f),"flat slab supports bear horizontally on constant underside");
  var edge=BranchPlan.EdgeStart(parent,parent.Point(1),new Vector3(12,0,0));
  Check((edge-new Vector3(1,5,0)).sqrMagnitude<.0001f,"branch starts at existing platform edge, not its center");
  var angledEdge=BranchPlan.EdgeStart(parent,parent.Point(1),new Vector3(12,0,12));
  Check((angledEdge-new Vector3(1,5,1)).sqrMagnitude<.0001f,"diagonal branch intersects corner boundary");
  var alongEdge=BranchPlan.EdgeStart(parent,parent.Point(1),new Vector3(0,0,20));
  Check((alongEdge-new Vector3(0,5,12)).sqrMagnitude<.0001f,"edge follows union of contiguous pads");
  var edgeBranch=BranchPlan.Create(parent,1);edgeBranch.Points[0].Ground=edge;edgeBranch.Points[0].Offset=0;edgeBranch.Points[1].Ground=new Vector3(12,0,0);
  Check(edgeBranch.Points.Count==2&&BranchPlan.EdgeContact(edgeBranch,0,parent),"edge branch is two points and retains junction detection");
  var edgeRails=closedRails.OpenJunctions(BranchPlan.JunctionPads(parent,new[]{edgeBranch}));
  Check(!edgeRails.Bars.Exists(CrossesExit),"edge contact removes parent inset rail at passage");
  Check(BranchPlan.Shared(parent,edgeBranch).Count>0,"edge connection survives without saved parent metadata");
  var inherited=new StairPoint{Ground=new Vector3(0,20,0),Offset=5};float absolute=inherited.Ground.y+inherited.Offset;
  inherited.AtHeight(new Vector3(10,40,0),absolute);Check(inherited.Ground.y+inherited.Offset==25,"appended point retains absolute elevation over rising terrain");
  absolute+=1;inherited.AtHeight(new Vector3(20,2,0),absolute);Check(inherited.Ground.y+inherited.Offset==26,"PageUp adds one world metre independent of terrain");
  absolute-=1;inherited.AtHeight(new Vector3(20,200,0),absolute);Check(inherited.Ground.y+inherited.Offset==25,"PageDown and large ground delta preserve absolute height");
  var mergedWalk=new WalkingPlan();
  mergedWalk.Add(new Vector3(0,5,0),new Vector3(0,5,4),2);
  mergedWalk.Add(new Vector3(0,5,8),new Vector3(0,5,4),2);
  mergedWalk.Add(new Vector3(0,5,3),new Vector3(0,5,6),2);
  mergedWalk.Merge();Check(mergedWalk.Areas.Count==1&&Math.Abs(mergedWalk.Areas[0].B.z-8)<.001f,"merge reversed and overlapping flat strips");
  mergedWalk.Add(new Vector3(0,5,8),new Vector3(0,7,12),2);mergedWalk.Merge();
  Check(mergedWalk.Areas.Count==2,"retain slope boundary so landing remains flat");
  mergedWalk.Add(new Vector3(0,8,14),new Vector3(0,9,16),2);mergedWalk.Merge();
  Check(mergedWalk.Areas.Count==3,"do not bridge disconnected areas");
  var rests=new Stair{GroundA=Vector3.zero,GroundB=new Vector3(0,5.1f,15)};
  Check(RoutePlan.Build(rests,out var restPlan,out _),"rest route valid");
  var restWalk=WalkingPlan.Build(restPlan,2);
  Check(restWalk.Junctions.Count==0&&restWalk.Areas.Count==restPlan.Runs.Count+restPlan.Pads.Count,"no redundant automatic-rest center access, preserve height breaks");
  var flatRoute=new Stair{Points=new System.Collections.Generic.List<StairPoint>{new StairPoint(),new StairPoint{Ground=new Vector3(0,0,6)},new StairPoint{Ground=new Vector3(0,0,12)}}};
  RoutePlan.Build(flatRoute,out var flatPlan,out _);var flatWalk=WalkingPlan.Build(flatPlan,2);
  Check(flatWalk.Areas.Count==1,"three contiguous flat regions merge to one");
  var gentleRoute=new Stair{GroundB=new Vector3(0,1,30)};
  Check(RoutePlan.Build(gentleRoute,out var gentlePlan,out _)&&gentlePlan.Gentle&&gentlePlan.Runs.TrueForAll(x=>x.Ramp),"shallow stair becomes flagged sloped surface");
  Check(WalkingPlan.Build(gentlePlan,2).Areas.Count>0,"shallow surface has walking geometry");
  gentleRoute.GroundB=new Vector3(0,.05f,4);Check(RoutePlan.Build(gentleRoute,out gentlePlan,out _)&&gentlePlan.Gentle,"small positive rise allowed as slope");
  gentleRoute.GroundB=new Vector3(0,0,4);Check(RoutePlan.Build(gentleRoute,out gentlePlan,out _)&&!gentlePlan.Gentle&&gentlePlan.Runs.Count==0,"flat remains flat without warning");
  gentleRoute.GroundB=new Vector3(0,8,1);Check(RoutePlan.Build(gentleRoute,out var steepPlan,out _)&&steepPlan.Steps>0,"steep compact flight");
  var rampRoute=new Stair{Ramp=true,GroundB=new Vector3(0,1,20)};
  Check(RoutePlan.Build(rampRoute,out var rampPlan,out _)&&rampPlan.Runs.Count==3&&rampPlan.Pads.Count==2,"ramp continuous runs and automatic rests");
  Check(rampPlan.Runs.TrueForAll(x=>x.Ramp&&x.Steps==0),"ramp never generates steps");
  Check(RailingPlan.Build(rampPlan,2).Bars.Count>0,"ramp rails exist");
  rampRoute.GroundB=new Vector3(0,2,10);Check(!RoutePlan.Build(rampRoute,out _,out var rampError)&&rampError=="rampSlope","steep ramp rejected");
  StairSystem.RunPlacementLifecycle();SaveTests.Run();FeatureTests.Run();CurveIntegrationTests.Run();
  Console.WriteLine("PASS "+checks+" layout, endpoint, post-spacing and draft-isolation checks");
 }
}
