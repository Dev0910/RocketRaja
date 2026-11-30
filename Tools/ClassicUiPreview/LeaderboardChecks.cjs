const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require('playwright');

const htmlRoot = path.resolve(__dirname, '../../UI Builder/HTML');
const renderDir = path.join(htmlRoot, 'Classic/renders/leaderboards');
const contentType = { '.html':'text/html', '.css':'text/css', '.js':'text/javascript',
 '.svg':'image/svg+xml', '.png':'image/png', '.woff2':'font/woff2', '.webp':'image/webp' };

async function startServer() {
 const server = http.createServer(async (request, response) => {
  try {
   const relative = decodeURIComponent(new URL(request.url, 'http://localhost').pathname).slice(1);
   const file = path.resolve(htmlRoot, relative);
   if (!file.startsWith(htmlRoot + path.sep)) { response.writeHead(403).end(); return; }
   const bytes = await fs.readFile(file);
   response.writeHead(200, { 'Content-Type': contentType[path.extname(file)] || 'application/octet-stream' }).end(bytes);
  } catch {
   response.writeHead(404).end();
  }
 });
 await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
 return server;
}

(async () => {
 const server = await startServer();
 let browser;
 try {
  browser = await chromium.launch({ headless:true, executablePath:process.env.CLASSIC_BROWSER });
  const page = await browser.newPage({ viewport:{width:390,height:844}, reducedMotion:'reduce' });
  const errors = [], consoleErrors = [], writes = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => { if (message.type() === 'error') consoleErrors.push(message.text()); });
  page.on('response', response => { if (response.status() >= 400) errors.push(response.url() + ' ' + response.status()); });
  page.on('request', request => {
   if (!['GET','HEAD'].includes(request.method())) writes.push(request.method() + ' ' + request.url());
  });
  const address = 'http://127.0.0.1:' + server.address().port + '/Classic/index.html?capture&';
  const board = page.getByRole('dialog', { name:'Leaderboards', exact:true });
  const button = (name, scope=board) => scope.getByRole('button', {name, exact:true});
  const entry = page.locator('#leaderboards-open');
  const save = async (file, query) => {
   if (query) await visit(query);
   await page.screenshot({ path:path.join(renderDir, file + '.png'), animations:'disabled' });
  };
  async function visit(query) {
   await page.goto(address + query);
   await page.evaluate(() => document.fonts.ready);
  }
  function pass(message) { console.log('PASS ' + message); }

  await fs.mkdir(renderDir, { recursive:true });
  for (const [width,height] of [[360,540],[360,640],[390,844],[450,916],[1080,2200]]) {
   await page.setViewportSize({width,height});
   await visit('screen=Home&leaderboardName=Festival%20Lane');
   const homeEntry = page.locator('#leaderboards-home-open');
   const placement = await homeEntry.evaluate(el => {
    const scale = window.classicViewport.scale(), rect = el.getBoundingClientRect();
    const others = [...document.querySelectorAll('.world .cash,.world .settings,#daily-login-open,#stall-tap,.shop-title,.shelves .product')];
    const intersections = others.filter(node => {
     const other = node.getBoundingClientRect();
     return other.width && other.height && rect.left < other.right && rect.right > other.left &&
      rect.top < other.bottom && rect.bottom > other.top;
    }).map(node => node.id || node.className);
    const action = JSON.parse(document.querySelector('#unity-metadata').textContent).actions.LeaderboardOpen;
    return { width:rect.width/scale,height:rect.height/scale,intersections,
     mapped:action.triggerIds.includes(el.id),hit:document.elementFromPoint(rect.x+rect.width/2,rect.y+rect.height/2).closest('#leaderboards-home-open')===el };
   });
   assert.ok(placement.width>=48 && placement.height>=47.5 && placement.mapped && placement.hit,JSON.stringify(placement));
   assert.deepEqual(placement.intersections,[]);
   if (width===360 && height===540 || width===390) await save('home-'+width+'x'+height);
   if (width===360 && height===540) {
    await homeEntry.focus();
    await page.keyboard.press('Enter');
   } else {
    await homeEntry.click();
   }
   await board.waitFor();
   await button('Back to Home').waitFor();
   const snapshot = await page.evaluate(()=>window.classicPreview.getSnapshot());
   assert.deepEqual(snapshot.sheets,['Leaderboards']);
   assert.equal(snapshot.tab,'Home');
   assert.equal(snapshot.events.some(event=>event.action==='Tap'),false);
   await button('Back to Home').click();
   assert.equal(await homeEntry.evaluate(el=>document.activeElement===el),true);
   await page.locator('#nav-Player').click();
   assert.equal(await homeEntry.isHidden(),true);
   pass(width+'×'+height+' Home Ranks opens in one action and clears the cash, Settings, calendar, shelves and stall tap');
  }
  await page.setViewportSize({width:390,height:844});
  await visit('screen=Player&leaderboardName=Festival%20Lane');
  await page.getByRole('button', {name:'Stats',exact:true}).click();
  const statistics = page.locator('[data-screen=Statistics]');
  assert.equal(await statistics.getByText('Fame', {exact:true}).count(),0);
  const lifetimeEarnings = await statistics.getByText('Lifetime earnings',{exact:true})
   .evaluate(label=>label.nextElementSibling.textContent);
  await entry.scrollIntoViewIfNeeded();
  await save('statistics-390x844');
  const statisticsScroll = () => page.locator('[data-screen=Statistics] .modal-body').evaluate(el => el.scrollTop);
  const originalScroll = await statisticsScroll();
  await entry.click();
  await board.waitFor();
  assert.equal(await board.locator('#leaderboard-name').innerText(),'Festival Lane');
  await save('join-390x844');
  await button('Back to Statistics').click();
  assert.equal(await board.count(),0);
  assert.equal(await entry.evaluate(el => document.activeElement === el),true);
  assert.equal(await statisticsScroll(),originalScroll);
  pass('Player → Stats → Leaderboards preserves the parent scroll and return focus');
  await entry.click();
  await button('Join leaderboards').click();
  await button('All-Time').click();
  assert.equal(await board.locator('#leaderboard-personal b').innerText(),lifetimeEarnings);
  pass('All-Time uses the same saved-earnings fixture as Statistics');

  await visit('screen=Leaderboards&state=new&leaderboardName=unnamed');
  await button('Name your stall').click();
  const naming = page.getByRole('dialog', {name:'Make it your own'});
  await naming.waitFor();
  await naming.locator('input').fill('!!!');
  await button('Save shop name',naming).click();
  assert.equal(await naming.locator('input').getAttribute('aria-invalid'),'true');
  await naming.locator('input').fill('Lantern Corner');
  await button('Save shop name',naming).click();
  assert.equal(await board.locator('#leaderboard-name').innerText(),'Lantern Corner');
  await button('Join leaderboards').click();
  assert.equal(await button('Joining…').isDisabled(),true);
  await board.getByText('Your rank · Unranked',{exact:true}).waitFor();
  await button('All-Time').click();
  assert.equal(await board.locator('#leaderboard-personal b').innerText(),'₹0');
  pass('An unnamed stall uses Classic Naming, previews the valid name, and confirms join once');

  const getRank = () => board.locator('#leaderboard-personal').innerText();
  const ready = 'screen=Leaderboards&leaderboard=rankings&leaderboardName=Festival%20Lane';
  for (const [width,height] of [[360,540],[360,640],[390,844],[450,916],[1080,2200]]) {
   await page.setViewportSize({width,height});
   await visit(ready);
   await board.waitFor();
   assert.match(await getRank(),/#86/);
   assert.equal(await board.locator('tbody tr').count(),50);
   assert.deepEqual(await board.locator('tbody tr td:first-child').allTextContents().then(values=>values.slice(0,4)),['1','2','2','4']);
   const layout = await board.evaluate(element => {
    const scale = window.classicViewport.scale();
    const rect = element.getBoundingClientRect(), frame = getComputedStyle(element,'::before');
    const list = element.querySelector('.leaderboard-list'), own = element.querySelector('#leaderboard-personal');
    const start = own.getBoundingClientRect().top;
    list.scrollTop = list.scrollHeight;
    const rankPinned = start === own.getBoundingClientRect().top;
    list.scrollTop = 0;
    const thirdRowFits = list.querySelector('tbody tr:nth-child(3)').getBoundingClientRect().bottom<=list.getBoundingClientRect().bottom+1;
    return { bounds:rect.toJSON(), frame:frame.borderImageSource, rankPinned, scroll:list.scrollHeight>list.clientHeight,
     widths:[element.clientWidth,element.scrollWidth,list.clientWidth,list.scrollWidth],
     horizontal:list.scrollWidth > list.clientWidth+1, thirdRowFits,
     controls:[...element.querySelectorAll('button:not([hidden])')].map(button=>{
      const {width,height,bottom}=button.getBoundingClientRect();
      return { id:button.id,width:width/scale,height:height/scale,bottom };
     }) };
   });
   assert.match(layout.frame,/popup-refresh\/frame\.png/);
   assert.ok(layout.bounds.top>=0 && layout.bounds.bottom<=height+1, JSON.stringify(layout));
   assert.ok(layout.rankPinned && layout.scroll && !layout.horizontal && layout.thirdRowFits,JSON.stringify(layout));
   assert.ok(layout.controls.every(c=>c.width>=47.5&&c.height>=47.5&&c.bottom<=layout.bounds.bottom+1),JSON.stringify(layout.controls));
   const metadata = await page.evaluate(() => {
    const parsed = JSON.parse(document.getElementById('unity-metadata').textContent);
    const controls = [...document.querySelectorAll('[data-action^=Leaderboard]')];
    const bindings = Object.entries(parsed.bindings).filter(([key])=>key.startsWith('leaderboard'));
    return { count:document.querySelectorAll('#unity-metadata').length,
     controls:controls.every(el=>parsed.actions[el.dataset.action]?.triggerIds.includes(el.id)&&el.dataset.unityListenerOwner),
     bindings:bindings.every(([,binding])=>binding.targetIds.every(id=>document.getElementById(id))),
     unique:controls.length===new Set(controls.map(el=>el.id)).size };
   });
   assert.deepEqual(metadata,{count:1,controls:true,bindings:true,unique:true});
   if ([[360,540],[390,844],[1080,2200]].some(([w,h])=>w===width&&h===height)) await save('weekly-'+width+'x'+height);
   pass(width+'×'+height+' fits the shared frame, safe 48 px controls, independent score scroll and bound metadata');
  }
  await page.setViewportSize({width:390,height:844});
  await visit(ready);
  await button('Monthly').click();
  await board.getByText('Last month’s leader',{exact:true}).waitFor();
  await save('monthly-390x844');
  await button('All-Time').click();
  assert.equal(await board.locator('#leaderboard-records').count(),0);
  assert.equal(await button('All-Time').getAttribute('aria-pressed'),'true');
  assert.match(await getRank(),/#103/);
  await save('all-time-390x844');
  await button('Leave leaderboards').click();
  const confirm = page.getByRole('dialog',{name:'Leave leaderboards?'});
  await confirm.waitFor();
  await save('confirm-leave-390x844');
  await button('Stay on the board',confirm).click();
  assert.match(await getRank(),/#103/);
  await button('Leave leaderboards').click();
  await button('Leave leaderboards',confirm).click();
  await button('Join leaderboards').waitFor();
  pass('Monthly and All-Time bind their own data; leave cancellation preserves the board and confirmation returns to opt-in');

  await page.setViewportSize({width:360,height:540});
  for (const [sample, copy] of Object.entries({empty:'No ranked stalls yet',loading:'Loading rankings…',
   offline:'You’re offline',stale:'Showing last synced scores.',error:'Couldn’t load rankings'})) {
   await visit('screen=Leaderboards&leaderboard='+sample+'&board=monthly&leaderboardName=Festival%20Lane');
   await board.getByText(copy,{exact:true}).waitFor();
   await save(sample+'-360x540');
   if (sample==='stale') {
    assert.match(await getRank(),/#74/);
    await button('Retry').click();
    await board.getByText(copy,{exact:true}).waitFor({state:'hidden'});
   }
   if (sample==='offline') {
    await button('Retry').click();
    await board.getByText('Loading rankings…',{exact:true}).waitFor();
    await board.locator('#leaderboard-personal').waitFor();
   }
   pass(sample+' state and applicable retry at compact size');
  }
  await visit('screen=Leaderboards&leaderboard=join&leaderboardResult=offline');
  await button('Join leaderboards').click();
  await board.getByText('You’re offline. Reconnect and try again.',{exact:true}).waitFor();
  assert.equal(await button('Join leaderboards').isEnabled(),true);
  await visit(ready+'&leaderboardResult=error');
  await button('Leave leaderboards').click();
  await button('Leave leaderboards',confirm).click();
  await confirm.getByText('Couldn’t leave the rankings. Try again.',{exact:true}).waitFor();
  assert.equal(await button('Leave leaderboards',confirm).isEnabled(),true);
  await visit('screen=Leaderboards&leaderboard=join');
  await button('Join leaderboards').click();
  await page.keyboard.press('Escape');
  await entry.waitFor();
  await entry.click();
  await button('Join leaderboards').waitFor();
  await page.waitForTimeout(500);
  assert.equal(await button('Join leaderboards').isEnabled(),true);
  pass('Offline join, failed leave and dismissal during an in-flight join never settle a duplicate fixture operation');

  assert.deepEqual(writes,[]);
  assert.deepEqual(errors,[]);
  assert.deepEqual(consoleErrors,[]);
  pass('No browser exceptions, failed assets, or network writes');
 } finally {
  await browser?.close();
  await new Promise(resolve=>server.close(resolve));
 }
})().catch(error=>{ console.error(error); process.exitCode=1; });
