using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal static class GirderPlan {
 internal struct Edge {internal Vector3 A,B;}
 internal static IEnumerable<Edge> ClosedEnds(RoutePlan.Pad pad,float passageWidth){
  var right=Vector3.Cross(Vector3.up,pad.Forward);float half=Mathf.Max(.01f,pad.Width*.5f-.07f);
  foreach(float sign in new[]{-1f,1f}){var outward=pad.Forward*sign;var center=pad.Center+outward*(pad.Length*.5f);
   if(!pad.IsOpening(center,outward,passageWidth))yield return new Edge{A=center-right*half,B=center+right*half};
  }
 }
}
}
