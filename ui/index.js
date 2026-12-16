import forkIcon from './icons/fork.svg';
import collapseRow from './icons/collapseRow.svg';
import paste from './icons/paste.svg';
import expandRow from './icons/expandRow.svg';
import nativeSnapAll from './icons/snap-native-All.svg';
import nativeSnapObjectSurface from './icons/snap-native-ObjectSurface.svg';
import nativeSnapNetSide from './icons/snap-native-NetSide.svg';
import nativeSnapStraightDirection from './icons/snap-native-StraightDirection.svg';
import nativeSnapGuideLines from './icons/snap-native-GuideLines.svg';
import aiSparkles from './icons/ai-sparkles.svg';
import undoIcon from './icons/undo.svg';
import redoIcon from './icons/redo.svg';
import './panel-layout.js';
import React from 'react';
import {floatingPosition,placeFloating} from './floating-position';
import railClassic from './icons/rail-classic.svg';
import railModern from './icons/rail-modern.svg';
import railOld from './icons/rail-old.svg';
import railSteel from './icons/rail-steel.svg';
import railWood from './icons/rail-wood.svg';
import styleClassic from './icons/style-classic.svg';
import styleModern from './icons/style-modern.svg';
import styleOld from './icons/style-old.svg';
import styleTunnel from './icons/style-tunnel.svg';
import styleSteel from './icons/style-steel.svg';
import footbridge from './icons/footbridge.svg';
import railway from './icons/railway.svg';
import styleWood from './icons/style-wood.svg';
import styleAuto from './icons/style-auto.svg';
import styleNone from './icons/style-none.svg';
import styleCurb from './icons/style-curb.svg';

import {bindValue,useValue,trigger} from 'cs2/api';

import {useLocalization} from 'cs2/l10n';

import {Button,FloatingButton,PanelSection,PanelSectionRow,Tooltip,Scrollable} from 'cs2/ui';
import {getModule} from 'cs2/modding';

import icon from './stairs.svg';

import styles from './style.css';

// The game UI loader only loads the sibling CSS when this export is present.

export const hasCSS=true;

import closeIcon from './icons/close.svg';

import plusIcon from './icons/plus.svg';

import minusIcon from './icons/minus.svg';

import checkIcon from './icons/check.svg';

import moveIcon from './icons/move.svg';

import trashIcon from './icons/trash.svg';

import startIcon from './icons/start.svg';

import endIcon from './icons/end.svg';

import stairsIcon from './icons/stair-title.svg';

import infoIcon from './icons/info.svg';

import widthIcon from './icons/width.svg';
import resizeWidthIcon from './icons/resize-width.svg';
import editIcon from './icons/edit.svg';
import rotateLeftIcon from './icons/rotate-left.svg';
import rotateRightIcon from './icons/rotate-right.svg';
import overwriteIcon from './icons/overwrite.svg';
import zeroIcon from './icons/zero-circle.svg';
import copyIcon from './icons/copy.svg';
import libraryIcon from './icons/library.svg';
import saveTemplateIcon from './icons/save-template.svg';
import directionIcon from './icons/directions.svg';
import alignmentIcon from './icons/alignment.svg';

import heightIcon from './icons/height.svg';

import guidesIcon from './icons/guides.svg';

import rightAngleIcon from './icons/right-angle.svg';

import supportIcon from './icons/support.svg';
import surfaceIcon from './icons/surface.svg';
import networkIcon from './icons/network.svg';

const h=(type,props,...children)=>React.createElement(type,props&&props.className?{...props,className:props.className.split(' ').map(x=>styles[x]||x).join(' ')}:props,...children);

const defaults={loadingAnchor:'',preparing:false,autoBridge:'',curveEditing:'',curvePrototype:'',panelPosition:'',canUndo:false,canRedo:false,supportAction:'',pointAction:'',floatingActions:'',templateLength:0,templateDate:'',templateTest:'',templates:'',canStoreTemplate:false,groupPlacement:false,widthHandle:'',open:false,haveA:false,ready:false,draft:false,canCommit:false,editing:false,minWidth:2,maxWidth:2,selectedWidth:2,detailEndWidth:2,width:2,point:0,pointCount:2,selectedOffset:0,moving:-1,count:0,offsetA:0,offsetB:0,status:'select',connection:'',guide:'',dimensions:'',snapDirections:true,snapAlignment:true,showSnapGuides:true,heightStep:1,ramp:false,deckAction:'',forcedRampSegments:0,hasPointSettings:false,canEditSegments:false,style:0,rightAngle:false,guideId:0,guideCount:0,hoverPoint:-1,selectedSupport:-1,hiddenSupports:0,canBranch:false,detailId:0,detailWidth:2,snapObjects:false,snapNetworks:false,absoluteHeight:false,worldHeight:0,groundHeight:0,gentle:false,solid:false,railing:-1,deckColor:-1,railColor:-1};

const bindings=Object.fromEntries(Object.entries(defaults).map(([k,v])=>[k,bindValue('StairBuilder',k,v)]));

const send=command=>trigger('StairBuilder','command',command);

