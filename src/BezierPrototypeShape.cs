using Unity.Mathematics;
using Colossal.Mathematics;
namespace StairBuilder {
// Four control points; samples are validation/guide data, never editable stair points.
internal static class BezierPrototypeShape {
 internal static float3 Position(Bezier4x3 c,float t){float u=1-t;return u*u*u*c.a+3*u*u*t*c.b+3*u*t*t*c.c+t*t*t*c.d;}
 internal static float3 Tangent(Bezier4x3 c,float t){float u=1-t;return 3*u*u*(c.b-c.a)+6*u*t*(c.c-c.b)+3*t*t*(c.d-c.c);}
 internal static bool Valid(Bezier4x3 c){
  if(!math.all(math.isfinite(c.a))||!math.all(math.isfinite(c.b))||!math.all(math.isfinite(c.c))||!math.all(math.isfinite(c.d)))return false;
  if(math.cmax(math.abs(new float3(c.b.y,c.c.y,c.d.y)-c.a.y))>.001f)return false;
  // No shape/length limits. Reject only a collapsed curve that cannot be rendered.
  return math.distancesq(c.a,c.b)+math.distancesq(c.b,c.c)+math.distancesq(c.c,c.d)>1e-8f;
 }
}
}
