using System;
using System.Collections.Generic;
using UnityEngine;
namespace StairBuilder {
internal static class MeshFencePlan {
 internal const float PostSpacing=1.2f;
 internal static IEnumerable<Vector3> Signs(Vector3 a,Vector3 b){
  var delta=b-a;float length=new Vector2(delta.x,delta.z).magnitude;
  int bays=Math.Max(1,Mathf.CeilToInt(delta.magnitude/PostSpacing));
  if(length<1.2f||length/bays<.4f)yield break;
  int signs=Math.Max(1,Mathf.FloorToInt(length/6f));
  for(int k=0;k<signs;k++){
   int bay=Math.Min(bays-1,Mathf.FloorToInt((k+.5f)/signs*bays));
   yield return Vector3.Lerp(a,b,(bay+.5f)/bays)+Vector3.up*1.35f;
  }
 }
}
}
