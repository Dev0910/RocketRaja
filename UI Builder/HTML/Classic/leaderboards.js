/* Leaderboard review fixtures. All requests and enrollment are browser-memory demonstrations. */
(() => {
 'use strict';
 const labels = { weekly: 'Weekly', monthly: 'Monthly', allTime: 'All-Time' };
 const periods = {
  weekly: { ends: 'Ends Mon, 30 Nov · 12:00 AM IST', score: '₹8.46M', rank: 86,
   best: '₹10.91M', previous: 'Last week’s leader', winner: 'Lantern House · ₹231.6M',
   first: ['₹285.7M', '₹210.4M', '₹210.4M'] },
  monthly: { ends: 'Ends Tue, 1 Dec · 12:00 AM IST', score: '₹12.62M', rank: 74,
   best: '₹16.15M', previous: 'Last month’s leader', winner: 'Rangoli Corner · ₹720.4M',
   first: ['₹980.2M', '₹780.1M', '₹746.5M'] },
  allTime: { rank: 103, first: ['₹12.48B', '₹11.26B', '₹9.74B'] }
 };
 const scenarios = new Set(['join', 'rankings', 'empty', 'loading', 'offline', 'stale', 'error']);
 const firstStalls = ['Spark Bazaar', 'Marigold Market', 'Rangoli Corner'];
 const marketNames = ['Amber', 'Festival', 'Lotus', 'Peacock', 'Saffron', 'Sunrise', 'Jasmine'];
 const marketPlaces = ['Avenue', 'Chowk', 'Court', 'Garden', 'Lane', 'Square', 'Street'];
 const moreStalls = marketNames.flatMap(name => marketPlaces.map(place => name + ' ' + place)).slice(0, 47);
 const rowKey = name => name.toLowerCase().replaceAll(' ', '-');
 const supportedName = /^[\u0020-\u007e\u00a1-\u00ac\u00ae-\u00ff\u0100-\u0132\u0134-\u017e\u2010\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u20b9]{1,24}$/u;

 function cleanName(input) {
  const value = input.replace(/^ +| +$/g, '').normalize('NFC');
  return supportedName.test(value) && /[\p{L}\p{Nd}]/u.test(value) ? value : '';
 }

 window.createClassicLeaderboards = ({ state, query, open, close, renderSheet, esc, lifetime }) => {
  const snapshots = new Map();
  const current = () => state.stack.at(-1)?.name;
  let named, joined, publicName, fresh, board, sample, connection, loading, issue, request, defaultBoard;
  const outcome = () => ['offline', 'error'].includes(query.get('leaderboardResult'))
   ? query.get('leaderboardResult') : 'ready';
  const bind = (id, binding) => `id="${id}" data-unity-binding="${binding}"`;

  function reset() {
   cancel();
   sample = scenarios.has(query.get('leaderboard')) ? query.get('leaderboard') : 'join';
   defaultBoard = Object.hasOwn(labels, query.get('board')) ? query.get('board') : 'weekly';
   board = defaultBoard;
   const sampleName = cleanName(query.get('leaderboardName') || '');
   if (sampleName && sampleName !== 'unnamed') state.name = sampleName;
   named = query.get('leaderboardName') !== 'unnamed' && (state.fixture !== 'new' || Boolean(sampleName));
   joined = sample !== 'join';
   publicName = joined ? state.name : '';
   fresh = false;
   connection = sample === 'stale' ? 'offline' : ['offline', 'error'].includes(sample) ? sample : 'ready';
   loading = sample === 'loading';
   snapshots.clear();
   if (sample === 'rankings' || sample === 'stale' || sample === 'empty') snapshots.set(board, snapshot());
  }

  function cancel() {
   request = (request || 0) + 1;
   loading = false;
   issue = '';
  }

  function show(from) {
   if (current() !== 'Statistics' && (state.stack.length || state.tab !== 'Home')) return;
   board = defaultBoard;
   if (joined && connection === 'ready' && !loading && !snapshots.has(board)) snapshots.set(board, snapshot());
   open('Leaderboards', from);
  }

  function choose(next) {
   if (current() !== 'Leaderboards' || !joined || !Object.hasOwn(labels, next) || board === next) return;
   cancel();
   board = next;
   if (connection === 'ready' && !snapshots.has(board)) snapshots.set(board, snapshot());
   renderSheet();
  }

  function perform(route, finish) {
   if (current() !== route || loading) return;
   const token = ++request;
   loading = true;
   issue = '';
   renderSheet();
   setTimeout(() => {
    if (request !== token || current() !== route) return;
    loading = false;
    const result = outcome();
    finish(result);
    renderSheet();
   }, 420);
  }

  function name(from) {
   if (current() === 'Leaderboards' && !joined) open('Naming', from);
  }

  function enroll() {
   if (joined || !named || !cleanName(state.name)) return;
   perform('Leaderboards', result => {
    if (result !== 'ready') { issue = result; return; }
    joined = fresh = true;
    publicName = cleanName(state.name);
    board = 'weekly';
    connection = 'ready';
    snapshots.set(board, snapshot());
   });
  }

  function retry() {
   if (!joined || connection === 'ready') return;
   perform('Leaderboards', result => {
    connection = result;
    if (result === 'ready') snapshots.set(board, snapshot());
   });
  }

  function askLeave(from) {
   if (joined && current() === 'Leaderboards' && !loading) open('LeaderboardLeave', from);
  }

  function leave() {
   if (!joined) return;
   perform('LeaderboardLeave', result => {
    if (result !== 'ready') { issue = result; return; }
    joined = fresh = false;
    publicName = '';
    snapshots.clear();
    close();
   });
  }

  function snapshot() {
   const period = periods[board];
   const timed = board !== 'allTime';
   const score = sample === 'empty' || (timed && fresh) ? '₹0' : timed ? period.score : lifetime();
   const rows = firstStalls.concat(moreStalls).map((name, index) => ({
    name, rank: board === 'weekly' && index === 2 ? 2 : index + 1,
    score: period.first[index] || (board === 'allTime' ? '₹' + (9.7 - index * .11).toFixed(2) + 'B'
     : '₹' + (board === 'weekly' ? 204 - index * 3.8 : 733 - index * 9.7).toFixed(1) + 'M')
   }));
   return { rows: sample === 'empty' ? [] : rows, own: {
    name: publicName, rank: score === '₹0' ? 0 : period.rank, score
   }, best: !fresh && sample !== 'empty' && period.best,
    winner: sample !== 'empty' && period.winner };
  }

  function control(id, action, text, kind = 'secondary', param = '', busy = false, extras = '') {
   return `<button type="button" id="${id}" data-action="${action}" data-param="${param}" class="leaderboard-control ${kind}" ${busy ? 'disabled' : ''} ${extras}>${text}</button>`;
  }

  function statisticsEntry(layer) {
   const lifetime = layer.querySelectorAll('.popup-ledger')[1];
   if (lifetime) lifetime.insertAdjacentHTML('afterend',
    control('leaderboards-open', 'LeaderboardOpen', 'Leaderboards <span aria-hidden="true">›</span>', 'primary', 'Statistics'));
  }

  function failureText(operation) {
   return issue === 'offline' ? 'You’re offline. Reconnect and try again.' :
    issue === 'error' ? `Couldn’t ${operation}. Try again.` : '';
  }

  function joinView() {
   const explicitName = named && cleanName(state.name);
   return {
    title: 'Leaderboards',
    body: `<section class="leaderboard-intro">
     <h3>Join the rankings</h3>
     <p>Your stall name and earnings will appear on the leaderboard when you join.</p>
     <div class="leaderboard-name"><span>Your stall name</span><strong ${bind('leaderboard-name', 'leaderboardEnrollmentName')}>${esc(explicitName || 'Choose a stall name')}</strong></div>
     <p class="leaderboard-note">Offline earnings count when synced.<br>Your existing earnings count toward All-Time.</p>
     <p ${bind('leaderboard-join-status', 'leaderboardOperationStatus')} class="leaderboard-message" role="status" ${issue ? '' : 'hidden'}>${failureText('join the rankings')}</p>
    </section>`,
    footer: (explicitName ? control('leaderboard-join', 'LeaderboardJoin', loading ? 'Joining…' : 'Join leaderboards', 'primary', '', loading)
     : control('leaderboard-name-action', 'LeaderboardName', 'Name your stall', 'primary')) +
     control('leaderboard-join-back', 'Close', state.stack.at(-2)?.name === 'Statistics' ? 'Back to Statistics' : 'Back to Home')
   };
  }

  function rankingTable(rows) {
   if (!rows.length) return '<div class="leaderboard-state"><h3>No ranked stalls yet</h3><p>Earn and sync to start climbing.</p></div>';
   return `<div class="leaderboard-list" ${bind('leaderboard-list', 'leaderboardRows')} role="region" aria-label="Top 50 stalls" tabindex="0"
     data-unity-name="LeaderboardList" data-runtime-status="new-approved" data-unity-listener-owner="Leaderboard presenter" data-unity-interactability="Scrolls when ranked rows are available">
    <table><thead><tr><th scope="col">Rank</th><th scope="col">Stall</th><th scope="col">Earnings</th></tr></thead>
    <tbody>${rows.map(row => `<tr id="leaderboard-row-${rowKey(row.name)}" data-unity-collection-id="leaderboardRows" data-unity-template-id="LeaderboardRow" data-unity-item-key="${rowKey(row.name)}">
     <td>${row.rank}</td><td class="leaderboard-stall" title="${esc(row.name)}">${esc(row.name)}</td><td>${row.score}</td></tr>`).join('')}</tbody></table>
   </div>`;
  }

  function records(snapshot) {
   if (!snapshot.best && !snapshot.winner) return '';
   return `<dl class="leaderboard-records" ${bind('leaderboard-records', 'leaderboardRecords')}>
    ${snapshot.best ? `<dt>Your ${board} best</dt><dd>${snapshot.best}</dd>` : ''}
    ${snapshot.winner ? `<dt>${periods[board].previous}</dt><dd>${snapshot.winner}</dd>` : ''}
   </dl>`;
  }

  function rankingsView() {
   const snapshot = snapshots.get(board), period = periods[board];
   const stale = connection !== 'ready' && snapshot;
   const retryButton = () => control('leaderboard-retry', 'LeaderboardRetry', loading ? 'Retrying…' : 'Retry', 'primary', '', loading);
   const status = !snapshot && (connection !== 'ready' || loading)
    ? `<div class="leaderboard-state" ${bind('leaderboard-status', 'leaderboardOperationStatus')} role="status">
      <h3>${loading ? 'Loading rankings…' : connection === 'offline' ? 'You’re offline' : 'Couldn’t load rankings'}</h3>
      ${loading ? '' : `<p>${connection === 'offline' ? 'Your stall can keep earning.<br>Scores update when you reconnect.' : 'Try again to refresh the scoreboard.'}</p>${retryButton()}`}
     </div>` : '';
   return {
    title: 'Leaderboards',
    body: `<div class="leaderboard-periods" role="group" aria-label="Ranking period">
     ${Object.entries(labels).map(([id, label]) => control('leaderboard-period-' + id, 'LeaderboardPeriod',
       label, board === id ? 'primary' : 'secondary', id, false, `aria-pressed="${board === id}"`)).join('')}
    </div>
    ${status || `<p class="leaderboard-note" ${bind('leaderboard-period-summary', 'leaderboardPeriodSummary')}>${period.ends ? period.ends + '<br>' : ''}Offline earnings count when synced.</p>
      <div ${bind('leaderboard-personal', 'leaderboardOwnRank')} class="leaderboard-personal">
       <span>${snapshot.own.rank ? 'Your rank · #' + snapshot.own.rank : 'Your rank · Unranked'}</span>
       <strong title="${esc(snapshot.own.name)}" class="leaderboard-stall">${esc(snapshot.own.name)}</strong>
       <b>${snapshot.own.score}</b>
      </div>
      ${stale ? `<div ${bind('leaderboard-status', 'leaderboardOperationStatus')} class="leaderboard-stale" role="status"><span>Showing last synced scores.</span>${retryButton()}</div>` : ''}
      ${rankingTable(snapshot.rows)}${records(snapshot)}`}`,
    footer: status ? '' : control('leaderboard-leave', 'LeaderboardAskLeave', 'Leave leaderboards', 'secondary', '', loading)
   };
  }

  function confirmation() {
   return {
    title: 'Leave leaderboards?',
    body: `<div class="leaderboard-state">
     <p>Your stall and scores will be removed from the rankings. Your shop progress stays saved on this device.</p>
     <p ${bind('leaderboard-leave-status', 'leaderboardOperationStatus')} class="leaderboard-message" role="status" ${issue ? '' : 'hidden'}>${failureText('leave the rankings')}</p>
    </div>`,
    footer: control('leaderboard-confirm-leave', 'LeaderboardLeave', loading ? 'Leaving…' : 'Leave leaderboards', 'primary', '', loading) +
     control('leaderboard-keep', 'Close', 'Stay on the board')
   };
  }

  return { reset, cancel, show, choose, name, enroll, retry, askLeave, leave, statisticsEntry, confirmation,
   nameSaved: () => { named = true; }, cleanName,
   sheet: () => joined ? rankingsView() : joinView() };
 };
})();