const nativeSnapIcons = {
 snapObjects: nativeSnapObjectSurface, snapNetworks: nativeSnapNetSide,
 snapDirections: nativeSnapStraightDirection, showSnapGuides: nativeSnapGuideLines
};
function snapGlyph(key) {
 const native = nativeSnapIcons[key];
 if (native) return h('img', {className:'icon', src:native, alt:''});
 return glyph(key === 'snapAlignment' ? 'alignment' : 'rightAngle');
}
function appearanceChoices(cards) {
 const rows=[];
 for(let i=0;i<cards.length;i+=3){
  const cells=cards.slice(i,i+3);
  while(cells.length<3)cells.push(h('div',{key:'empty'+cells.length,'aria-hidden':true}));
  rows.push(h('div',{key:i,className:'choiceRow'},cells));
 }
 return h('div',{className:'appearanceChoices'},rows);
}
function Loading({t,anchor,boxRef}){const p=(anchor||'').split(',').map(Number);if(p.length!==2||!p.every(Number.isFinite))return null;return h('div',{ref:boxRef,className:'worldLoading',style:{left:p[0]+'%',top:p[1]+'%'},role:'status','aria-live':'polite'},h('span',{className:'loadingSweep','aria-hidden':true}),h('span',{className:'loadingText'},t('loading')));}
function LandingControls({raw,t}){const a=JSON.parse(raw||'{}'),p=a.landing;if(!a.active||!p)return null;
 return h('div',{className:'landingControls',style:{left:p.x+'%',top:p.y+'%'}},h('button',{className:'button',disabled:p.dragging,title:t('landingShorten'),'aria-label':t('landingShorten'),onClick:()=>send('aiLandingStep:'+p.i+':-1')},glyph('minus')),h('button',{className:'button landingGrip',title:t('landingDrag'),'aria-label':t('landingDrag'),onMouseDown:e=>{if(e.button===0){e.preventDefault();e.stopPropagation();send('aiLandingDrag:'+p.i);}}},glyph('width')),h('button',{className:'button',disabled:p.dragging,title:t('landingExtend'),'aria-label':t('landingExtend'),onClick:()=>send('aiLandingStep:'+p.i+':1')},glyph('plus')));
}
function AiEndpoints({raw,t}){const a=JSON.parse(raw||'{}');if(!a.active||!a.picked)return null;return h('div',{className:'markers'},(a.endpoints||[]).map(p=>h('button',{key:p.i,className:'marker'+(a.drag===p.i?' active':''),style:{left:p.x+'%',top:p.y+'%'},title:t('movePointHint'),'aria-label':p.i===0?'A':'B',onMouseDown:e=>{if(e.button===0){e.preventDefault();e.stopPropagation();send('aiDrag:'+p.i);}}},p.i===0?'A':'B')));}
function AutoBridgeControls({raw,t}){const a=JSON.parse(raw||'{}');if(!a.active)return null;
 const b=(key,cmd,disabled=false)=>h('button',{className:'button',disabled:disabled||a.busy,onClick:()=>send(cmd)},t(key));
 return h('div',{className:'aiControls'},h('div',{className:'aiHeading'},glyph('ai'),h('strong',null,t('aiMode'))),

 h('div',{className:'segments'},[false,true].map(w=>h('button',{key:String(w),disabled:a.busy,className:'segment'+(a.wall===w?' selected':''),'aria-pressed':a.wall===w,onClick:()=>send('aiType:'+(w?'wall':'bridge'))},t(w?'aiWall':'aiBridge')))),

 h('div',{className:'segments'},[0,1,-1].map(v=>h('button',{key:v,disabled:a.busy,className:'segment'+(a.preference===v?' selected':''),'aria-pressed':a.preference===v,onClick:()=>send('aiSide:'+v)},t(v===0?'aiAuto':v===1?'aiLeft':'aiRight')))),
 !a.wall?h('div',{className:'aiHeight'},h('span',null,t('aiClearance')),h('div',{className:'aiStepper'},h('button',{className:'button',disabled:a.busy||a.clearance<=3,title:t('lower'),'aria-label':t('lower'),onClick:()=>send('aiLower')},glyph('minus')),h('span',{dir:'ltr'},a.clearance.toFixed(1)+' m'),h('button',{className:'button',disabled:a.busy||a.clearance>=12,title:t('raise'),'aria-label':t('raise'),onClick:()=>send('aiRaise')},glyph('plus')))):null,
 !a.busy&&a.error?h('p',{className:'aiError',role:'alert'},t(a.error)):a.nearBuildings?h('p',{className:'aiAdvisory'},t('aiBuildingAdvisory')):null,
 a.wall&&a.picked?h('div',{className:'aiActions'},b('aiWallLeft','aiWallLeft'),b('aiWallRight','aiWallRight')):null,
 a.picked?h('div',{className:'aiActions'},a.count>1?b('aiNext','aiNext'):null,b('aiRetry','aiRetry'),a.count>0?b('aiManual','aiManual'):null):null);
}
function Menu(){const ready=useValue(bindings.ready),open=useValue(bindings.open);return ready?h(Tooltip,{tooltip:'Stair Builder'},h(FloatingButton,{src:icon,tinted:false,selected:open,onSelect:()=>send('toggle')})):null;}

const icons={fork:forkIcon,paste,collapseRow,expandRow,ai:aiSparkles,undo:undoIcon,redo:redoIcon,saveTemplate:saveTemplateIcon,overwrite:overwriteIcon,zero:zeroIcon,edit:editIcon,rotateLeft:rotateLeftIcon,rotateRight:rotateRightIcon,copy:copyIcon,library:libraryIcon,directions:directionIcon,alignment:alignmentIcon,surface:surfaceIcon,network:networkIcon,guides:guidesIcon,close:closeIcon,plus:plusIcon,minus:minusIcon,check:checkIcon,move:moveIcon,trash:trashIcon,start:startIcon,end:endIcon,stairs:stairsIcon,info:infoIcon,width:widthIcon,height:heightIcon,rightAngle:rightAngleIcon,support:supportIcon};

const glyph=name=>h('img',{className:'icon',src:icons[name],alt:'','aria-hidden':true});

