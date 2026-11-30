(() => {
  'use strict';

  const chapters = [
    { name: 'Opening Stall', short: 'Stall', art: '00', goal: 'Stock Phuljhari and reach your first sales target.' },
    { name: 'Lantern Lane', short: 'Lantern', art: '01', goal: 'Move to a bigger market with your first Fame.' },
    { name: 'Festival Bazaar', short: 'Bazaar', art: '03', goal: 'Grow your sales across the bigger bazaar.' },
    { name: 'Royal Avenue', short: 'Royal', art: '06', goal: 'Build your shop’s reputation in the capital.' },
    { name: 'Finale District', short: 'Finale', art: '09', goal: 'Reach this district’s sales target to light the Grand Diwali Finale.' }
  ];
  const products = [
    ['Phuljhari', 'phuljhari'], ['Anar', 'anar'], ['Chakri', 'chakri'], ['Rockets', 'rockets'],
    ['Small crackers', 'small-crackers'], ['Cracker strings', 'cracker-strings'],
    ['Aerial shots', 'aerial-shots'], ['Celebration boxes', 'gift-boxes']
  ];
  const fixtures = {
    opening: {
      chapter: 0, stock: 0, cash: '₹30', sales: '₹0/sec', tap: '₹1',
      title: 'Stock Phuljhari', detail: 'Earn automatically once your first shelf is stocked.',
      action: 'Stock for ₹30'
    },
    stocked: {
      chapter: 0, stock: 1, cash: '₹0', sales: '₹5/sec', tap: '₹1',
      title: 'Earn your move to Lantern Lane', detail: '0% of the sales target for your first prestige.',
      progress: 0, action: 'See the next district'
    },
    bazaar: {
      chapter: 2, stock: 5, cash: '₹1.24M', sales: '₹10.24K/sec', tap: '₹1.32K',
      title: 'Grow sales to reach Royal Avenue', detail: '62% of your current prestige sales target.',
      progress: 62, action: 'View your next milestone'
    },
    finale: {
      chapter: 4, stock: 8, cash: '₹48.7T', sales: '₹2.6B/sec', tap: '₹720M',
      title: 'Reach the finale sales target', detail: '74% of the sales target for the Grand Diwali Finale.',
      progress: 74, action: 'View the finale'
    },
    ready: {
      chapter: 4, stock: 8, cash: '₹63.2T', sales: '₹2.6B/sec', tap: '₹720M',
      title: 'The city is ready', detail: 'Sales target reached. The finale is yours to light.',
      progress: 100, action: 'Go to the finale'
    },
    complete: {
      chapter: 4, stock: 8, cash: '₹63.2T', sales: '₹2.6B/sec', tap: '₹720M',
      title: 'You earned the title Rocket Raja', detail: 'Grand Diwali Finale complete. Keep growing your shop.',
      progress: 100, action: 'View your journey'
    }
  };

  const get = id => document.getElementById(id);
  const board = document.querySelector('.screens');
  const cinema = window.createFinaleCinema(get('intro'));
  const picker = get('preview-stage');
  const announcement = get('preview-announcement');
  const screens = ['intro', 'home', 'journey'];
  const previewStages = ['opening', 'bazaar', 'finale', 'ready'];
  const initial = new URLSearchParams(location.search).get('stage');
  let stage = previewStages.includes(initial) ? initial : 'opening';
  let selectedDistrict = fixtures[stage].chapter;

  function showScreen(destination, moveFocus = true) {
    if (!screens.includes(destination)) destination = 'intro';
    board.dataset.active = destination;
    for (const name of screens) {
      const visible = name === destination;
      get(name).hidden = get(name).inert = !visible;
    }
    if (destination === 'intro') cinema.start();
    else cinema.stop();
    if (moveFocus) {
      const focusTarget = destination === 'intro' ? get('playback') : get(destination + '-title');
      focusTarget.focus({preventScroll: true});
      window.scrollTo(0, 0);
    }
    history.replaceState(null, '', '#' + destination);
  }

  function setAction(button, text) {
    button.firstChild.textContent = text + ' ';
  }

  function makeChapters() {
    chapters.forEach(({name, short, art}, index) => {
      const view = document.createElement('div');
      view.className = 'district-view';
      view.style.backgroundImage = 'url("assets/district-' + art + '.webp")';
      get('journey-views').append(view);
      const row = document.createElement('li');
      const button = document.createElement('button');
      button.type = 'button';
      button.className = 'chapter';
      button.title = name;
      const icon = document.createElement('span');
      icon.className = 'chapter-icon';
      icon.setAttribute('aria-hidden', 'true');
      const text = document.createElement('span');
      text.textContent = short;
      button.append(icon, text);
      button.addEventListener('click', () => {
        selectedDistrict = index;
        renderJourney();
      });
      row.append(button);
      get('chapters').append(row);
    });
  }

  function makeShelves() {
    for (const [name, art] of products) {
      const slot = document.createElement('div');
      slot.className = 'shelf';
      const picture = document.createElement('img');
      picture.src = '../../HTML/Classic/parity/assets/looks/' + art + '-1.png';
      picture.alt = '';
      const label = document.createElement('span');
      label.textContent = name;
      slot.append(picture, label);
      get('shelves').append(slot);
    }
  }

  function render() {
    const fixture = fixtures[stage];
    const finished = stage === 'complete';
    const ready = stage === 'ready';
    picker.value = stage === 'stocked' ? 'opening' : finished ? 'ready' : stage;
    get('cash-balance').textContent = fixture.cash;
    get('sales-rate').textContent = fixture.sales;
    get('tap-rate').textContent = fixture.tap;
    get('objective-chapter').textContent = chapters[fixture.chapter].name + (finished ? ' · Complete' : ' · Next step');
    get('objective-title').textContent = fixture.title;
    get('objective-detail').textContent = fixture.detail;
    const meter = get('objective-meter');
    meter.hidden = fixture.progress === undefined;
    meter.value = fixture.progress ?? 0;
    setAction(get('objective-action'), fixture.action);

    [...get('shelves').children].forEach((shelf, i) => { shelf.dataset.stocked = String(i < fixture.stock); });
    renderJourney();
    get('finale-status').textContent = finished ? 'Rocket Raja title earned' : ready ? 'Ready to light' : 'Final destination';
    get('finale-title').textContent = 'Grand Diwali Finale';
    setAction(get('journey-action'), ready ? 'Light the Grand Diwali Finale' : finished ? 'Keep growing your shop' : 'Back to your stall');
  }

  function renderJourney() {
    const current = fixtures[stage].chapter;
    [...get('journey-views').children].forEach((view, i) => { view.dataset.selected = String(i === selectedDistrict); });
    const status = ['Complete', 'You are here', 'Locked'];
    [...get('chapters').children].forEach((row, i) => {
      const button = row.firstElementChild;
      const state = stage === 'complete' || i < current ? 0 : i === current ? 1 : 2;
      button.dataset.state = ['complete', 'current', 'locked'][state];
      button.setAttribute('aria-label', chapters[i].name + ' · ' + status[state]);
      button.setAttribute('aria-pressed', String(i === selectedDistrict));
      button.firstElementChild.textContent = ['✓', '●', i === chapters.length - 1 ? '✦' : '○'][state];
    });
    const selected = chapters[selectedDistrict];
    const finaleShown = selectedDistrict === chapters.length - 1;
    get('district-status').textContent = finaleShown && stage === 'ready' ? 'Ready to light' :
      stage === 'complete' || selectedDistrict < current ? 'Complete' : selectedDistrict === current ? 'You are here' : 'Locked district';
    get('district-title').textContent = selected.name;
    get('district-goal').textContent = finaleShown && stage === 'complete' ? 'You lit the city’s biggest Diwali show.' :
      finaleShown && stage === 'ready' ? 'Sales target reached. The city is waiting.' : selected.goal;
  }

  document.querySelectorAll('button[data-screen]').forEach(button => {
    button.addEventListener('click', () => showScreen(button.dataset.screen));
  });
  picker.addEventListener('change', () => {
    stage = picker.value;
    selectedDistrict = fixtures[stage].chapter;
    render();
    announcement.textContent = 'Preview updated to ' + chapters[fixtures[stage].chapter].name + '.';
  });
  get('objective-action').addEventListener('click', () => {
    if (stage !== 'opening') { showScreen('journey'); return; }
    stage = 'stocked';
    render();
    announcement.textContent = 'Phuljhari stocked in this preview. Next objective: earn your move to Lantern Lane.';
  });
  get('journey-action').addEventListener('click', () => {
    if (stage !== 'ready') { showScreen('home'); return; }
    stage = 'complete';
    selectedDistrict = chapters.length - 1;
    render();
    announcement.textContent = 'Grand Diwali Finale complete. Rocket Raja title earned in this preview.';
  });
  get('replay').addEventListener('click', () => showScreen('intro'));
  get('finale-preview').addEventListener('click', () => {
    selectedDistrict = chapters.length - 1;
    renderJourney();
  });
  window.addEventListener('hashchange', () => showScreen(location.hash.slice(1), false));

  makeShelves();
  makeChapters();
  render();
  showScreen(location.hash.slice(1), false);
})();
