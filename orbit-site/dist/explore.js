// This script follows orbit.js and uses the gallery's dock order and preview function.
(() => {
  function select(buttons, current) {
    Array.from(buttons).forEach(button => button.setAttribute('aria-pressed', String(button === current)));
  }

  const swatches = document.querySelectorAll('.swatches button');
  const formats = document.querySelectorAll('.formats button');
  let twelveHour = true;
  function renderClock() {
    $('#sample-time').textContent = new Date().toLocaleTimeString(twelveHour ? 'en-US' : 'en-GB',
      {hour: twelveHour ? 'numeric' : '2-digit', minute: '2-digit'});
  }
  swatches.forEach(button => {
    button.onclick = () => {
      select(swatches, button);
      $('#customize').style.setProperty('--accent', button.style.getPropertyValue('--paint'));
      $('.colour-name').textContent = button.getAttribute('aria-label');
    };
  });
  formats.forEach((button, index) => {
    button.onclick = () => {
      select(formats, button);
      twelveHour = index === 0;
      renderClock();
    };
  });
  renderClock();
  setInterval(renderClock, 5000);

  // Keep the deadline separate from the display interval so background tabs stay in sync.
  const presets = document.querySelectorAll('.presets button');
  const start = $('#start-timer');
  const reset = $('#reset-timer');
  let duration = 25 * 60000;
  let remaining = duration;
  let deadline = null;
  let interval;

  function renderTimer() {
    const seconds = Math.ceil(remaining / 1000);
    const pad = n => String(n).padStart(2, '0');
    $('#remaining').textContent = pad(Math.floor(seconds / 60)) + ':' + pad(seconds % 60);
    $('.progress-ring').style.strokeDashoffset = 1 - remaining / duration;
  }
  function setPhase(phase, label, active) {
    $('#phase').textContent = phase;
    start.textContent = label;
    reset.disabled = phase === 'Ready';
    presets.forEach(button => button.disabled = active);
    renderTimer();
  }
  function stop() {
    clearInterval(interval);
    deadline = null;
  }
  function tick() {
    if (deadline === null) return;
    remaining = Math.max(0, Math.min(duration, deadline - Date.now()));
    if (remaining === 0) {
      stop();
      setPhase('Time’s up', 'Start again', false);
    } else {
      renderTimer();
    }
  }
  reset.onclick = () => {
    stop();
    remaining = duration;
    setPhase('Ready', 'Start timer', false);
  };
  presets.forEach(button => {
    button.onclick = () => {
      select(presets, button);
      duration = Number(button.dataset.minutes) * 60000;
      reset.onclick();
    };
  });
  start.onclick = () => {
    if (deadline !== null) {
      tick();
      if (!remaining) return;
      stop();
      setPhase('Paused', 'Resume', true);
    } else {
      if (!remaining) remaining = duration;
      deadline = Date.now() + remaining;
      interval = setInterval(tick, 250);
      setPhase('Focusing', 'Pause', true);
    }
  };
  document.addEventListener('visibilitychange', tick);

  // Browsers reserve Ctrl + number for switching tabs. Only activate on keycap clicks.
  const deck = $('.key-deck');
  let chosen = 3;
  function chooseTool(index) {
    chosen = index;
    select(deck.children, deck.children[index]);
    $('#key-combo').textContent = 'Ctrl + ' + (index + 1);
    $('#key-name').textContent = pages[index][2];
    $('#key-desc').textContent = pages[index][3];
  }
  pages.slice(0, 9).forEach(([name], index) => {
    const key = document.createElement('button');
    key.setAttribute('aria-label', 'Ctrl + ' + (index + 1) + ', ' + name);
    const number = document.createElement('span');
    number.textContent = index + 1;
    key.append(number, name);
    key.onclick = () => chooseTool(index);
    deck.append(key);
  });
  chooseTool(chosen);
  $('#key-preview').onclick = () => selectPage(chosen);
})();
