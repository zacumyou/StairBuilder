using System.Collections.Generic;
namespace StairBuilder {
internal sealed class EditHistory {
 const int Limit=50;readonly List<Stair> states=new List<Stair>();int cursor=-1;
 internal bool CanUndo=>cursor>0;internal bool CanRedo=>cursor>=0&&cursor<states.Count-1;
 internal void Clear(){states.Clear();cursor=-1;}
 internal static bool Equal(Stair a,Stair b){
  if(a==null||b==null||a.FinishWidth!=b.FinishWidth||a.Width!=b.Width||a.Style!=b.Style||a.Railing!=b.Railing||a.Solid!=b.Solid||a.Ramp!=b.Ramp||a.AutoLandings!=b.AutoLandings||a.DeckColor!=b.DeckColor||a.RailColor!=b.RailColor||a.Points.Count!=b.Points.Count||a.AddedSupports.Count!=b.AddedSupports.Count||!a.SuppressedSupports.SetEquals(b.SuppressedSupports))return false;
  for(int i=0;i<a.Points.Count;i++)if(a.Points[i].Ground!=b.Points[i].Ground||a.Points[i].Width!=b.Points[i].Width||a.Points[i].Offset!=b.Points[i].Offset||a.Points[i].Curved!=b.Points[i].Curved||a.Points[i].ForceRamp!=b.Points[i].ForceRamp||a.Points[i].VerticalOut!=b.Points[i].VerticalOut||a.Points[i].VerticalIn!=b.Points[i].VerticalIn||a.Points[i].HandleOut!=b.Points[i].HandleOut||a.Points[i].HandleIn!=b.Points[i].HandleIn)return false;
  for(int i=0;i<a.AddedSupports.Count;i++)if(a.AddedSupports[i]!=b.AddedSupports[i])return false;return true;
 }
 internal void Record(Stair stair){
  if(cursor>=0&&Equal(states[cursor],stair))return;
  if(cursor<states.Count-1)states.RemoveRange(cursor+1,states.Count-cursor-1);
  states.Add(stair.Copy());if(states.Count>Limit)states.RemoveAt(0);cursor=states.Count-1;
 }
 internal Stair Undo()=>CanUndo?states[--cursor].Copy():null;
 internal Stair Redo()=>CanRedo?states[++cursor].Copy():null;
}
}
