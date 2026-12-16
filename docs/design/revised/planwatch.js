// Plays Watch it build on the tote wall plan page with a stub renderer and logs each caption.
const fs=require('fs');const s=fs.readFileSync(process.argv[2],'utf8');
global.window=global;global.self=global;global.addEventListener=()=>{};global.removeEventListener=()=>{};
global.document={addEventListener(){},removeEventListener(){},hidden:false,createElement:()=>({getContext:()=>({measureText:()=>({width:10}),fillRect(){},strokeRect(){},fillText(){}})})};
global.matchMedia=()=>({matches:false});global.devicePixelRatio=2;
global.ResizeObserver=class{observe(){}disconnect(){}};let ioCb;global.IntersectionObserver=class{constructor(cb){ioCb=cb}observe(){}disconnect(){}};
let rafQ=[];global.requestAnimationFrame=(fn)=>{rafQ.push(fn);return rafQ.length};global.cancelAnimationFrame=()=>{};let T0=0;global.performance={now:()=>T0};
global.THREE=require('/home/user/work/vendor/x0.149.0/package/build/three.cjs');
eval(fs.readFileSync('/home/user/work/lib/c1x-wall-v2.js','utf8'));eval(fs.readFileSync('/home/user/work/lib/c1x-concepts.js','utf8'));
THREE.WebGLRenderer=class{constructor(){this.domElement={}}setClearColor(){}setPixelRatio(){}setSize(){}render(sc){sc.updateMatrixWorld();}dispose(){}};
const ctx2d={setTransform(){},clearRect(){},beginPath(){},moveTo(){},lineTo(){},stroke(){},fillRect(){},strokeRect(){},fillText(){},measureText:()=>({width:10}),setLineDash(){},closePath(){},drawImage(){}};
const el=(w,h)=>({clientWidth:w,clientHeight:h,style:{},addEventListener(){},removeEventListener(){},setPointerCapture(){},getContext:()=>ctx2d});
class DCLogic{constructor(p){this.props=p||{};this.state={};}setState(o){Object.assign(this.state,o);}}
global.setTimeout=(f)=>{f();return 1};global.clearTimeout=()=>{};
global.location={search:'',href:'x',pathname:'/'};global.history={replaceState(){}};
const m=s.match(/<script type="text\/x-dc"[^>]*>([\s\S]*?)<\/script>/);
const C=new Function('DCLogic',m[1]+'\n;return Component;')(DCLogic);
const c=new C({});if(process.env.MOUNT==='wall')c.state.mounting='wall';let v=c.renderVals();
['setDim','setTote','setAsm'].forEach(k=>v[k]&&v[k](el(400,320)));
v.eSteps.forEach(x=>x.setRef(el(300,225)));v.related.forEach(x=>x.setRef(el(300,170)));
c.canvasEl=el(800,500);c.componentDidMount();
const pump=(sec)=>{const n=Math.round(sec/0.016);for(let i=0;i<n;i++){T0+=16;const q=rafQ;rafQ=[];q.forEach(fn=>fn(T0));}};
pump(1);
console.log('button:',v.canWatch,v.watchLabel,'extras',c.extras.length,'items',c.items.length);
v.toggleWatch();v=c.renderVals();console.log('label now',v.watchLabel,'extras hidden',c.extras.every(o=>!o.visible));
let last='';
for(let i=0;i<2000&&c.wplan;i++){pump(0.05);const vis=c.items.filter(it=>it.h.visible).length,hot=c.items.filter(it=>it.mesh&&it.mesh.material===c.freshMat).length;
 if(c.state.watchText!==last){last=c.state.watchText;console.log(last,'| visible',vis,'hot',hot);}}
pump(0.5);
const bad=c.items.filter(it=>!it.h.visible||it.h.position.distanceTo(it.home)>1e-6||!it.h.quaternion.equals(it.hq)||it.h.scale.y!==1);
console.log('end:',c.state.watchText,'| out of place',bad.length,'extras back',c.extras.every(o=>o.visible),'label',c.renderVals().watchLabel);
// skip mid-way, then a size change mid-play
c.renderVals().toggleWatch();pump(2);c.renderVals().toggleWatch();pump(0.2);
console.log('skip:',c.items.filter(it=>!it.h.visible||it.h.position.distanceTo(it.home)>1e-6).length,'playing',c.state.playing);
c.renderVals().toggleWatch();pump(1);c.setState({bays:5});c.componentDidUpdate();pump(0.5);
console.log('resize mid-play: playing',c.state.playing,'items',c.items.length,'hidden',c.items.filter(it=>!it.h.visible).length);
global.matchMedia=()=>({matches:true});c.renderVals().toggleWatch();console.log('calm:',c.state.watchText,c.state.playing);
c.componentWillUnmount();console.log('freshMat after unmount',c.freshMat);
