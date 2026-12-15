// Plays Watch it build on a paid plan page (product and build views) with a stub renderer.
const fs=require('fs');const f=process.argv[2];const s=fs.readFileSync(f,'utf8');
global.window=global; global.self=global;
global.document={addEventListener(){},removeEventListener(){},hidden:false};
let calmM=false;global.matchMedia=()=>({matches:calmM});global.devicePixelRatio=2;
let ioCb=null;global.ResizeObserver=class{observe(){}disconnect(){}};global.IntersectionObserver=class{constructor(cb){ioCb=cb}observe(){}disconnect(){}};
let rafQ=[];global.requestAnimationFrame=(fn)=>{rafQ.push(fn);return rafQ.length};global.cancelAnimationFrame=()=>{};let T0=0;global.performance={now:()=>T0};
global.THREE=require('/home/user/work/vendor/x0.149.0/package/build/three.cjs');
eval(fs.readFileSync('/home/user/work/lib/c1x-concepts.js','utf8'));
let poses=[];const F0=window.C1XConcept;window.C1XConcept=(T)=>{const A=F0(T);const b0=A.buildModelScene;A.buildModelScene=(...a)=>{const b=b0(...a);const sp=b.setPose;b.setPose=(o)=>{poses.push(o);return sp.call(b,o)};return b};return A};
THREE.WebGLRenderer=class{setPixelRatio(){}setClearColor(){}setSize(){}render(sc){sc.updateMatrixWorld();}dispose(){}};
const ctx=new Proxy({measureText:(t)=>({width:t.length*8})},{get:(o,k)=>k in o?o[k]:()=>{},set:()=>true});
const el=(w,h)=>({clientWidth:w,clientHeight:h,style:{},width:0,height:0,addEventListener(){},removeEventListener(){},getContext:()=>ctx,setPointerCapture(){}});
class DCLogic{constructor(p){this.props=p||{};this.state={};}setState(o){Object.assign(this.state,o);if(this.componentDidUpdate)this.componentDidUpdate();}}
const m=s.match(/<script type="text\/x-dc"[^>]*data-props='([^']*)'>([\s\S]*?)<\/script>/);
const C=new Function('DCLogic',m[2]+'\n;return Component;')(DCLogic);
for (const owned of [false,true]) {
  poses=[];const c=new C(owned?{bought:'true'}:{});const v=c.renderVals();v.setCanvas(el(1000,625));v.setLabels(el(1000,625));v.setBox(el(1000,625));
  c.componentDidMount();ioCb([{isIntersecting:true}]);
  const pump=(sec)=>{const n=Math.round(sec/0.016);for(let i=0;i<n;i++){T0+=16;const q=rafQ;rafQ=[];q.forEach(fn=>fn(T0));}};
  pump(1);
  if(owned){c.setState({mode:'exploded'});pump(1);}
  console.log(owned?'BUILD PAGE':'PRODUCT PAGE','button',c.renderVals().canWatch,c.renderVals().watchLabel);
  c.renderVals().toggleWatch();let last='',steps=new Set();
  for(let i=0;i<1000&&c.state.playing;i++){pump(0.05);const p=poses[poses.length-1];if(p&&p.step)steps.add(p.step);if(c.state.watchText!==last){last=c.state.watchText;console.log(' ',last,'| explode',p.explode.toFixed(2));}}
  pump(1);const p=poses[poses.length-1];
  console.log(' end:',c.state.watchText,'| playing',c.state.playing,'steps posed',[...steps].join(','),'| final pose step',p.step,'explode',p.explode.toFixed(2),'mode',c.state.mode);
  c.renderVals().toggleWatch();pump(2);c.setState({mode:'built'});pump(0.2);console.log(' mode change mid-play: playing',c.state.playing,'text',JSON.stringify(c.state.watchText));
  c.renderVals().toggleWatch();pump(1);c.renderVals().toggleWatch();pump(0.2);console.log(' skip: playing',c.state.playing,'pose step',poses[poses.length-1].step);
  calmM=true;c.renderVals().toggleWatch();console.log(' calm:',c.state.watchText,c.state.playing);calmM=false;
  c.componentWillUnmount();
}
