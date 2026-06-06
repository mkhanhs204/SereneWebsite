/* ===== HERO SLIDER ===== */
document.addEventListener('DOMContentLoaded', () => {

  // --- Navbar scroll effect ---
  const navbar = document.querySelector('.navbar');
  window.addEventListener('scroll', () => {
    navbar?.classList.toggle('scrolled', window.scrollY > 40);
  });

  // --- Hero Slider ---
  const slides = document.querySelector('.hero-slides');
  const dots   = document.querySelectorAll('.slider-dot');
  const total  = document.querySelectorAll('.hero-slide').length;
  let current  = 0;
  let timer;

  function goTo(n) {
    current = (n + total) % total;
    if (slides) slides.style.transform = `translateX(-${current * 100}%)`;
    dots.forEach((d, i) => d.classList.toggle('active', i === current));
  }

  function startAuto() {
    timer = setInterval(() => goTo(current + 1), 5500);
  }
  function resetAuto() { clearInterval(timer); startAuto(); }

  document.querySelector('.slider-prev')?.addEventListener('click', () => { goTo(current - 1); resetAuto(); });
  document.querySelector('.slider-next')?.addEventListener('click', () => { goTo(current + 1); resetAuto(); });
  dots.forEach((d, i) => d.addEventListener('click', () => { goTo(i); resetAuto(); }));

  // Swipe support
  let startX = 0;
  const sliderEl = document.querySelector('.hero-slider');
  sliderEl?.addEventListener('touchstart', e => { startX = e.touches[0].clientX; }, { passive: true });
  sliderEl?.addEventListener('touchend', e => {
    const diff = startX - e.changedTouches[0].clientX;
    if (Math.abs(diff) > 40) { goTo(diff > 0 ? current + 1 : current - 1); resetAuto(); }
  });

  goTo(0);
  startAuto();

  // --- Fade-up on scroll ---
  const observer = new IntersectionObserver((entries) => {
    entries.forEach(entry => {
      if (entry.isIntersecting) {
        entry.target.style.opacity = '1';
        entry.target.style.transform = 'translateY(0)';
        observer.unobserve(entry.target);
      }
    });
  }, { threshold: 0.12 });

  document.querySelectorAll('.anim').forEach(el => {
    el.style.opacity = '0';
    el.style.transform = 'translateY(28px)';
    el.style.transition = 'opacity .65s ease, transform .65s ease';
    observer.observe(el);
  });

  // --- Stat Counter ---
  const counterObs = new IntersectionObserver((entries) => {
    entries.forEach(entry => {
      if (!entry.isIntersecting) return;
      const el = entry.target;
      const target = +el.dataset.target;
      const isDecimal = target < 10;
      let start = 0; const duration = 1800;
      const step = timestamp => {
        if (!start) start = timestamp;
        const progress = Math.min((timestamp - start) / duration, 1);
        const val = isDecimal ? (progress * target).toFixed(1) : Math.floor(progress * target).toLocaleString();
        el.textContent = val;
        if (progress < 1) requestAnimationFrame(step);
      };
      requestAnimationFrame(step);
      counterObs.unobserve(el);
    });
  }, { threshold: 0.5 });
  document.querySelectorAll('.stat-num[data-target]').forEach(el => counterObs.observe(el));

});
