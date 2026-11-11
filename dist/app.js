/* LITTLE MENACE — events, animation, and the interface.
 * Follow the numbered sections to see how the pieces fit together.
 * No library, account, network request, or build step is required to play.
 */
(() => {
  'use strict';
  const $ = (selector) => document.querySelector(selector);
  const $$ = (selector) => [...document.querySelectorAll(selector)];
  const rules = window.BuddyRules;

  // 1. STATE: the small set of facts our buddy remembers.
  const state = {
    character: 'cat', name: 'Miso', customImage: null,
    mischief: 65, quiet: false, sound: false, paused: false,
    mode: 'cozy', idleSeconds: 0, remaining: 0,
    tapCount: 0, elapsed: 0, nextAction: rules.IDLE_SECONDS,
    lastPrank: null, demoPrank: 0,
  };
  const defaultNames = { cat: 'Miso', vampire: 'Edward', ghost: 'Boo' };
  const modeNames = {
    cozy: 'Feeling cozy', quiet: 'Quiet company', bored: 'Wants your attention',
    mischief: 'Up to something', reacting: 'Feeling dramatic', away: 'Taking a little break',
  };
  const documents = {
    notes: { title: "Let's make something.", description: 'One good idea. A little focus. Absolutely no distractions.', text: 'Finish my project.\nDrink some water.\nKeep an eye on that cat.' },
    research: { title: 'A very serious investigation.', description: 'Research question: how much chaos is too much chaos?', text: 'Observe the buddy.\nTry different combinations.\nWrite down how it feels.' },
    draft: { title: 'The beginning of a good idea.', description: 'Every project starts somewhere. This one starts with a tiny menace.', text: 'My interaction concept:\nA companion that needs attention.\nFeeling: affection, annoyance, relief.' },
  };
  const initialNotes = Object.fromEntries(Object.entries(documents).map(([key, value]) => [key, value.text]));
  let currentDocument = 'notes';
  let audioContext = null;
  let activeOscillators = [];
  let currentSource = 'logic.js';
  let uploadVersion = 0;
  const events = [];

  // 2. CHARACTER ART: original SVG drawings, so they stay crisp at any size.
  // Replace one of these SVG strings with your own drawing to add a character.
  function characterArt(character) {
    const start = '<svg viewBox="0 0 140 150" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">';
    const face = '<g fill="#342541"><ellipse cx="54" cy="72" rx="3.2" ry="5"/><ellipse cx="84" cy="72" rx="3.2" ry="5"/></g>';
    if (character === 'vampire') return start + '<path d="M39 94 17 136 70 125 122 136 99 94Z" fill="#604c75" stroke="#342541" stroke-width="3" stroke-linejoin="round"/><path d="M51 94 46 133H94L87 94" fill="#e5dce9" stroke="#342541" stroke-width="3"/><path d="m56 95 14 16 13-16" fill="#f5bd9c" stroke="#342541" stroke-width="2"/><path d="M34 58C29 28 52 18 75 20c29 0 35 24 31 47l-8 29H42Z" fill="#5c413c" stroke="#342541" stroke-width="3"/><path d="M39 56 58 49 70 58 87 44 101 55v26c0 23-15 31-31 31S39 101 39 80Z" fill="#eee3d3" stroke="#342541" stroke-width="3"/>' + face + '<path d="M59 87q11 9 22-1" fill="none" stroke="#342541" stroke-width="2.5" stroke-linecap="round"/><path d="m62 88 3 7 3-6m8-1 2 7 3-9" fill="#fff" stroke="#342541" stroke-width="1"/><path d="m20 42 3-8 3 8 8 3-8 3-3 8-3-8-8-3Zm91 35 2-7 2 7 7 2-7 2-2 7-2-7-7-2Z" fill="#f6d67d" stroke="#a48049" stroke-width="1"/><path d="M48 133v7m45-7v7" stroke="#342541" stroke-width="5" stroke-linecap="round"/></svg>';
    if (character === 'ghost') return start + '<path d="M27 76c0-34 15-51 43-51s44 20 44 51v51l-15-9-14 11-15-10-14 11-15-11-14 9Z" fill="#f9f4e9" stroke="#342541" stroke-width="3" stroke-linejoin="round"/>' + face + '<ellipse cx="70" cy="91" rx="7" ry="9" fill="#342541"/><ellipse cx="40" cy="84" rx="7" ry="4" fill="#f2ac8c"/><ellipse cx="99" cy="84" rx="7" ry="4" fill="#f2ac8c"/><path d="m29 91-13 8m98-8 11-8" stroke="#342541" stroke-width="3" stroke-linecap="round"/><path d="m119 33 2-6 2 6 6 2-6 2-2 6-2-6-6-2Z" fill="#ad9bc8"/></svg>';
    return start + '<path d="M101 113c33 4 33-27 18-29-15-2-14 15-7 15" fill="none" stroke="#342541" stroke-width="16" stroke-linecap="round"/><path d="M101 113c33 4 33-27 18-29-15-2-14 15-7 15" fill="none" stroke="#a99ac7" stroke-width="10" stroke-linecap="round"/><path d="M44 87c-11 14-14 31-7 44h62c7-14 2-32-9-44" fill="#a99ac7" stroke="#342541" stroke-width="3"/><path d="M36 55 32 22 58 37c8-3 17-3 24 0l25-15-5 35c8 27-6 47-33 47S27 82 36 55Z" fill="#b5a8d2" stroke="#342541" stroke-width="3" stroke-linejoin="round"/><path d="m39 34 3 18 10-10m35 0 12-10-3 19" fill="#ecc6cc"/>' + face + '<path d="m65 81 5 4 5-4Z" fill="#342541"/><path d="M70 85c-1 7-10 7-11 2m11-2c1 7 10 7 11 2" fill="none" stroke="#342541" stroke-width="2" stroke-linecap="round"/><path d="m46 83-20-3m19 9-17 4m64-10 21-3m-21 9 18 4" stroke="#342541" stroke-width="1.5" stroke-linecap="round"/><ellipse cx="69" cy="118" rx="15" ry="14" fill="#d9cee8"/><path d="M46 119v13m14-12v12m19-12v12m14-13v13" stroke="#342541" stroke-width="2.5" stroke-linecap="round"/><path d="M41 133h22m13 0h22" stroke="#342541" stroke-width="4" stroke-linecap="round"/></svg>';
  }

  function renderCharacter() {
    const art = $('#buddy-art');
    if (state.customImage) {
      const image = new Image();
      image.src = state.customImage;
      image.alt = '';
      art.replaceChildren(image);
    } else art.innerHTML = characterArt(state.character);
    $('#buddy').setAttribute('aria-label', `Tap ${state.name} to make them react and take a break`);
    $$('.character-choice').forEach((button) => {
      const selected = !state.customImage && button.dataset.character === state.character;
      button.classList.toggle('selected', selected);
      button.setAttribute('aria-pressed', String(selected));
    });
  }

  // 3. FEEDBACK: make the state understandable through words and movement.
  function say(text) {
    $('#speech').textContent = text;
    $('#announcement').textContent = text;
  }

  function record(text) {
    events.unshift({ time: Math.floor(state.elapsed), text });
    events.length = Math.min(events.length, 12);
    $('#event-log').replaceChildren(...events.map((event) => {
      const li = document.createElement('li');
      const time = document.createElement('time');
      time.textContent = `DEMO ${Math.floor(event.time / 60)}:${String(event.time % 60).padStart(2, '0')}`;
      li.append(time, document.createTextNode(event.text));
      return li;
    }));
  }

  function updateStatus() {
    $('#state-label').textContent = state.paused ? 'Taking a pause' : modeNames[state.mode];
    $('#state-dot').style.background = state.paused ? '#a69cae' : ({ mischief: '#d78b60', reacting: '#ad6e9c', away: '#a69cae' }[state.mode] || '#819462');
    $('#map-mischief').textContent = `${state.mischief}%`;
    $('#map-quiet').textContent = state.quiet ? 'on' : 'off';
    $('#map-sound').textContent = state.sound ? (state.quiet ? 'muted' : 'on') : 'off';
    $('#map-idle').textContent = `${Math.floor(state.idleSeconds)}s`;
    $$('.map-node').forEach((node) => node.classList.toggle('current', node.dataset.state === state.mode));
    $('#buddy-wrap').classList.toggle('quiet', state.mode === 'quiet');
    $('#buddy-wrap').classList.toggle('reacting', state.mode === 'reacting');
    $('#buddy-wrap').hidden = state.mode === 'away';
    $('#away-card').hidden = state.mode !== 'away';
    $('#try-prank').disabled = state.paused;
    $('#buddy').disabled = state.paused;
    $('#recall').disabled = state.paused;
    const messages = {
      cozy: `${state.name} is getting comfortable. Leave them alone for ${rules.IDLE_SECONDS} seconds to see what happens.`,
      quiet: 'Quiet mode is on, so the buddy settles down. This overrides the mischief slider and mutes sound.',
      bored: `${rules.IDLE_SECONDS}+ seconds without a tap + mischief below ${rules.CHAOS_THRESHOLD}% = a gentle request for attention.`,
      mischief: `${rules.IDLE_SECONDS}+ seconds without a tap + mischief at least ${rules.CHAOS_THRESHOLD}% + quiet off = a prank.`,
      reacting: state.tapCount >= 3 ? 'Three quick taps = deeply offended. A break follows this reaction.' : 'A tap = a startled reaction, followed by a short break. Try three quick taps for extra drama.',
      away: 'The buddy is on a random 5–10 second break. Quiet mode decides how it returns.',
    };
    $('#rule-text').textContent = state.paused ? 'Paused. Timers, movement, and sounds wait until you resume.' : messages[state.mode];
  }

  function setMode(mode, reason) {
    if (state.mode !== mode) {
      state.mode = mode;
      if (reason) record(reason);
    }
    updateStatus();
  }

  function moveBuddy(x, y, fast = false) {
    // Percentage positions are bounded so the speech bubble stays in the stage.
    const wrap = $('#buddy-wrap');
    const stage = $('#stage');
    const stageWidth = stage.clientWidth || 650;
    const stageHeight = stage.clientHeight || 425;
    const bubbleWidth = stageWidth < 420 ? 146 : 177;
    const buddyWidth = wrap.offsetWidth || 112;
    const minX = Math.max(10, (bubbleWidth - buddyWidth) / 2 + 10);
    const maxX = stageWidth - buddyWidth - minX;
    const left = Math.max(minX, Math.min(maxX, stageWidth * x / 100));
    const top = Math.max(155, Math.min(stageHeight - 140, stageHeight * y / 100));
    wrap.classList.toggle('dashing', fast);
    wrap.style.left = `${left}px`;
    wrap.style.top = `${top}px`;
  }

  function clearPrank() {
    $('#prank-card').hidden = true;
    $('#buddy-wrap').classList.remove('dashing', 'offended');
    $('.work-window').style.transform = '';
    stopSound();
  }

  function applyInputs(force = false) {
    if (state.paused) { updateStatus(); return; }
    const mode = rules.chooseMode(state);
    const changed = mode !== state.mode;
    if (changed || force) {
      if (mode === 'quiet') {
        clearPrank();
        setMode('quiet', 'Quiet mode wins: settle down and mute sound.');
        say(state.character === 'vampire' ? 'I can brood quietly. Watch me.' : 'Okay. Quiet company it is.');
        moveBuddy(69, 65);
      } else if (mode === 'cozy') {
        setMode('cozy', 'Not idle yet: stay cozy.');
        say(`I'm ${state.name}. Your productivity is in excellent ${state.character === 'cat' ? 'paws' : 'hands'}.`);
      } else if (mode === 'bored') {
        clearPrank();
        setMode('bored', 'Idle + low mischief: ask gently for attention.');
        say(state.character === 'ghost' ? 'Boo. A very supportive boo.' : 'Just checking. Are we hanging out?');
        moveBuddy(55, 62);
      } else if (mode === 'mischief') {
        setMode('mischief', 'Idle + high mischief + quiet off: cause a little trouble.');
        doPrank();
        state.nextAction = state.idleSeconds + 9 + Math.random() * 5;
      }
    }
    updateStatus();
  }

  // 4. PRANKS: actions affect only the pretend desktop in this webpage.
  function doPrank(forcedKind) {
    if (state.paused || state.quiet || state.mode === 'away' || state.mode === 'reacting') return;
    clearPrank();
    const options = ['dash', 'meme', 'tab'].filter((kind) => kind !== state.lastPrank);
    const kind = forcedKind || options[Math.floor(Math.random() * options.length)];
    state.lastPrank = kind;
    if (kind === 'dash') {
      moveBuddy(Math.random() > .5 ? 12 : 68, 61, true);
      $('.work-window').style.transform = 'rotate(-3deg) translateY(5px)';
      say(state.character === 'vampire' ? 'Hold on tight, productivity.' : 'IMPORTANT BUSINESS. Coming through!');
      record('Prank: a sprint across the desktop and a crooked window.');
    } else if (kind === 'meme') {
      $('#meme-art').innerHTML = characterArt(state.character);
      const captions = [
        ['I WAS HELPING.', 'The help was not requested.'],
        ['ONE MORE BREAK.', 'Said the professional distraction.'],
        ['VERY BUSY. MUCH WORK.', 'Zero evidence has been found.'],
      ];
      const caption = captions[Math.floor(Math.random() * captions.length)];
      $('#meme-heading').textContent = caption[0];
      $('#meme-caption').textContent = caption[1];
      $('#prank-card').hidden = false;
      say('A carefully curated interruption. For you.');
      record('Prank: an original meme covers the pretend document.');
      moveBuddy(67, 65);
    } else {
      const visible = $$('.fake-tab').filter((tab) => !tab.hidden);
      if (visible.length > 1) {
        const stolen = visible.find((tab) => tab.dataset.worktab !== currentDocument) || visible[0];
        stolen.hidden = true;
        $('#restore-tabs').hidden = false;
        say(`I borrowed “${stolen.textContent.trim()}”. You're welcome.`);
        record('Prank: hid one pretend tab. Restore tabs brings it back.');
      } else {
        restoreTabs(false);
        say('Fine. Here are your tabs. I am very generous.');
        record('Peace offering: returned all the pretend tabs.');
      }
      moveBuddy(36, 57, true);
    }
    playSound();
  }

  function restoreTabs(log = true) {
    $$('.fake-tab').forEach((tab) => { tab.hidden = false; });
    $('#restore-tabs').hidden = true;
    if (log) record('User restored all pretend tabs.');
  }

  function selectDocument(key) {
    documents[currentDocument].text = $('#work-note').value;
    currentDocument = key;
    const doc = documents[key];
    $('#document-title').textContent = doc.title;
    $('#document-description').textContent = doc.description;
    $('#work-note').value = doc.text;
    $$('.fake-tab').forEach((button) => {
      const selected = button.dataset.worktab === key;
      button.classList.toggle('selected', selected);
      button.setAttribute('aria-selected', String(selected));
    });
    $('#work-content').setAttribute('aria-labelledby', `tab-${key}`);
    updateWordCount();
  }

  function updateWordCount() {
    const words = $('#work-note').value.trim().split(/\s+/).filter(Boolean).length;
    $('#word-count').textContent = `${words} word${words === 1 ? '' : 's'}`;
  }

  // 5. TAP → REACTION → BREAK → RETURN. A single timer handles each phase.
  function tapBuddy() {
    if (state.paused || state.mode === 'away') return;
    if (state.mode !== 'reacting') {
      clearPrank();
      state.tapCount = 0;
      state.remaining = 1; // One second to allow a quick triple tap.
      setMode('reacting', 'User tapped the buddy: start a reaction.');
    }
    state.tapCount += 1;
    state.idleSeconds = 0;
    if (state.tapCount >= 3) {
      $('#buddy-wrap').classList.add('offended');
      say('THREE TAPS? I shall remember this betrayal.');
      if (state.tapCount === 3) record('Three quick taps: extra drama before leaving.');
    } else say(state.character === 'vampire' ? 'You startled a vampire. Impressive.' : 'Boop?! I require a moment to recover.');
    updateStatus();
  }

  function startBreak() {
    clearPrank();
    state.remaining = rules.randomBreak();
    setMode('away', `Dramatic exit. Return scheduled in ${state.remaining} seconds.`);
    $('#announcement').textContent = `${state.name} is taking a little break.`;
    updateCountdown();
  }

  function updateCountdown() {
    $('#away-countdown').textContent = state.paused ? 'The return timer is paused.' : `Back in about ${Math.max(1, Math.ceil(state.remaining))} seconds. Probably.`;
  }

  function returnBuddy(early = false) {
    state.idleSeconds = 0;
    state.nextAction = rules.IDLE_SECONDS;
    state.remaining = 0;
    state.tapCount = 0;
    setMode(state.quiet ? 'quiet' : 'cozy', early ? 'User called the buddy back early.' : 'Break ended: return according to quiet mode.');
    moveBuddy(68, 65);
    say(state.quiet ? 'I missed you. Quietly.' : 'Miss me? Of course you did.');
  }

  // 6. SOUND: a short, low-volume synth tune, enabled by a user gesture.
  async function enableSound() {
    if (!audioContext) {
      const Audio = window.AudioContext || window.webkitAudioContext;
      if (!Audio) return false;
      audioContext = new Audio();
    }
    if (audioContext.state === 'suspended') await audioContext.resume();
    return audioContext.state === 'running';
  }

  function stopSound() {
    activeOscillators.forEach((oscillator) => { try { oscillator.stop(); } catch (_) { /* Already ended. */ } });
    activeOscillators = [];
  }

  function playSound() {
    if (!rules.canPlaySound(state) || !audioContext || audioContext.state !== 'running') return;
    stopSound();
    [392, 523.25, 659.25, 440].forEach((frequency, index) => {
      const oscillator = audioContext.createOscillator();
      const gain = audioContext.createGain();
      const start = audioContext.currentTime + index * .14;
      oscillator.type = 'sine';
      oscillator.frequency.value = frequency;
      gain.gain.setValueAtTime(0, start);
      gain.gain.linearRampToValueAtTime(.045, start + .025);
      gain.gain.exponentialRampToValueAtTime(.001, start + .13);
      oscillator.connect(gain);
      gain.connect(audioContext.destination);
      oscillator.start(start);
      oscillator.stop(start + .14);
      activeOscillators.push(oscillator);
      oscillator.onended = () => {
        oscillator.disconnect(); gain.disconnect();
        activeOscillators = activeOscillators.filter((active) => active !== oscillator);
      };
    });
  }

  // 7. CONTROLS: listen for events, update the state, then evaluate the rules.
  $$('.character-choice').forEach((button) => button.addEventListener('click', () => {
    uploadVersion += 1;
    state.character = button.dataset.character;
    state.name = defaultNames[state.character];
    state.customImage = null;
    $('#buddy-name').value = state.name;
    $('#image-upload').value = '';
    $('#upload-label-text').textContent = 'Or use your own character';
    $('#upload-message').textContent = 'PNG, JPG, WebP or GIF · up to 3 MB';
    clearPrank();
    renderCharacter();
    record(`Character changed to ${state.character}.`);
    say(`I'm ${state.name}. Yes, the drama is included.`);
  }));

  $('#buddy-name').addEventListener('input', (event) => {
    state.name = event.target.value.trim() || defaultNames[state.character];
    renderCharacter();
    if (state.mode === 'cozy') say(`I'm ${state.name}. Pleased to interrupt you.`);
    updateStatus();
  });

  $('#image-upload').addEventListener('change', async (event) => {
    const file = event.target.files[0];
    if (!file) return;
    const version = ++uploadVersion;
    if (!['image/png', 'image/jpeg', 'image/webp', 'image/gif'].includes(file.type) || file.size > 3 * 1024 * 1024) {
      $('#upload-message').textContent = 'Choose a PNG, JPG, WebP or GIF smaller than 3 MB.';
      return;
    }
    try {
      const data = await new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.onerror = reject;
        reader.readAsDataURL(file);
      });
      const image = new Image();
      image.src = data;
      await image.decode();
      if (version !== uploadVersion) return;
      state.customImage = data;
      $('#upload-label-text').textContent = 'Change your character image';
      $('#upload-message').textContent = 'Your character is ready. Image stays in this browser visit.';
      renderCharacter();
      say('New look. Same questionable intentions.');
      record('Custom artwork loaded for this visit.');
    } catch (_) {
      $('#upload-message').textContent = 'That image could not be opened. Try another picture.';
    }
  });

  $('#mischief').addEventListener('input', (event) => {
    state.mischief = Number(event.target.value);
    $('#mischief-value').textContent = `${state.mischief}%`;
    applyInputs();
  });

  $('#quiet').addEventListener('change', (event) => {
    state.quiet = event.target.checked;
    if (state.quiet) clearPrank();
    record(state.quiet ? 'Quiet mode switched on.' : 'Quiet mode switched off.');
    applyInputs(true);
  });

  $('#sound').addEventListener('change', async (event) => {
    state.sound = event.target.checked;
    if (state.sound) {
      try {
        const enabled = await enableSound();
        if (!enabled) throw new Error('Audio unavailable');
        if (state.sound) record('Sound enabled: future pranks can play a tiny tune.');
      } catch (_) {
        state.sound = false;
        $('#sound').checked = false;
        record('Audio could not start in this browser. The visual demo still works.');
      }
    } else { stopSound(); record('Sound switched off.'); }
    updateStatus();
  });

  $('#pause').addEventListener('click', () => {
    state.paused = !state.paused;
    $('#pause').textContent = state.paused ? '▷ Resume' : 'Ⅱ Pause';
    $('#pause').setAttribute('aria-pressed', String(state.paused));
    $('#stage').classList.toggle('is-paused', state.paused);
    if (state.paused) stopSound();
    else applyInputs();
    record(state.paused ? 'Demo paused. Timers stop here.' : 'Demo resumed.');
    updateCountdown();
    updateStatus();
  });

  $('#buddy').addEventListener('click', tapBuddy);
  $('#recall').addEventListener('click', () => { if (!state.paused) returnBuddy(true); });
  $('#dismiss-prank').addEventListener('click', () => { $('#prank-card').hidden = true; record('User dismissed the meme.'); });
  $('#restore-tabs').addEventListener('click', () => restoreTabs());
  $('#work-note').addEventListener('input', updateWordCount);
  $$('.fake-tab').forEach((button) => button.addEventListener('click', () => selectDocument(button.dataset.worktab)));

  $('#try-prank').addEventListener('click', () => {
    if (state.paused) return;
    if (state.mode === 'away' || state.mode === 'reacting') returnBuddy(true);
    state.idleSeconds = rules.IDLE_SECONDS;
    record('Try a prank: simulate eight seconds without attention.');
    const mode = rules.chooseMode(state);
    if (mode === 'mischief') {
      setMode('mischief', 'High mischief + quiet off: preview a prank.');
      // Cycle for this button so a presenter can demonstrate all three pranks.
      doPrank(['dash', 'meme', 'tab'][state.demoPrank++ % 3]);
      state.nextAction = state.idleSeconds + 12;
    } else applyInputs(true);
  });

  $('#reset').addEventListener('click', () => {
    clearPrank();
    uploadVersion += 1;
    Object.assign(state, {
      character: 'cat', name: 'Miso', customImage: null, mischief: 65,
      quiet: false, sound: false, paused: false, mode: 'cozy', idleSeconds: 0,
      remaining: 0, tapCount: 0, elapsed: 0, nextAction: rules.IDLE_SECONDS,
      lastPrank: null, demoPrank: 0,
    });
    $('#buddy-name').value = 'Miso'; $('#mischief').value = 65; $('#mischief-value').textContent = '65%';
    $('#quiet').checked = false; $('#sound').checked = false; $('#image-upload').value = '';
    $('#upload-label-text').textContent = 'Or use your own character';
    $('#upload-message').textContent = 'PNG, JPG, WebP or GIF · up to 3 MB';
    $('#pause').textContent = 'Ⅱ Pause'; $('#pause').setAttribute('aria-pressed', 'false');
    $('#stage').classList.remove('is-paused');
    restoreTabs(false);
    // Preserve anything the user typed into the pretend documents.
    events.length = 0;
    renderCharacter();
    moveBuddy(68, 65);
    record('Fresh start: cat, 65% mischief, quiet off, sound off. Your notes stay.');
    applyInputs(true);
  });

  // 8. NAVIGATION + LEARNING TOOLS.
  function showView(view, updateHash = true) {
    if (!['playground', 'map', 'build'].includes(view)) view = 'playground';
    $$('.view').forEach((section) => { section.hidden = section.id !== `${view}-view`; });
    $$('.nav-link').forEach((button) => {
      button.classList.toggle('active', button.dataset.view === view);
      if (button.dataset.view === view) button.setAttribute('aria-current', 'page');
      else button.removeAttribute('aria-current');
    });
    if (updateHash) history.replaceState(null, '', `#${view}`);
    window.scrollTo(0, 0);
    if (view === 'playground') moveBuddy(68, 65);
  }

  $$('[data-view]').forEach((button) => button.addEventListener('click', () => showView(button.dataset.view)));
  $('.brand').addEventListener('click', (event) => { event.preventDefault(); showView('playground'); });
  window.addEventListener('hashchange', () => showView(location.hash.slice(1), false));

  function showSource(filename) {
    currentSource = filename;
    $('#source-code').textContent = window.BUDDY_SOURCE?.[filename] || 'Open this file in your downloaded project to read and edit the code.';
    $$('[data-source]').forEach((button) => {
      const selected = button.dataset.source === filename;
      button.classList.toggle('selected', selected);
      button.setAttribute('aria-selected', String(selected));
    });
    $('.code-view').scrollTop = 0;
    $('.code-view').scrollLeft = 0;
  }

  $$('[data-source]').forEach((button) => button.addEventListener('click', () => showSource(button.dataset.source)));
  $('#download-code').addEventListener('click', () => {
    const content = window.BUDDY_SOURCE?.[currentSource];
    if (!content) return;
    const url = URL.createObjectURL(new Blob([content], { type: 'text/plain;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url; link.download = currentSource;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  });

  // 9. CLOCK: one loop, no overlapping prank or return timers.
  let previousTime = performance.now();
  setInterval(() => {
    const now = performance.now();
    const delta = Math.min((now - previousTime) / 1000, .3);
    previousTime = now;
    if (state.paused || document.hidden) return;
    state.elapsed += delta;
    if (state.mode === 'reacting' || state.mode === 'away') {
      state.remaining -= delta;
      if (state.mode === 'away') updateCountdown();
      if (state.remaining <= 0) {
        if (state.mode === 'reacting') startBreak();
        else returnBuddy();
      }
    } else {
      state.idleSeconds += delta;
      applyInputs();
      if (state.mode === 'mischief' && state.idleSeconds >= state.nextAction) {
        doPrank();
        state.nextAction = state.idleSeconds + 9 + Math.random() * 5;
      }
    }
    $('#map-idle').textContent = `${Math.floor(state.idleSeconds)}s`;
  }, 100);

  document.addEventListener('visibilitychange', () => {
    previousTime = performance.now();
    if (document.hidden) stopSound();
  });
  window.addEventListener('resize', () => { if (!$('#playground-view').hidden) moveBuddy(68, 65); });

  // 10. INITIAL VIEW.
  // A downloaded project already contains these files, so it needs no ZIP link.
  if (location.protocol === 'file:') $('a[download]').hidden = true;
  $$('[data-icon]').forEach((element) => { element.innerHTML = characterArt(element.dataset.icon); });
  $('#work-note').value = initialNotes.notes;
  renderCharacter();
  showSource('logic.js');
  showView(location.hash.slice(1) || 'playground', false);
  updateWordCount();
  record('Buddy appeared: 65% mischief, quiet off, sound off.');
  applyInputs(true);
})();
