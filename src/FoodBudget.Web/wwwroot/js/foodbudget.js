window.foodBudget = (() => {
  const THEME_KEY = 'fb-theme';

  function getSystemTheme() {
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches
      ? 'dark'
      : 'light';
  }

  function getTheme() {
    try {
      const saved = localStorage.getItem(THEME_KEY);
      if (saved === 'dark' || saved === 'light') {
        return saved;
      }
    } catch {
      // Ignore storage failures
    }
    return getSystemTheme();
  }

  function applyTheme(theme) {
    const normalized = theme === 'dark' ? 'dark' : 'light';
    document.documentElement.setAttribute('data-theme', normalized);
    return normalized;
  }

  function setTheme(theme) {
    const normalized = applyTheme(theme);
    try {
      localStorage.setItem(THEME_KEY, normalized);
    } catch {
      // Ignore storage failures
    }
    try {
      fetch('/Theme/Set?theme=' + encodeURIComponent(normalized), {
        method: 'POST',
        credentials: 'same-origin'
      }).catch(() => {});
    } catch {
      // Ignore network failures
    }
    return normalized;
  }

  function syncTheme() {
    applyTheme(getTheme());
  }

  function toggleTheme() {
    const current = document.documentElement.getAttribute('data-theme') || getTheme();
    return setTheme(current === 'dark' ? 'light' : 'dark');
  }

  function observeReveals() {
    const items = document.querySelectorAll('.fb-reveal');
    if (!items.length) return;

    const reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (reducedMotion || !('IntersectionObserver' in window)) {
      items.forEach(el => el.classList.add('is-visible'));
      return;
    }

    const observer = new IntersectionObserver((entries, obs) => {
      entries.forEach(entry => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          obs.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -24px 0px' });

    items.forEach(el => observer.observe(el));
  }

  function animateCounters() {
    const counters = document.querySelectorAll('[data-countup]');
    if (!counters.length) return;

    const reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const runCounter = (el) => {
      if (el.dataset.counted === '1') return;
      el.dataset.counted = '1';
      const target = Number(el.dataset.countup || 0);
      const suffix = el.dataset.suffix || '';
      if (reducedMotion) {
        el.textContent = `${target}${suffix}`;
        return;
      }
      const duration = 380;
      const start = performance.now();
      const step = (now) => {
        const progress = Math.min((now - start) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3);
        el.textContent = `${Math.round(target * eased)}${suffix}`;
        if (progress < 1) {
          requestAnimationFrame(step);
        }
      };
      requestAnimationFrame(step);
    };

    if (reducedMotion || !('IntersectionObserver' in window)) {
      counters.forEach(runCounter);
      return;
    }

    const observer = new IntersectionObserver((entries, obs) => {
      entries.forEach(entry => {
        if (entry.isIntersecting) {
          runCounter(entry.target);
          obs.unobserve(entry.target);
        }
      });
    }, { threshold: 0.25 });

    counters.forEach(el => observer.observe(el));
  }

  function initLanding() {
    observeReveals();
    animateCounters();
  }

  function downloadTextFile(filename, content, mimeType) {
    const blob = new Blob([content], { type: mimeType || 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  }

  function triggerPrint() {
    window.print();
  }

  applyTheme(getTheme());

  function registerNavigationHooks() {
    if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
      window.Blazor.addEventListener('enhancedload', syncTheme);
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
      syncTheme();
      registerNavigationHooks();
    });
  } else {
    registerNavigationHooks();
  }

  window.addEventListener('pageshow', syncTheme);
  window.addEventListener('storage', (e) => {
    if (e.key === THEME_KEY) {
      syncTheme();
    }
  });

  return {
    getTheme,
    setTheme,
    toggleTheme,
    syncTheme,
    observeReveals,
    animateCounters,
    initLanding,
    downloadTextFile,
    triggerPrint
  };
})();