const styleIcons=[styleClassic,styleModern,styleOld,styleTunnel,styleSteel,styleWood,footbridge,railway];
const railIcons={'-1':styleAuto,0:styleNone,1:railClassic,2:railModern,3:railOld,4:railSteel,5:styleCurb,7:railWood,8:footbridge,9:railway};
const palette=[0xf3f1e7,0xaab2b6,0x414a52,0xe37852,0xe8bd62,0x78b99b,0x6db8e8,0xb699d1];
function ColorControl({label,value,command,t}){
 const format=v=>v<0?'':'#'+v.toString(16).padStart(6,'0').toUpperCase();
 const [text,setText]=React.useState(format(value));
 React.useEffect(()=>setText(format(value)),[value]);
 const valid=text===''||/^#?[0-9a-f]{6}$/i.test(text);
 return h('div',{className:'colorControl'},
  h('div',{className:'colorHeading'},h('span',null,label),h('button',{className:'textButton',disabled:value<0,onClick:()=>{setText('');send(command+':-1');},title:t('originalColor')},t('originalColor'))),
  h('div',{className:'swatches'},palette.map(rgb=>h('button',{key:rgb,className:'swatch'+(value===rgb?' chosen':''),style:{backgroundColor:format(rgb)},onClick:()=>send(command+':'+rgb),'aria-label':label+' '+format(rgb),'aria-pressed':value===rgb,title:format(rgb)},value===rgb?'✓':null))),
  h('div',{className:'colorEntry'},h('span',{className:'colorSample',style:{backgroundColor:value<0?'transparent':format(value)}}),h('input',{className:'hexInput'+(!valid?' invalid':''),key:value,defaultValue:format(value),placeholder:t('originalColor'),maxLength:7,'aria-label':label+' HEX','aria-invalid':!valid,title:valid?t('hexColor'):t('invalidColor'),onFocus:e=>e.target.select(),onInput:e=>setText(e.target.value),onBlur:e=>{const v=e.target.value.trim();if(v===''||/^#?[0-9a-f]{6}$/i.test(v))send(command+':'+(v===''?-1:parseInt(v.replace('#',''),16)));},onKeyDown:e=>{e.stopPropagation();if(e.key==='Enter'){e.preventDefault();e.target.blur();}if(e.key==='Escape'){e.preventDefault();e.target.value=format(value);setText(format(value));e.target.blur();}}}),h('small',null,valid?'HEX':t('invalidColor'))));
}

function TemplatePanel({s,t,saveOnly=false,onSaved}){
 const [query,setQuery]=React.useState(''),[name,setName]=React.useState(''),[rename,setRename]=React.useState(null),[confirm,setConfirm]=React.useState(null);
 const [pendingSave,setPendingSave]=React.useState(null),[pendingRename,setPendingRename]=React.useState(null);
 let data={items:[],limit:50,failed:false};try{if(s.templates)data=JSON.parse(s.templates);}catch{data.failed=true;}
 const styleName=t(['styleDefault','styleModern','styleOld','styleTunnel','styleSteel','styleWood','styleFootbridge','styleRailway'][s.style]||'styleDefault');
 const baseName=(styleName+'_'+Number(s.width).toFixed(1)+'m_'+t('templateLengthPrefix')+Number(s.templateLength).toFixed(1)+'m_'+s.templateDate).slice(0,40);
 let suggestedName=baseName;for(let n=2;data.items.some(x=>x.name.toLocaleLowerCase()===suggestedName.toLocaleLowerCase());n++){const suffix='_'+n;suggestedName=baseName.slice(0,40-suffix.length)+suffix;}
 const act=(action,id,name)=>send('library:'+JSON.stringify({action,id,name}));
 const saveTemplate=()=>{if(s.canStoreTemplate&&data.items.length<50&&!data.failed){const chosen=name.trim()||suggestedName;setPendingSave({name:chosen,count:data.items.length});act('save',null,chosen);}};
 const startRename=item=>setRename({id:item.id,name:item.name});
 const submitRename=()=>{if(rename?.name.trim()){setPendingRename({id:rename.id,name:rename.name.trim()});act('rename',rename.id,rename.name);}};
 const confirmAction=()=>{if(confirm){act(confirm.action,confirm.id);setConfirm(null);}};
 const request=(action,item)=>{if(action==='load')act(action,item.id);else setConfirm({action,id:item.id,name:item.name});};
 React.useEffect(()=>{if(pendingSave&&data.items.length>pendingSave.count&&data.items.some(x=>x.name===pendingSave.name)){setName('');setPendingSave(null);if(onSaved)onSaved();}if(pendingRename&&data.items.some(x=>x.id===pendingRename.id&&x.name===pendingRename.name)){setRename(null);setPendingRename(null);}},[s.templates,pendingSave,pendingRename]);
 const matches=data.items.filter(x=>x.name.toLocaleLowerCase().includes(query.toLocaleLowerCase()));
 const manageButton=(label,action,icon,disabled=false)=>h(Tooltip,{tooltip:label},h('button',{className:'templateIcon',disabled,onClick:action,'aria-label':label},glyph(icon)));
 const testSerial=React.useRef(0);
 React.useEffect(()=>{
  if(!s.templateTest)return;let r;try{r=JSON.parse(s.templateTest);}catch{return;}
  if(testSerial.current===r.serial)return;testSerial.current=r.serial;
  const item=data.items.find(x=>x.id===r.id);
  switch(r.action){
   case 'name':setName(r.name);break;case 'duplicateName':setName(r.duplicate||'');break;case 'blankName':setName('   ');break;
   case 'longName':setName(r.prefix+' '+('가'.repeat(32)));break;case 'nameLong':setName(r.prefix+' '+('나'.repeat(31)));break;
   case 'save':saveTemplate();break;case 'queryMatch':setQuery(r.prefix);break;case 'queryHangul':setQuery('한글');break;case 'queryEmpty':setQuery('NO_MATCH_없는검색');break;case 'queryClear':setQuery('');break;
   case 'rename':if(item)startRename(item);break;case 'renameName':if(rename)setRename({...rename,name:r.name+' 수정'});break;case 'renameSubmit':submitRename();break;case 'renameDuplicate':if(rename)setRename({...rename,name:r.duplicate});break;case 'renameCancel':setRename(null);break;
   case 'delete':if(item&&!data.failed)request('delete',item);break;case 'load':if(item)request('load',item);break;case 'overwrite':if(item&&s.canStoreTemplate&&!data.failed)request('overwrite',item);break;
   case 'confirm':confirmAction();break;case 'cancel':setConfirm(null);break;
  }
 },[s.templateTest]);
 React.useEffect(()=>{if(testSerial.current)trigger('StairBuilder','templateTestReport',JSON.stringify({serial:testSerial.current,query,name,suggestedName,rename,confirm,total:data.items.length,visible:data.items.filter(x=>x.name.toLocaleLowerCase().includes(query.toLocaleLowerCase())).map(x=>({id:x.id,name:x.name})),saveEnabled:s.canStoreTemplate&&data.items.length<50&&!data.failed}));},[s.templateTest,s.templates,s.canStoreTemplate,query,name,rename,confirm]);
 if(saveOnly)return h('div',{className:'templatePanel'},data.failed?h('div',{className:'error'},t('templateReadError')):null,s.canStoreTemplate?h(React.Fragment,null,h('div',{className:'templateLabel'},t('templateName')),h('div',{className:'templateForm'},h('div',{className:'templateNameEntry'},h('input',{value:name,maxLength:40,'aria-label':t('templateName'),onChange:e=>setName(e.target.value),onKeyDown:e=>e.stopPropagation()}),!name?h('span',{className:'templatePlaceholder'},suggestedName):null),h('button',{className:'button',disabled:data.items.length>=50||data.failed,onClick:saveTemplate},t('saveTemplate')))):h('div',{className:'templateEmpty'},t('templateSaveHint')),s.status.startsWith('template')?h('div',{className:'templateNotice'},t(s.status)):null,data.items.length>=50?h('div',{className:'templateEmpty'},t('templateFull')):null);
 return h('div',{className:'templatePanel'},
  h('div',{className:'libraryHeading'},h('strong',null,t('templates')),h('span',null,data.items.length+' / 50')),
  data.failed?h('div',{className:'error'},t('templateReadError')):null,
  s.status.startsWith('template')&&!data.failed?h('div',{className:'templateNotice'+(['templateNameExists','templateNameInvalid','templateError','templateFull','templateMissing'].includes(s.status)?' error':'')},t(s.status)):null,

  data.items.length>=50?h('div',{className:'templateEmpty'},t('templateFull')):null,
  h('div',{className:'templateLabel'},t('searchTemplates')),
  h('input',{className:'templateSearch',value:query,placeholder:t('searchTemplates'),'aria-label':t('searchTemplates'),onChange:e=>setQuery(e.target.value),onKeyDown:e=>e.stopPropagation()}),
  confirm?h('div',{className:'templateConfirm'},h('span',null,t(confirm.action==='overwrite'?'overwriteTemplateConfirm':'deleteTemplateConfirm')+' '+confirm.name),h('div',{className:'actions'},h('button',{className:'button primary',onClick:confirmAction},t('confirm')),h('button',{className:'button',onClick:()=>setConfirm(null)},t('cancel')))):null,
  matches.length===0?h('div',{className:'templateEmpty'},t(data.items.length===0?'templateEmpty':'templateNoResults')):null,
  h('div',{className:'templateList'},matches.map(item=>h('div',{key:item.id,className:'templateRow'},
   rename?.id===item.id?h('div',{className:'templateForm'},h('input',{value:rename.name,maxLength:40,'aria-label':t('renameTemplate'),onChange:e=>setRename({...rename,name:e.target.value}),onKeyDown:e=>e.stopPropagation()}),h('button',{className:'button',disabled:!rename.name.trim(),onClick:submitRename},t('confirm')),h('button',{className:'button iconButton',onClick:()=>setRename(null),'aria-label':t('cancel')},glyph('close'))):h(React.Fragment,null,
    h('button',{className:'templateName',onClick:()=>request('load',item),title:item.name+' · '+t('placeTemplate')},h('span',null,item.name),h('small',null,Number(item.width).toFixed(1)+' m · '+item.points+' '+t('pointCountUnit'))),
    manageButton(t('renameTemplate'),()=>startRename(item),'edit'),
    manageButton(t('overwriteTemplate'),()=>request('overwrite',item),'overwrite',!s.canStoreTemplate||data.failed),
    manageButton(t('deleteTemplate'),()=>request('delete',item),'trash',data.failed))))));
}

function useViewport(){
 const read=()=>[window.innerWidth,window.innerHeight,parseFloat(window.getComputedStyle(document.documentElement).fontSize)||1];
 const [viewport,setViewport]=React.useState(read);
 React.useEffect(()=>{
  const update=()=>setViewport(old=>{const next=read();return old.every((v,i)=>v===next[i])?old:next;});
  window.addEventListener('resize',update);
  const observer=typeof MutationObserver==='function'?new MutationObserver(update):null;
  observer?.observe(document.documentElement,{attributes:true,attributeFilter:['style','class']});
  return ()=>{window.removeEventListener('resize',update);observer?.disconnect();};
 },[]);
 return viewport;
}

function usePanelPosition(saved,viewport){
 const panel=React.useRef(null),drag=React.useRef(null),latest=React.useRef(null);
 React.useLayoutEffect(()=>{window.csPanelLayoutV1.add(panel.current);window.csPanelLayoutV1.moved(panel.current);});
 const [position,setPosition]=React.useState(null);
 React.useEffect(()=>{const p=saved.split(',').map(Number);if(!drag.current&&p.length===2&&p.every(Number.isFinite)){latest.current=p;setPosition(p);}},[saved]);
 const limits=()=>{const box=panel.current?.getBoundingClientRect();return [Math.max(0,viewport[0]-(box?.width||360*viewport[2])-16),Math.max(0,viewport[1]-(box?.height||viewport[1]*.8)-16)];};
 React.useEffect(()=>{
  const move=e=>{if(!drag.current)return;const [mx,my]=limits(),d=drag.current;const p=[mx?Math.max(0,Math.min(mx,e.clientX-d.x-8))/mx:0,my?Math.max(0,Math.min(my,e.clientY-d.y-8))/my:0];latest.current=p;setPosition(p);};
  const end=()=>{if(!drag.current)return;drag.current=null;if(latest.current)send('panelPosition:'+latest.current.join(','));};
  document.addEventListener('mousemove',move);document.addEventListener('mouseup',end);window.addEventListener('blur',end);
  return ()=>{document.removeEventListener('mousemove',move);document.removeEventListener('mouseup',end);window.removeEventListener('blur',end);};
 },viewport);
 const start=e=>{if(e.button!==0||e.target.closest('button,input'))return;const box=panel.current?.getBoundingClientRect();if(!box)return;e.preventDefault();window.csPanelLayoutV1.drag(panel.current);drag.current={x:e.clientX-box.left,y:e.clientY-box.top};};
 const [mx,my]=position?limits():[0,0];return {panel,start,style:position?{left:(8+position[0]*mx)+'px',top:(8+position[1]*my)+'px',right:'auto'}:undefined};
}

function CurvePrototypePanel({raw,t,panelPosition}){
 let data;try{data=JSON.parse(raw);}catch{return null;}
 const labels=['A','B','H1','H2'];
 return h(React.Fragment,null,
  h('div',{className:'markers'},data.points.map(p=>h('button',{key:p.i,className:'marker curveMarker'+(p.i>=2?' curveHandle':'')+(data.drag===p.i?' active':''),style:{left:p.x+'%',top:p.y+'%'},disabled:data.placed!==2,'aria-label':t('curveDrag')+' '+labels[p.i],onMouseDown:e=>{if(e.button===0){e.preventDefault();e.stopPropagation();send('curveDrag:'+p.i);}}},labels[p.i]))),
  h('div',{className:'panel',dir:t('textDirection')==='rtl'?'rtl':'ltr',ref:panelPosition.panel,style:panelPosition.style},
   h('div',{className:'header',onMouseDown:panelPosition.start},h('strong',null,t('curveTitle')),h('button',{className:'button',onClick:()=>send('curveExit')},t('cancel'))),
   h('div',{className:'body'},h('p',null,t(data.state)),data.detail?h('small',null,data.detail):null,h('p',null,t('curveHint')),
    data.placed===2?h('div',{className:'pointActions'},h('button',{className:'button',onClick:()=>send('curveStraight')},t('curveStraight')),h('button',{className:'button',onClick:()=>send('curveDown')},'-0.5 m'),h('button',{className:'button',onClick:()=>send('curveUp')},'+0.5 m')):null,
    h('small',null,t('curveSession')))));
}

function CurveControls({raw,t,handles=false,draft=false,next=false,markersRef}){
 let data;try{data=JSON.parse(raw);}catch{return null;}
 if(next)return h('div',null,h('small',null,t('curveNextSegment')),h('div',{className:'segments'},[false,true].map(value=>h('button',{key:String(value),className:'segment'+(data.nextEnabled===value?' selected':''),onClick:()=>send('curveNext:'+(value?'1':'0'))},t(value?'curveMode':'straightMode')))));
 if(!handles&&!data.newSegment)return null;
 if(handles)return h('div',{ref:markersRef,className:'markers'},data.handles.map(p=>h('button',{key:p.i,className:'marker curveMarker curveHandle',style:{left:p.x+'%',top:p.y+'%'},onMouseDown:e=>{if(e.button===0){e.preventDefault();e.stopPropagation();send('curveHandle:'+p.i);}}},'H'+(p.i+1)+(data.selectedHandle===p.i?' ↕':''))));
 return h('div',null,h('div',{className:'segments'},[false,true].map(value=>h('button',{key:String(value),className:'segment'+(data.enabled===value?' selected':''),disabled:!data.allowed,'aria-pressed':data.enabled===value,onClick:()=>{if(data.enabled!==value)send('curveToggle');}},t(value?'curveMode':'straightMode')))),
 draft?h('small',null,t('curveSegment')+' '+data.segment):null,
 draft&&data.enabled?h('button',{className:'button quiet',onClick:()=>send('curveReset')},t('curveStraight')):null,
 null);
}
function CurveStatus({raw,t}){let data;try{data=JSON.parse(raw);}catch{return null;}return data.error?h('p',{className:'error'},t('curveError')+' '+data.error):data.preparing?h('p',null,t('curvePreparing')):null;}
function RoutePointList({s,t,children}){
 const [fold,setFold]=React.useState(-1),ref=React.useRef(null);
 React.useLayoutEffect(()=>{if(ref.current&&s.pointCount>4&&typeof ref.current.scrollIntoView==='function'){try{ref.current.scrollIntoView({block:'nearest'})}catch{}}},[s.point,fold,s.pointCount]);

 const last=s.pointCount-1;
 const pointName=i=>i===0?t('startPoint'):i===last?t('endPoint'):t('waypoint')+' '+(i+1);
 const height=Math.min(390,s.pointCount*46+(fold===s.point?0:176)+2);
 const rows=Array.from({length:s.pointCount},(_,i)=>{
  const expanded=s.point===i&&fold!==i;const point=[h('button',{key:'point'+i,className:'point'+(s.point===i?' selected':''),'aria-pressed':s.point===i,
   disabled:s.moving>=0,'aria-expanded':expanded,onClick:()=>{setFold(expanded?i:-1);send('point:'+i)}},glyph(i===0?'start':i===last?'end':'move'),h('span',null,pointName(i)),h('span',{className:'arrow','aria-hidden':true},glyph(expanded?'collapseRow':'expandRow'))),expanded?h('div',{key:'fields'+i,ref,className:'inset'},!s.groupPlacement&&s.moving<0?h('div',{className:'pointClipboard'},['copyPointSettings','pastePointSettings'].map((cmd,n)=>h('button',{key:cmd,className:'clipButton',disabled:!s.canEditSegments||(n===1&&!s.hasPointSettings),title:t(cmd),'aria-label':t(cmd),onClick:()=>send(cmd+':'+i)},glyph(n?'paste':'copy'),h('span',null,t(cmd))))):null,children):null];
  if(i===last){
   const action=(cmd,icon,limit)=>h('button',{className:'endAction',title:t(cmd),'aria-label':t(cmd),
    disabled:limit||s.moving>=0||!s.canEditSegments,onClick:()=>send(cmd)},glyph(icon));
   return [h('div',{key:'endRow',className:'endRow'},point[0],
    !s.groupPlacement?h('div',{className:'endActions'},action('addPoint','plus',s.pointCount>=32),action('undoPoint','minus',s.pointCount<=2)):null),point[1]];
  }
  const forced=(s.forcedRampSegments&(1<<i))!==0;
  const mode=(label,value)=>h('button',{className:'segment'+(forced===value?' selected':''),'aria-pressed':forced===value,
   disabled:!s.canEditSegments,onClick:()=>{if(forced!==value)send('segmentRamp:'+i+':'+Number(value));}},t(label));
  return [point,h('div',{key:'segment'+i,className:'routeSegment'},
   h('div',{className:'segments',role:'group',
   'aria-label':pointName(i)+' → '+pointName(i+1)},mode(s.ramp?'ramp':'stairs',false),mode(s.ramp?'forceRamp':'ramp',true)))];
 }).flat();
 return h(Scrollable,{className:'points',vertical:true,trackVisibility:'scrollable',style:{height:height+'rem'}},
  h('div',{className:'pointList',role:'group','aria-label':t('waypoint')},rows));
}
// Stairs are selected as a whole by the mod. Mount the game's inspector shell
// without binding its entity actions to one of the stair's walking areas.
function StairInspector({s,t}){
 const Panel=getModule('game-ui/common/panel/panel.tsx','Panel');
 const TitleBar=getModule('game-ui/common/panel/panel-title-bar.tsx','PanelTitleBar');
 const Navigation=getModule('game-ui/common/focus/auto-navigation-scope.tsx','AutoNavigationScope');
 const hud=getModule('game-ui/game/components/game-main-screen.module.scss','classes');
 const layout=getModule('game-ui/game/components/selected-info-panel/selected-info-panel.module.scss','classes');
 const theme=getModule('game-ui/game/themes/selected-info-panel.module.scss','classes');
 const actionTheme=getModule('game-ui/game/components/selected-info-panel/shared-components/primary-button/section-primary-button.module.scss','classes');
 const action=(label,cmd,icon,variant='')=>h(Button,{theme:actionTheme,className:'inspectorAction '+variant,onSelect:()=>send(cmd)},glyph(icon),h('span',null,t(label)));
 const min=Number(s.detailWidth).toFixed(1),max=Number(s.detailEndWidth).toFixed(1);
 return h('div',{className:hud.infoLayout+' inspectorDock',dir:t('textDirection')==='rtl'?'rtl':'ltr'},
  h(Panel,{theme,className:layout.selectedInfoPanel,header:h(TitleBar,null,'Stair Builder'),onClose:()=>send('detailClose'),showCloseHint:'Close'},
   h(Navigation,null,h(Scrollable,{className:layout.scrollable,vertical:true,horizontal:false},
    h(PanelSection,null,h(PanelSectionRow,{left:t('width'),right:h('bdi',{dir:'ltr'},(min===max?min:min+'–'+max)+' m'),noShrinkRight:true})),
    h(PanelSection,{disableFocus:true},h('div',{className:'inspectorActions'},
     action('edit','detailEdit','edit','inspectorEdit'),action('copy','detailCopy:'+s.detailId,'copy'),
     action('moveWhole','detailMove','move'),action('delete','detailDelete','trash','inspectorDelete')))))));
}

function App(){

 const s={};for(const k of Object.keys(bindings))s[k]=useValue(bindings[k]);

 const viewport=useViewport();
 const panelPosition=usePanelPosition(s.panelPosition,viewport);
 const [tab,setTab]=React.useState('layout');
 const [libraryOpen,setLibraryOpen]=React.useState(false);
 const [saveOpen,setSaveOpen]=React.useState(false);
 const heldRow=React.useRef(null),bar=React.useRef(null),popover=React.useRef(null),pointBox=React.useRef(null),supportBox=React.useRef(null),loadingBox=React.useRef(null);
 const waypoints=React.useRef(null),curveHandles=React.useRef(null),widthGrip=React.useRef(null);
 const layoutExtras=React.useCallback(()=>{
  const nodes=[pointBox.current,supportBox.current,loadingBox.current].filter(Boolean);
  if(!nodes.length)return;
  const fixed=[bar.current,popover.current,panelPosition.panel.current,widthGrip.current,widthGrip.current?.lastElementChild];
  for(const group of [waypoints.current,curveHandles.current]){
   if(group)fixed.push(...Array.from(group.children));
  }
  const occupied=fixed.filter(Boolean).map(n=>n.getBoundingClientRect());
  // Read before writing. Undo our previous margins to recover each world anchor.
  const placements=nodes.map(node=>{
   const r=node.getBoundingClientRect(),style=node.style;
   const left=r.left-(parseFloat(style.marginLeft)||0),top=r.top-(parseFloat(style.marginTop)||0);
   // A width grip disappears when the pointer enters the UI. Keep the clicked row in place.
   const hold=heldRow.current===node&&r.left>=0&&r.top>=0&&r.right<=viewport[0]&&r.bottom<=viewport[1];
   const next=hold?r:placeFloating({left,top,width:r.width,height:r.height},occupied,viewport);
   if(next)occupied.push(next);
   return [style,next?(next.left-left)+'px':'',next?(next.top-top)+'px':'',next?'':'hidden'];
  });
  for(const [style,x,y,visibility] of placements){
   if(style.marginLeft!==x)style.marginLeft=x;
   if(style.marginTop!==y)style.marginTop=y;
   if(style.visibility!==visibility)style.visibility=visibility;
  }
 },[viewport,panelPosition.panel]);
 React.useLayoutEffect(layoutExtras);
 React.useLayoutEffect(()=>{
  if(!popover.current)return;
  let observer;
  if(typeof ResizeObserver==='function'){
   observer=new ResizeObserver(layoutExtras);observer.observe(popover.current);
  }else if(typeof MutationObserver==='function'){
   observer=new MutationObserver(layoutExtras);observer.observe(popover.current,{subtree:true,childList:true,characterData:true});
  }else return;
  return ()=>observer.disconnect();
 },[layoutExtras,saveOpen,s.canStoreTemplate,s.open]);
 React.useEffect(()=>{if(s.groupPlacement||s.moving>=0||(!s.open&&!s.detailId))setSaveOpen(false);},[s.groupPlacement,s.moving,s.open,s.detailId]);
 React.useEffect(()=>{if(s.templateTest){try{setLibraryOpen(JSON.parse(s.templateTest).action!=='close');}catch{}}},[s.templateTest]);
 React.useEffect(()=>{if(s.groupPlacement){setLibraryOpen(false);setTab('layout');}},[s.groupPlacement]);
 React.useEffect(()=>{if(!s.draft)setTab('layout');},[s.draft]);
 React.useEffect(()=>send('view:'+tab),[tab,s.draft]);
 const {translate}=useLocalization();const t=k=>translate('StairBuilder.'+k,k);

 const mixedWidth=s.minWidth!==s.maxWidth;
 const widthNumber=(label,command,value,placeholder)=>h('input',{key:command+'/'+value+'/'+(placeholder||''),type:'number',min:1,max:32,step:.1,
  className:'heightInput',defaultValue:value,placeholder,'aria-label':label,onFocus:e=>e.target.select(),onBlur:e=>{
   const input=e.target,raw=input.value.trim(),number=Number(raw);input.value=value;
   if(raw&&Number.isFinite(number)&&number!==value)send(command+':'+Math.min(32,Math.max(1,number)));
  },onKeyDown:e=>{e.stopPropagation();if(e.key==='Escape')e.target.value=value;if(e.key==='Escape'||e.key==='Enter')e.target.blur();}});
 const heightStep=Number(s.heightStep.toFixed(2));
 const pointWidthControl=()=>{
  const value=Number(s.selectedWidth.toFixed(1)),label=t('pointWidth');
  const command='pointWidth:'+s.point,shift='shiftPointWidth:'+s.point;
  return h('div',{className:'pointWidth'},h('span',null,glyph('width'),label),
   h('div',{className:'heightControl',dir:'ltr'},iconButton(label+' −',shift+':-1','minus',value<=1),
    h('span',{className:'value'},widthNumber(label,command,value),h('small',null,' m')),
    iconButton(label+' +',shift+':1','plus',value>=32)));
 };
 const button=(label,command,iconName,extra='',disabled=false)=>h('button',{className:'button '+extra,disabled,onClick:()=>send(command),'aria-label':label,title:label},iconName?glyph(iconName):null,label?h('span',null,label):null);

 const iconButton=(label,command,name,disabled=false)=>h('button',{className:'button iconButton'+(disabled?' disabledAction':''),disabled,'aria-disabled':disabled,onClick:()=>{if(!disabled)send(command);},'aria-label':label,title:label,style:undefined},glyph(name));

 const pointButton=(value,boxRef,withSupport=false)=>{
  const parts=value.split(','),command=parts[2];if(parts.length!==3)return null;
  const fork=command==='addExit',end=command==='addPoint',hover=fork||command==='addSupport';
  const scale=viewport[2],size=(withSupport||(end&&s.pointCount>2)?87:48)*scale;
  const action=(label,cmd,icon,disabled=false,danger=false)=>h(Tooltip,{tooltip:t(label)},h('button',{className:'objectAction'+(danger?' danger':''),disabled,onClick:()=>send(cmd),'aria-label':t(label)},glyph(icon)));
  const left=Number(parts[0])*viewport[0]/100+(hover?-size/2:28*scale);
  const top=Number(parts[1])*viewport[1]/100-(hover?54:24)*scale;
  return h('div',{ref:boxRef,className:hover?'pointFloating hoverActions':'pointFloating',onMouseEnter:e=>{heldRow.current=e.currentTarget;},onMouseLeave:()=>{heldRow.current=null;},style:{
   left:Math.max(8,Math.min(viewport[0]-size-8,left))+'px',
   top:Math.max(8,Math.min(viewport[1]-48*scale-8,top))+'px'}},
   action(command,command,fork?'fork':command==='deleteSupport'?'trash':command==='addSupport'?'support':'plus',end&&s.pointCount>=32,command==='deleteSupport'),
   withSupport?action('addSupport','addSupport','support'):end&&s.pointCount>2?action('deleteEndPoint','undoPoint','trash',false,true):null);
 };
 const pointFloating=pointButton(s.pointAction,pointBox);
 const supportFloating=pointButton(s.deckAction||s.supportAction,supportBox,!!(s.deckAction&&s.supportAction));
 const anchor=s.floatingActions.split(',').map(Number);
 const actionPosition=floatingPosition(anchor,viewport,saveOpen);
 const floating=actionPosition?h('div',{ref:bar,className:'objectActions',style:actionPosition},
  h('div',{className:'objectActionBar'},
   (s.open?s.editing:s.detailId>0)?h(Tooltip,{tooltip:t('copy')},h('button',{className:'objectAction',onClick:()=>{setSaveOpen(false);send(s.open?'copy':'detailCopy:'+s.detailId);},'aria-label':t('copy')},glyph('copy'))):null,
   h(Tooltip,{tooltip:t('storeTemplate')},h('button',{className:'objectAction'+(saveOpen?' selected':''),onClick:()=>{send('uiSound');if(!s.open)send('detailEdit');setLibraryOpen(false);setSaveOpen(!saveOpen);},'aria-label':t('storeTemplate'),'aria-expanded':saveOpen},glyph('saveTemplate'))),
   h(Tooltip,{tooltip:t('moveWhole')},h('button',{className:'objectAction',onClick:()=>{setSaveOpen(false);send(s.open?'moveWhole':'detailMove');},'aria-label':t('moveWhole')},glyph('move')))),
  saveOpen&&s.canStoreTemplate?h('div',{ref:popover,className:'objectSave',onKeyDownCapture:e=>{if(e.key==='Escape'){e.stopPropagation();e.preventDefault();setSaveOpen(false);}}},h('div',{className:'objectSaveHeading'},h('strong',null,t('storeTemplate')),h('button',{className:'objectAction',onClick:()=>{send('uiSound');setSaveOpen(false);},'aria-label':t('cancel')},glyph('close'))),h(TemplatePanel,{s,t,saveOnly:true,onSaved:()=>setSaveOpen(false)})):null):null;
 if(!s.open)return s.detailId>0?h(React.Fragment,null,floating,h(StairInspector,{s,t})):null;

 const widthHandle=s.widthHandle?s.widthHandle.split(',').map(Number):[];
 const points=s.guide.split(',').map(Number);

 const metrics=(s.dimensions.match(/[0-9]+(?:\.[0-9]+)?/g)||[]).map(Number);

 const bad=['range','proportion','limit','landingSpace','turn','rampSlope','walkingShape','curveNewOnly','assets','error','missing','prefabs','templateError','templateReadError','templateFull','templateNameExists','templateNameInvalid'].includes(s.status);

 if(s.open&&s.curvePrototype)return h(CurvePrototypePanel,{raw:s.curvePrototype,t,panelPosition});
 return h(React.Fragment,null,s.preparing?h(Loading,{t,anchor:s.loadingAnchor,boxRef:loadingBox}):null,h(AiEndpoints,{raw:s.autoBridge,t}),h(LandingControls,{raw:s.autoBridge,t}),JSON.parse(s.autoBridge||'{}').active?null:floating,JSON.parse(s.autoBridge||'{}').active?null:pointFloating,JSON.parse(s.autoBridge||'{}').active?null:supportFloating,h(CurveControls,{raw:s.curveEditing,t,handles:true,markersRef:curveHandles}),
  widthHandle.length===5&&widthHandle.every(Number.isFinite)?h('div',{ref:widthGrip,className:'widthHandle'+(widthHandle[4]?' dragging':''),style:{left:widthHandle[0]+'%',top:widthHandle[1]+'%'}},h('img',{src:resizeWidthIcon,alt:'',style:{transform:'rotate('+widthHandle[2]+'deg)'}}),h('span',null,widthHandle[3].toFixed(1)+' m')):null,

  !(JSON.parse(s.autoBridge||'{}').active&&JSON.parse(s.autoBridge||'{}').picked)&&!s.groupPlacement&&s.guideCount>0&&points.length===s.guideCount*2&&points.every(Number.isFinite)?h('div',{ref:waypoints,className:'markers'},(s.haveA||!s.draft?Array.from({length:s.guideCount},(_,i)=>i):[0]).map(i=>h('button',{

   key:s.guideId+':'+i,

   className:'marker'+(s.draft&&s.selectedSupport<0&&s.point===i?' active':'')+(s.hoverPoint===i?' hovered':'')+(s.moving===i?' movingMarker':''),

   disabled:s.moving>=0,style:{left:points[i*2]+'%',top:points[i*2+1]+'%'},

   title:t('movePointHint'),'aria-label':t('waypoint')+' '+(i+1),

   onMouseDown:event=>{if(event.button===0)send('dragPoint:'+s.guideId+':'+i);},
   onClick:()=>send('selectPoint:'+s.guideId+':'+i),

   onMouseEnter:()=>send('hoverPoint:'+i),onMouseLeave:()=>send('hoverPoint:-1')

  },i===0?glyph('start'):i===s.guideCount-1?glyph('end'):h('span',null,i+1),s.moving===i?h('span',{className:'markerLabel'},t('stateMoving')):null))):null,

  h('div',{className:'panel'+(JSON.parse(s.autoBridge||'{}').active?' aiPanel':''),dir:t('textDirection')==='rtl'?'rtl':'ltr',ref:panelPosition.panel,style:panelPosition.style},

   h('div',{className:'header',onMouseDown:panelPosition.start},h('div',{className:'title'},glyph('stairs'),h('strong',null,'Stair Builder')),iconButton(t('cancel'),'toggle','close')),

   s.draft?h('div',{className:'historyActions'},iconButton(t('undo'),'undo','undo',!s.canUndo),iconButton(t('redo'),'redo','redo',!s.canRedo)):null,

   s.draft?h('div',{className:'tabs',role:'tablist'},['layout','appearance','templates'].map(key=>h('button',{key,role:'tab','aria-selected':key==='templates'?libraryOpen:!libraryOpen&&tab===key,className:'tab'+((key==='templates'?libraryOpen:!libraryOpen&&tab===key)?' selected':''),onClick:()=>{setTab(key);setLibraryOpen(key==='templates');}},glyph(key==='layout'?'height':key==='appearance'?'stairs':'library'),t(key)))):null,

   h('div',{className:'body'},

    !s.draft?h('div',{className:'libraryToolbar'},button(t('new'),'new','plus','primary'),button(t('aiMode'),'aiNew','ai','aiButton'),h('button',{className:'button'+(libraryOpen?' selected':''),onClick:()=>{send('uiSound');setLibraryOpen(!libraryOpen);},'aria-expanded':libraryOpen},glyph('library'),t('templates'))):null,

    s.draft&&!libraryOpen&&tab==='layout'?h(AutoBridgeControls,{raw:s.autoBridge,t}):null,
    s.draft?h(CurveStatus,{raw:s.curveEditing,t}):null,
    !JSON.parse(s.autoBridge||'{}').active&&!libraryOpen&&s.draft&&tab==='layout'?h(CurveControls,{raw:s.curveEditing,t,draft:s.draft}):null,
    libraryOpen?h(TemplatePanel,{s,t}):null,
    s.groupPlacement?h('div',{className:'pointActions'},button(t('rotateLeft'),'rotateLeft','rotateLeft','quiet'),button(t('rotateRight'),'rotateRight','rotateRight','quiet')):null,

    (!libraryOpen&&(!s.draft||tab==='layout'))?h(React.Fragment,null,
    h('div',{className:'sectionTitle'},glyph('width'),t('width')),
    h('div',{className:'heightControl wholeWidth',dir:'ltr'},
     iconButton(t('width')+' −','shiftWidth:-1','minus',s.minWidth<=1),
     h('span',{className:'value'},widthNumber(t('width'),'width',mixedWidth?'':s.width,mixedWidth?Number(s.minWidth.toFixed(1))+'–'+Number(s.maxWidth.toFixed(1)):undefined),h('small',null,' m')),
     iconButton(t('width')+' +','shiftWidth:1','plus',s.maxWidth>=32)),

    s.draft&&!JSON.parse(s.autoBridge||'{}').active?h('div',{className:'globalMode'},h('span',null,t('allSegments')),h('div',{className:'segments'},[false,true].map(value=>h('button',{key:String(value),className:'segment'+(s.ramp===value?' selected':''),'aria-pressed':s.ramp===value,onClick:()=>{if(s.ramp!==value)send('ramp');}},t(value?'ramp':'stairs'))))):null,


    s.draft&&!JSON.parse(s.autoBridge||'{}').active?h(React.Fragment,null,

     h(RoutePointList,{s,t},h('div',{className:'inlineFields'},
     !s.groupPlacement&&s.moving<0?pointWidthControl():null,

     [['absoluteElevation','worldHeight','absoluteValue','absoluteStep'],['relativeElevation','groundHeight','relativeValue','relativeStep']].map(([label,key,command,increment])=>h('div',{key},
      h('div',{className:'sectionTitle heightLabel'},h('span',{className:'heightLabelText'},glyph('height'),t(label)),key==='groundHeight'?h('button',{className:'zeroHeight',disabled:Math.abs(s.groundHeight)<.001,onClick:()=>send('relativeValue:0'),title:t('groundZero'),'aria-label':t('groundZero')},glyph('zero')):null),
      h('div',{className:'heightControl'},iconButton(t('lower'),increment+':-1','minus'),
       h('span',{className:'value',dir:'ltr'},h('input',{key:s.point+':'+s[key],type:'number',className:'heightInput',defaultValue:Number(s[key].toFixed(2)),step:heightStep,'aria-label':t(label),onFocus:e=>e.target.select(),onBlur:e=>{const v=e.target.value.trim();if(v!==''&&Number.isFinite(Number(v)))send(command+':'+Number(v));else e.target.value=s[key];},onKeyDown:e=>{e.stopPropagation();if(e.key==='Enter'){e.preventDefault();e.target.blur();}if(e.key==='Escape'){e.preventDefault();e.target.value=s[key];e.target.blur();}}}),h('small',null,' m')),
       iconButton(t('raise'),increment+':1','plus')))))),h('div',{className:'heightSteps'},h('span',null,t('heightStep')),
      h('div',{className:'heightControl',dir:'ltr'},
       iconButton(t('heightStep')+' −','heightStepChange:-1','minus',heightStep<=.01),
       h('span',{className:'value'},h('input',{key:heightStep,type:'number',min:.01,max:10000,step:.01,
        className:'heightInput',defaultValue:heightStep,'aria-label':t('heightStep'),onFocus:e=>e.target.select(),
        onBlur:e=>{const input=e.target,raw=input.value.trim(),value=Number(raw);input.value=heightStep;
         if(raw&&Number.isFinite(value)&&value>=.01&&value<=10000&&value!==heightStep)send('heightStep:'+value);},
        onKeyDown:e=>{e.stopPropagation();if(e.key==='Escape')e.target.value=heightStep;if(e.key==='Escape'||e.key==='Enter')e.target.blur();}}),h('small',null,' m')),
       iconButton(t('heightStep')+' +','heightStepChange:1','plus',heightStep>=10000))),


     s.moving<0?h('div',{className:'pointActions'},button(t('move'),'move','move','quiet'),s.editing?button(t('branch'),'branch','plus','quiet',!s.canBranch):null):null,

     s.editing&&s.moving<0&&!s.canBranch?h('div',{className:'bridgeHint'},t('branchApplyFirst')):null,

     s.moving<0?h(CurveControls,{raw:s.curveEditing,t,next:true}):null,

     s.selectedSupport>=0?h('div',{className:'supportSelection'},button(t('deleteSupport'),'deleteSupport','trash','danger wide',s.moving>=0)):null,

     s.hiddenSupports>0?button(t('restoreSupports')+' ('+s.hiddenSupports+')','restoreSupports','support','quiet wide',s.moving>=0):null,

     s.gentle?h('div',{className:'gentleWarning'},glyph('info'),t('gentleWarning')):s.ramp?h('div',{className:'bridgeHint'},t('rampInfo')):metrics.length===3&&Number(metrics[0])===0?h('div',{className:'bridgeHint'},t('flat')):metrics.length===3?h('div',{className:'metrics'},[ ['stepCount',metrics[0]],['stepRise',(metrics[1]*100).toFixed(1)+' cm'],['stepTread',(metrics[2]*100).toFixed(1)+' cm'] ].map(([key,value])=>h('div',{key,className:'metric'},h('small',null,t(key)),h('strong',null,value)))):null

    ):null,

    ):null,

    !libraryOpen&&s.draft&&tab==='appearance'?h(React.Fragment,null,
     h('div',{className:'sectionTitle'},glyph('stairs'),t('stairStyle')),
    s.draft?appearanceChoices(['styleDefault','styleModern','styleOld','styleTunnel','styleSteel','styleWood','styleFootbridge','styleRailway'].map((key,i)=>h('button',{key,className:'styleCard'+(s.style===i?' selected':''),'aria-pressed':s.style===i,title:t(key),onClick:()=>send('style:'+i)},h('img',{src:styleIcons[i],alt:'','aria-hidden':true}),h('span',null,t(key))))):null,
     h('div',{className:'sectionTitle'},glyph('support'),t('foundation')),
     h('div',{className:'segments'},[[false,'piers'],[true,'solid']].map(([value,label])=>h('button',{key:label,disabled:value&&!!JSON.parse(s.curveEditing||'{}').hasCurves,className:'segment'+(s.solid===value?' selected':''),onClick:()=>{if(s.solid!==value)send('solid');}},t(label)))),
     h('div',{className:'sectionTitle'},glyph('guides'),t('railingStyle')),
     appearanceChoices([[-1,'styleAuto'],[0,'railNone'],[1,'styleDefault'],[2,'styleModern'],[3,'styleOld'],[4,'styleSteel'],[5,'railCurb'],[7,'styleWood'],[8,'railFootbridge'],[9,'railMesh']].map(([value,label])=>h('button',{key:value,className:'railCard'+(s.railing===value?' selected':''),'aria-pressed':s.railing===value,onClick:()=>send('railing:'+value),title:t(label)},h('img',{src:railIcons[value],alt:'','aria-hidden':true}),h('span',null,t(label))))),
     h(ColorControl,{label:t(s.style>=6?'supportPaint':'deckColor'),value:s.deckColor,command:'deckColor',t}),
     h(ColorControl,{label:t('railColor'),value:s.railColor,command:'railColor',t})
    ):null,
    !libraryOpen&&bad&&!JSON.parse(s.autoBridge||'{}').active?h('div',{className:'status'+(bad?' error':'')},glyph('info'),h('span',null,t(s.status))):null,

    s.draft&&!JSON.parse(s.autoBridge||'{}').active&&tab==='layout'&&s.connection&&s.connection!=='linksFound'?h('div',{className:'connection'},t(s.connection)):null

   ),

   s.draft&&!libraryOpen?h('div',{className:'footer'},
    h('div',{className:'snapDock'},
     h('button',{className:'snapIcon snapMaster'+((s.snapObjects||s.snapNetworks||s.snapDirections||s.snapAlignment||s.rightAngle)?' enabled':''),onClick:()=>send('snapAll'),'aria-pressed':s.snapObjects||s.snapNetworks||s.snapDirections||s.snapAlignment||s.rightAngle,title:t('snapAll'),'aria-label':t('snapAll')},h('img',{className:'icon',src:nativeSnapAll,alt:''})),
     h('span',{className:'snapDivider','aria-hidden':true}),
     ['snapObjects','snapNetworks','snapDirections','snapAlignment','rightAngle','showSnapGuides'].map(key=>
      h('div',{key,className:'snapSlot'},h(Tooltip,{tooltip:t(key)},
       h('button',{className:'snapIcon'+(s[key]?' enabled':''),onClick:()=>send(key),'aria-label':t(key),'aria-pressed':s[key]},snapGlyph(key)))))),

    h('div',{className:'actions'},button(t(s.editing?'apply':'create'),'commit','check','primary',!s.canCommit),iconButton(t('cancel'),'cancel','close'),s.editing?iconButton(t('delete'),'delete','trash'):null)

   ):null

  )

 );

}

export default registry=>{registry.append('GameTopRight',Menu);registry.append('Game',App);};



