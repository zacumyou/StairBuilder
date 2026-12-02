// Gameface cannot evaluate mixed percentage/rem calc() expressions.
// Resolve units before passing a single pixel value to the UI engine.
export function floatingPosition(anchor, viewport, saveOpen) {
 const [width,height,rem]=viewport;
 if(anchor.length!==2||!anchor.every(Number.isFinite)||![width,height,rem].every(v=>Number.isFinite(v)&&v>0))return null;
 const clamp=(value,min,max)=>Math.max(min,Math.min(Math.max(min,max),value));
 const left=clamp(anchor[0]*width/100,Math.min(170*rem,width/2),width-410*rem);
 const top=clamp(anchor[1]*height/100,Math.min(100*rem,height/2),height-(saveOpen?290:120)*rem);
 return {left:Math.round(left)+'px',top:Math.round(top)+'px'};
}

// Find the closest visible position. An optimal box touches its anchor, a
// viewport edge, or an edge of an earlier (higher priority) box on each axis.
export function placeFloating(box,occupied,[width,height,scale]){
 const gap=Math.max(1,Math.round(6*scale));
 const xs=[box.left],ys=[box.top];
 for(const r of occupied){
  xs.push(r.left-gap-box.width,r.right+gap);
  ys.push(r.top-gap-box.height,r.bottom+gap);
 }
 let best=null,distance=Infinity;
 for(const x of xs)for(const y of ys){
  const left=Math.max(0,Math.min(width-box.width,x)),top=Math.max(0,Math.min(height-box.height,y));
  const right=left+box.width,bottom=top+box.height;
  const d=(left-box.left)**2+(top-box.top)**2;
  if(d>=distance||occupied.some(r=>right+gap>r.left&&left-gap<r.right&&bottom+gap>r.top&&top-gap<r.bottom))continue;
  best={left,top,right,bottom};distance=d;
  if(!d)return best;
 }
 return best;
}
