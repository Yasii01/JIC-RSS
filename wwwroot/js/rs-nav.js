


(function () {
  var body = document.body;
  function setOpen(open) {
    body.classList.toggle('md-nav-open', open);
    document.querySelectorAll('[data-md-toggle]').forEach(function (b) {
      b.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
  }
  document.addEventListener('click', function (e) {
    if (e.target.closest('[data-md-toggle]')) { setOpen(!body.classList.contains('md-nav-open')); return; }
    if (e.target.closest('.md-backdrop') || e.target.closest('.side-nav a, .nav-links a')) setOpen(false);
  });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') setOpen(false); });
  window.addEventListener('resize', function () { if (window.innerWidth >= 992) setOpen(false); });

  
  var head = document.querySelector('.site-head');
  if (head) {
    var onScroll = function () { head.classList.toggle('is-scrolled', window.scrollY > 8); };
    window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
  }

  
  function closeMenus(except) {
    document.querySelectorAll('[data-rs-menu]').forEach(function (b) {
      var m = document.getElementById(b.getAttribute('data-rs-menu'));
      if (!m || m === except) return;
      m.hidden = true; b.setAttribute('aria-expanded', 'false');
    });
  }
  document.addEventListener('click', function (e) {
    var b = e.target.closest('[data-rs-menu]');
    if (b) {
      var m = document.getElementById(b.getAttribute('data-rs-menu'));
      closeMenus(m);
      m.hidden = !m.hidden; b.setAttribute('aria-expanded', m.hidden ? 'false' : 'true');
      return;
    }
    if (!e.target.closest('.topbar-menu') || e.target.closest('.topbar-menu a')) closeMenus(null);
  });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeMenus(null); });
})();
