using UnityEngine;
namespace StairBuilder {
public partial class StairSystem {
 float supportCandidate=-1,supportHoverTime,supportHoverPoll;Vector3 supportAnchor;Stair supportOwner;
 bool CanAddSupport=>Draft!=null&&Draft==supportOwner&&HaveA&&HaveB&&MovingPoint<0&&!Draft.Solid&&!DraggingWidth&&!GizmoHeld&&!GroupPlacement&&Draft.AddedSupports.Count<128&&supportCandidate>=0;
 void UpdateSupportHover(Vector3 hit,int support){
  if(Draft==null||Draft.Solid||!HaveB||MovingPoint>=0||DraggingWidth||GroupPlacement||support>=0){supportCandidate=-1;return;}
  float now=UnityEngine.Time.realtimeSinceStartup;if(now-supportHoverPoll<.1f)return;supportHoverPoll=now;
  if(preview?.SupportRoute==null)return;
  var terrain=World.GetOrCreateSystemManaged<Game.Simulation.TerrainSystem>().GetHeightData();
  float Ground(Vector3 p)=>Game.Simulation.TerrainUtils.SampleHeight(ref terrain,(Unity.Mathematics.float3)p);
  if(!SupportPlan.TryManual(preview.SupportRoute,Draft,hit,Ground,out var pier)){supportCandidate=-1;return;}
  foreach(var old in preview.Supports){var d=old.Top-pier.Top;if(new Vector2(d.x,d.z).sqrMagnitude<.81f){supportCandidate=-1;return;}}
  float best=float.PositiveInfinity,anchor=-1;
  for(int i=0;i<Draft.Points.Count-1;i++){
   if(Draft.Points[i].Curved){var curve=CurveSpan.From(Draft,i);int count=curve.Samples;for(int k=0;k<count;k++){float ct=k/(float)count;float scoreCurve=(curve.At(ct)-hit).sqrMagnitude;if(scoreCurve<best){best=scoreCurve;anchor=i+ct;}}continue;}
   var a=Draft.Point(i);var d=Draft.Point(i+1)-a;if(d.sqrMagnitude<.0001f)continue;
   float t=Mathf.Clamp(Vector3.Dot(hit-a,d)/d.sqrMagnitude,0,.9999f);float score=(a+d*t-hit).sqrMagnitude;
   if(score<best){best=score;anchor=i+t;}
  }
  if(anchor<0)return;
  int segment=(int)anchor;var target=Draft.Points[segment].Curved?CurveSpan.From(Draft,segment).At(anchor-segment):Vector3.Lerp(Draft.Point(segment),Draft.Point(segment+1),anchor-segment);
  if(!SupportPlan.TryManual(preview.SupportRoute,Draft,target,Ground,out pier)){supportCandidate=-1;return;}
  foreach(var old in preview.Supports){var d=old.Top-pier.Top;if(new Vector2(d.x,d.z).sqrMagnitude<.81f){supportCandidate=-1;return;}}
  supportOwner=Draft;supportCandidate=anchor;supportAnchor=pier.Top;supportHoverTime=now;
 }
 internal string SupportAction=>CanAddSupport?ActionAnchor(supportAnchor,"addSupport"):"";
 void AddSupport(){
  if(!CanAddSupport)return;
  if(Draft.AddedSupports.Contains(supportCandidate))return;
  Draft.AddedSupports.Add(supportCandidate);SelectedSupport=-1;Rebuild();PlayStairSound(2);
 }
}
}
