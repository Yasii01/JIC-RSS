






(function () {
  var STUDENT = /^[0-9]{9}@jic\.edu\.sa$/i;

  function wrapOf(el) { return el.closest('.field') ? el.closest('.field').parentNode : el.parentNode; }
  function anchorOf(el) { return el.closest('.field') || el; }

  function setOk(el, ok, withClass) {
    var wrap = wrapOf(el), msg = wrap.querySelector(':scope > p.ok[data-rs-live]'), hint = wrap.querySelector(':scope > p.hint');
    if (withClass) el.classList.toggle('is-ok', ok);
    if (hint) hint.style.display = ok ? 'none' : '';
    if (ok && !msg) {
      msg = document.createElement('p');
      msg.className = 'ok';
      msg.setAttribute('data-rs-live', '');
      msg.innerHTML = '<i class="bi bi-check-circle-fill"></i> ';
      msg.appendChild(document.createTextNode(el.getAttribute('data-rs-ok')));
      anchorOf(el).insertAdjacentElement('afterend', msg);
    } else if (!ok && msg) {
      msg.remove();
    }
  }

  function check(el) {
    var v = el.value.trim();
    switch (el.getAttribute('data-rs-check')) {
      case 'college-email':
      case 'login-email':
        setOk(el, STUDENT.test(v), true);
        break;
      case 'filled':   
        var min = +(el.getAttribute('minlength') || 1);
        el.classList.toggle('is-ok', v.length >= min);
        break;
      case 'match':
        var other = el.form && el.form.elements[el.getAttribute('data-rs-match')];
        setOk(el, v !== '' && other && v === other.value, false);
        break;
    }
  }

  document.addEventListener('input', function (e) {
    var el = e.target;
    if (!el.getAttribute) return;

    var id = el.getAttribute('data-rs-count');
    if (id) {
      var hint = document.getElementById(id);
      if (hint) {
        var note = hint.getAttribute('data-note');
        hint.textContent = el.value.length + ' / ' + hint.getAttribute('data-max') + ' characters' + (note ? ' · ' + note : '');
      }
    }

    if (el.classList.contains('is-bad')) {
      el.classList.remove('is-bad');
      var err = wrapOf(el).querySelector(':scope > .err');
      if (err) err.remove();
    }

    if (el.hasAttribute('data-rs-check')) check(el);
    if (el.form) {   
      el.form.querySelectorAll('[data-rs-match="' + el.name + '"]').forEach(check);
    }
  });

  
  
  document.addEventListener('click', function (e) {
    var open = e.target.closest('[data-rs-open]');
    if (open) {
      e.preventDefault();
      var m = document.getElementById(open.getAttribute('data-rs-open'));
      if (m) {
        m.hidden = false;
        var f = m.querySelector('textarea, input:not([type=hidden]):not([type=checkbox])');
        
        var src = m.getAttribute('data-rs-prefill') && document.getElementById(m.getAttribute('data-rs-prefill'));
        if (src && f && !f.value) { f.value = src.value; f.dispatchEvent(new Event('input', { bubbles: true })); }
        if (f) f.focus();
      }
      return;
    }
    if (e.target.closest('[data-rs-close]') || e.target.classList.contains('backdrop')) {
      var box = e.target.closest('.rs-modal');
      if (box) { e.preventDefault(); box.hidden = true; }
    }
  });
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') document.querySelectorAll('.rs-modal:not([hidden])').forEach(function (m) { m.hidden = true; });
  });

  
  
  var MAX = 5 * 1024 * 1024, OK_EXT = /\.(pdf|jpe?g|png)$/i;
  function size(b) { return b >= 1048576 ? (b / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(b / 1024)) + ' KB'; }
  function esc(s) { var d = document.createElement('div'); d.textContent = s; return d.innerHTML; }
  function renderFiles(input) {
    var list = document.getElementById(input.getAttribute('data-rs-files'));
    if (!list) return;
    list.innerHTML = '';
    Array.prototype.forEach.call(input.files, function (f, i) {
      var ext = (f.name.split('.').pop() || '').toUpperCase(), good = OK_EXT.test(f.name) && f.size <= MAX;
      var row = document.createElement('div');
      row.className = 'file';
      row.innerHTML = '<span class="file-ic"><i class="bi ' + (/^PDF$/.test(ext) ? 'bi-file-earmark-pdf-fill' : 'bi-file-earmark-image-fill') + '"></i></span>'
        + '<div style="flex:1"><p style="margin:0;font-size:14px;font-weight:700">' + esc(f.name) + '</p>'
        + '<p style="margin:0;font-size:12.5px;color:var(--slate-400)">' + ext + ' · ' + size(f.size) + ' · ready to upload</p>'
        + (good ? '' : '<p class="err" style="margin:4px 0 0"><i class="bi bi-exclamation-circle-fill"></i> '
            + (OK_EXT.test(f.name) ? 'Larger than 5 MB — choose a smaller file' : 'Only PDF, JPG or PNG files') + '</p>')
        + '</div>'
        + (good ? '<i class="bi bi-check-circle-fill" style="color:var(--green);font-size:18px"></i>'
                : '<i class="bi bi-exclamation-circle-fill" style="color:var(--danger);font-size:18px"></i>')
        + '<button type="button" data-rs-remove="' + i + '" aria-label="Remove ' + esc(f.name) + '" style="background:none;border:0;padding:0">'
        + '<i class="bi bi-trash3" style="color:var(--slate-400);font-size:16px"></i></button>';
      list.appendChild(row);
    });
  }
  document.addEventListener('change', function (e) {
    if (e.target.matches && e.target.matches('input[type=file][data-rs-files]')) renderFiles(e.target);
    var keep = e.target.closest && e.target.closest('[data-rs-keep]');
    if (keep) keep.closest('.file').style.display = e.target.checked ? 'none' : '';   
  });
  document.addEventListener('click', function (e) {
    var rm = e.target.closest('[data-rs-remove]');
    if (!rm) return;
    var input = rm.closest('form').querySelector('input[type=file][data-rs-files]');
    var dt = new DataTransfer(), skip = +rm.getAttribute('data-rs-remove');
    Array.prototype.forEach.call(input.files, function (f, i) { if (i !== skip) dt.items.add(f); });
    input.files = dt.files;
    renderFiles(input);
  });
  
  document.addEventListener('dragover', function (e) { if (e.target.closest('.drop')) e.preventDefault(); });
  document.addEventListener('drop', function (e) {
    var zone = e.target.closest('.drop');
    if (!zone) return;
    e.preventDefault();
    var input = zone.querySelector('input[type=file]'), dt = new DataTransfer();
    Array.prototype.forEach.call(input.files, function (f) { dt.items.add(f); });
    Array.prototype.forEach.call(e.dataTransfer.files, function (f) { dt.items.add(f); });
    input.files = dt.files;
    renderFiles(input);
  });

  
  function syncSections(course) {
    var sel = document.querySelector('select[data-rs-sections]');
    if (!sel) return;
    Array.prototype.forEach.call(sel.options, function (o) {
      if (!o.hasAttribute('data-course')) return;
      var show = o.getAttribute('data-course') === course.value;
      o.hidden = !show;
      if (!show && o.selected) sel.value = '';
    });
  }
  document.addEventListener('change', function (e) {
    if (e.target.matches && e.target.matches('select[data-rs-course]')) syncSections(e.target);
  });

  
  
  document.addEventListener('change', function (e) {
    var sel = e.target;
    if (!sel.matches || !sel.matches('select[data-rs-section-info]')) return;
    var opt = sel.options[sel.selectedIndex], info = document.getElementById(sel.getAttribute('data-rs-section-info'));
    if (info && opt) info.textContent = opt.getAttribute('data-info') || 'Choose a section with a free seat.';
    var note = sel.form && sel.form.querySelector('textarea[data-rs-autonote="1"]');
    if (note && !note.dataset.dirty && opt) note.value = opt.getAttribute('data-note') || '';
  });
  document.addEventListener('input', function (e) {
    if (e.target.matches && e.target.matches('textarea[data-rs-autonote]')) e.target.dataset.dirty = '1';
  });

  
  function pollQueue(card) {
    fetch(card.getAttribute('data-rs-queue'), { headers: { 'Accept': 'application/json' }, credentials: 'same-origin' })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (d) {
        if (!d) return;
        if (!d.ticket) { location.reload(); return; }   
        var called = d.status === 'Called';
        card.querySelector('h4').textContent = called ? 'It is your turn' : 'You are in the waiting queue';
        card.querySelector('[data-q=position]').textContent = called ? 'Called — go to the coordinator now' : d.position;
        card.querySelector('[data-q=wait]').textContent = called ? 'Now' : 'About ' + d.wait + ' min';
      })
      .catch(function () {});
  }

  
  
  function refreshRegion(el) {
    if (document.querySelector('.rs-modal:not([hidden])') || el.contains(document.activeElement)) return;
    fetch(location.href, { headers: { 'X-Requested-With': 'fetch' }, credentials: 'same-origin' })
      .then(function (r) { return r.ok ? r.text() : null; })
      .then(function (html) {
        if (!html) return;
        var fresh = new DOMParser().parseFromString(html, 'text/html').getElementById(el.id);
        if (fresh) el.innerHTML = fresh.innerHTML;
      })
      .catch(function () {});
  }

  
  document.addEventListener('click', function (e) {
    var t = e.target.closest('[data-rs-toggle-password]');
    if (!t) return;
    var input = document.querySelector(t.getAttribute('data-rs-toggle-password'));
    if (!input) return;
    var show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    input.classList.toggle('has-toggle', true);
    t.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
    t.innerHTML = '<i class="bi ' + (show ? 'bi-eye-slash' : 'bi-eye') + '"></i>';
  });

  
  function hideToast(t) { t.classList.add('is-hiding'); setTimeout(function () { t.remove(); }, 260); }
  document.addEventListener('click', function (e) {
    var b = e.target.closest('[data-rs-toast-close]');
    if (b) hideToast(b.closest('[data-rs-toast]'));
  });

  
  document.addEventListener('submit', function (e) {
    var f = e.target;
    if (!f.hasAttribute || !f.hasAttribute('data-rs-busy') || e.defaultPrevented) return;
    var b = f.querySelector('button[type=submit]');
    if (!b) return;
    b.disabled = true;
    b.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true" style="margin-right:8px"></span>' + f.getAttribute('data-rs-busy');
  });

  
  function runCountdown(el) {
    var until = +el.getAttribute('data-rs-wait-until') * 1000, btn = document.querySelector(el.getAttribute('data-rs-lock'));
    function tick() {
      var left = Math.max(0, Math.ceil((until - Date.now()) / 1000));
      var m = Math.floor(left / 60), s = left % 60, txt = m + ':' + (s < 10 ? '0' : '') + s;
      el.textContent = txt;
      if (btn) { btn.disabled = left > 0; btn.textContent = left > 0 ? 'Try again in ' + txt : 'Log in'; }
      if (left > 0) setTimeout(tick, 1000); else { var box = el.closest('[data-rs-wait-box]'); if (box) box.remove(); }
    }
    tick();
  }

  document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('[data-rs-toast]').forEach(function (t) { setTimeout(function () { if (t.isConnected) hideToast(t); }, 6000); });
    document.querySelectorAll('[data-rs-wait-until]').forEach(runCountdown);
    document.querySelectorAll('[data-rs-refresh][id]').forEach(function (el) {
      setInterval(function () { refreshRegion(el); }, (+el.getAttribute('data-rs-refresh') || 30) * 1000);
    });
    document.querySelectorAll('[data-rs-queue]').forEach(function (card) {
      setInterval(function () { pollQueue(card); }, 30000);
    });
    var course = document.querySelector('select[data-rs-course]');
    if (course) syncSections(course);
    
    if (document.querySelector('.alert-bad, .err')) return;
    document.querySelectorAll('[data-rs-check]').forEach(function (el) { if (el.value) check(el); });
  });
})();
