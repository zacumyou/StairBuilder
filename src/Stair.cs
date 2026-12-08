using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
namespace StairBuilder {
internal sealed class StairPoint {internal Vector3 Ground;internal float Offset,Width;internal bool Curved,ForceRamp;internal float VerticalOut,VerticalIn;internal Vector3 HandleOut,HandleIn;internal void AtHeight(Vector3 ground,float height){Ground=ground;Offset=height-ground.y;}internal StairPoint Copy()=>(StairPoint)MemberwiseClone();}
internal sealed class Stair {
 // Runtime only. A loaded stair must validate its native connections on the first edit.
 internal int NativeContactMask=-1;
 internal int Id,Style;internal RoutePlan RenderPlan;internal float Width=2,EndWidth;
 internal float FinishWidth=>EndWidth==0?Width:EndWidth;
 // Endpoints keep their pre-v13 representation. Interior overrides belong to the points.
 internal bool HasPointWidths=>Points.Exists(p=>p.Width!=0);
 internal float MinWidth=>WidthBound(false);
 internal float MaxWidth=>WidthBound(true);
 float WidthBound(bool maximum){
  float bound=maximum?Mathf.Max(Width,FinishWidth):Mathf.Min(Width,FinishWidth);
  for(int i=1;i<Points.Count-1;i++)if(Points[i].Width!=0)
   bound=maximum?Mathf.Max(bound,Points[i].Width):Mathf.Min(bound,Points[i].Width);
  return bound;
 }
 internal float[] PointWidths(){
  var widths=new float[Points.Count];
  widths[0]=Width;widths[widths.Length-1]=FinishWidth;
  bool interpolate=false;
  for(int i=1;i<widths.Length-1;i++){
   widths[i]=Points[i].Width;
   if(widths[i]==0){widths[i]=Width;interpolate|=Width!=FinishWidth;}
  }
  if(interpolate){
   // Old tapered stairs distributed width by horizontal travel, including curved spans.
   var distance=new float[widths.Length];
   for(int i=1;i<distance.Length;i++){
    var delta=Point(i)-Point(i-1);delta.y=0;
    distance[i]=distance[i-1]+(Points[i-1].Curved?CurveSpan.From(this,i-1).HorizontalLength:delta.magnitude);
   }
   float total=distance[distance.Length-1];
   for(int i=1;i<widths.Length-1;i++)if(Points[i].Width==0&&total>0)
    widths[i]=Mathf.Lerp(Width,FinishWidth,distance[i]/total);
  }
  return widths;
 }
 internal void SetPointWidths(float[] widths){
  Width=widths[0];float last=widths[widths.Length-1];
  EndWidth=last==Width?0:last;
  for(int i=1;i<Points.Count-1;i++)Points[i].Width=last==Width&&widths[i]==Width?0:widths[i];
 }
 // A whole-width step shifts the profile together. Direct entry sets an absolute width.
 internal float[] EditedWidths(int index,float value,bool relative){
  var widths=PointWidths();
  if(index<0&&relative)value=Mathf.Clamp(value,WidthPolicy.Min-MinWidth,WidthPolicy.Max-MaxWidth);
  bool changed=false;
  for(int i=0;i<widths.Length;i++){
   if(index>=0&&i!=index)continue;
   float next=index<0&&relative?Mathf.Clamp(widths[i]+value,WidthPolicy.Min,WidthPolicy.Max):
    WidthPolicy.Snap(relative?widths[i]+value:value);
   changed|=next!=widths[i];widths[i]=next;
  }
  return changed?widths:null;
 }
 internal float SelectedWidth(int index){
  if(index<=0)return Width;
  if(index>=Points.Count-1)return FinishWidth;
  if(Points[index].Width!=0)return Points[index].Width;
  if(Width==FinishWidth)return Width;
  return RoutePlan.Build(this,out var route,out _)&&route.NodeWidths!=null?route.NodeWidths[index]:Width;
 }
 internal void RemoveLastPoint(){
  var widths=PointWidths();
  Points.RemoveAt(Points.Count-1);
  Points[Points.Count-1].Curved=false;
  Points[Points.Count-1].ForceRamp=false;
  Points[Points.Count-1].Width=0;
  System.Array.Resize(ref widths,Points.Count);
  SetPointWidths(widths);
 }
 internal bool Solid;internal int Railing=-1;
 internal int DeckColor=-1,RailColor=-1; // -1 keeps the authored material; otherwise packed sRGB.
 internal int EffectiveRailing=>Railing>=0?Railing:Style==7?9:Style==6?8:Style==5?7:Style==1?2:Style==2?3:Style==3?6:Style==4?4:1;internal bool AutoLandings=true;internal bool Ramp;
 internal List<StairPoint> Points=new List<StairPoint>{new StairPoint(),new StairPoint()};
 internal List<Entity> ExtraPaths=new List<Entity>();
 // Segment index + normalized distance, independent of world placement.
 internal List<float> AddedSupports=new List<float>();
 internal HashSet<int> SuppressedSupports=new HashSet<int>();
 internal bool HasCurves=>Points.Exists(p=>p.Curved);
 internal int ForcedRampSegments{
  get{
   int mask=0;
   for(int i=0;i<Points.Count-1;i++)if(Points[i].ForceRamp)mask|=1<<i;
   return mask;
  }
 }
 internal bool ReadForcedRampSegments(int mask){
  if(mask<0||mask>>(Points.Count-1)!=0)return false;
  for(int i=0;i<Points.Count-1;i++)Points[i].ForceRamp=(mask&(1<<i))!=0;
  return true;
 }
 internal Vector3 GroundA {get=>Points[0].Ground;set=>Points[0].Ground=value;}
 internal Vector3 GroundB {get=>Points[Points.Count-1].Ground;set=>Points[Points.Count-1].Ground=value;}
 internal float OffsetA {get=>Points[0].Offset;set=>Points[0].Offset=value;}
 internal float OffsetB {get=>Points[Points.Count-1].Offset;set=>Points[Points.Count-1].Offset=value;}
 internal Entity Area,AccessA,AccessB;
 internal void TakePathsFrom(Stair source){
  Area=source.Area;AccessA=source.AccessA;AccessB=source.AccessB;
  ExtraPaths=source.ExtraPaths;NativeContactMask=source.NativeContactMask;
 }
 internal Vector3 Point(int i)=>Points[i].Ground+Vector3.up*Points[i].Offset;
 internal void LevelPoint(int i){if(i>0&&i<Points.Count)Points[i].Offset=Point(i-1).y-Points[i].Ground.y;}
 internal Vector3 A=>Point(0);internal Vector3 B=>Point(Points.Count-1);
 internal void AppendPoint(bool curved){
  var widths=PointWidths();var last=Points[Points.Count-1];var added=last.Copy();
  added.Curved=false;added.ForceRamp=false;added.VerticalOut=added.VerticalIn=0;added.HandleOut=added.HandleIn=Vector3.zero;
  last.Curved=curved;last.ForceRamp=false;last.VerticalOut=last.VerticalIn=0;last.HandleOut=last.HandleIn=Vector3.zero;
  Points.Add(added);System.Array.Resize(ref widths,Points.Count);
  widths[Points.Count-1]=FinishWidth;SetPointWidths(widths);
  if(curved)Solid=false;
 }
 internal bool LastSegmentCurved=>Points.Count>1&&Points[Points.Count-2].Curved;
 internal Stair Copy(){var s=(Stair)MemberwiseClone();s.AddedSupports=new List<float>(AddedSupports);s.Points=Points.ConvertAll(p=>p.Copy());s.ExtraPaths=new List<Entity>(ExtraPaths);s.SuppressedSupports=new HashSet<int>(SuppressedSupports);return s;}
 internal bool Solve(out int n,out float h,out float d,out string error){bool ok=RoutePlan.Build(this,out var p,out error);n=p.Steps;h=p.Rise;d=p.Tread;return ok;}
 internal Vector3 Low=>A.y<=B.y?A:B;
 internal Vector3 High=>A.y<=B.y?B:A;
 internal Quaternion Rotation=>Quaternion.LookRotation(new Vector3(High.x-Low.x,0,High.z-Low.z));
}
}
