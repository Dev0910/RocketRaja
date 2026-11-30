const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require('C:/Users/Dev/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const root=path.resolve(__dirname,'..'),out=path.join(__dirname,'renders');fs.mkdirSync(out,{recursive:true});
(async()=>{const b=await chromium.launch({headless:true,executablePath:'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});try{const p=await b.newPage(),errors=[],missing=[],checks=[];p.on('pageerror',e=>errors.push(e.message));p.on('requestfailed',r=>missing.push(r.url()));
for(const [w,h] of [[360,540],[360,640],[390,844],[450,916]]){await p.setViewportSize({width:w,height:h});await p.goto('file:///'+path.join(root,'index.html').replaceAll('\\','/')+'?capture=1');await p.evaluate(()=>document.fonts.ready);
for(const route of ['Home','Player','Products','Legacy','Shop','ProductDetail:0','CardDetail:0','CardDetail:16','CardDetail:26','Skills','SkillDetail:0','Prestige','Settings','Statistics','Upgrades','TapTraining','Offline','Welcome','Account','DrawReveal','Naming','Help','Privacy','Odds','Appearance','BuyAll']){
 await p.evaluate(r=>classicPreview.navigate(r),route);await p.waitForTimeout(80);
 await p.evaluate(()=>Promise.all([...document.images].map(i=>i.decode().catch(()=>{}))));
 const measure=await p.evaluate(()=>{const app=document.querySelector('#app'),world=app.querySelector('.world'),r=world.getBoundingClientRect(),nav=app.querySelector('.navigation').getBoundingClientRect(),s=app.clientWidth/360,h=app.querySelector('#app-inner').clientHeight/s;return {world:r.height,expected:Math.max(220,Math.min(470,h*(h<600?.5:.51)))*s,nav:nav.height,scale:s,overflow:document.documentElement.scrollWidth>innerWidth+1,broken:[...document.images].filter(i=>i.offsetParent&&!i.naturalWidth).map(i=>i.src),metadata:document.querySelectorAll('#unity-metadata').length}});
 assert.ok(Math.abs(measure.world-measure.expected)<1,route+' stall height');assert.ok(Math.abs(measure.nav-64*measure.scale)<1,route+' nav height');assert.equal(measure.overflow,false);assert.deepEqual(measure.broken,[]);assert.equal(measure.metadata,1);checks.push({w,h,route,...measure});
 if((w===360&&h===640||w===390)&&['Home','Player','Products','Legacy','Shop','ProductDetail:0','CardDetail:0','Skills','Settings','Welcome'].includes(route)){await p.waitForTimeout(450);await p.screenshot({path:path.join(out,route.replace(':','-')+'-'+w+'x'+h+'.png')});}
}}
assert.deepEqual(errors,[]);assert.deepEqual(missing,[]);
for(const fixture of ['new','opened','growing','progressed','prestige','rebuilt'])for(const route of ['Home','Player','Products','Legacy','Shop']){await p.evaluate(([f,r])=>{classicPreview.reset(f);classicPreview.navigate(r)},[fixture,route]);assert.equal(await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1),false);checks.push({fixture,route});}
await p.evaluate(()=>{classicPreview.reset('new');classicPreview.navigate('Products')});
assert.equal(await p.locator('.native-guide,[data-action=Tip],[data-action=LearnTip]').count(),0);
await p.evaluate(()=>classicPreview.navigate('Help'));
assert.equal(await p.locator('.modal-layer[data-screen=Help] h2').innerText(),'How to play');
await p.evaluate(()=>classicPreview.navigate('Shop'));assert.equal(await p.locator('#scroll-Shop [data-action=Purchase]:enabled').count(),0);assert.doesNotMatch(await p.locator('#scroll-Shop').innerText(),/₹|Try again|Preview prices/);
fs.writeFileSync(path.join(__dirname,'html-checks.json'),JSON.stringify({passed:true,checks,errors,missing},null,2));console.log('PASS '+checks.length+' native-layout viewport/route checks, manual help, production Shop, local images and metadata.');
}finally{await b.close()}})().catch(e=>{console.error(e);process.exit(1)});
