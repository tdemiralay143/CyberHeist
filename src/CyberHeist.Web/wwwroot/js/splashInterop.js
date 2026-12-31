window.cyberHeistSplash = (function () {
    const STORAGE_KEY = 'cyberheist_intro_seen';
    const CIPHER_CHARS = '0123456789ABCDEF#$%&@?*+/_[]';
    const WORD_A = 'CYBER';
    const WORD_B = 'HEIST';
    const SUB_TARGET = 'Veri Merkezi Sızması';

    const SCRAMBLE_DURATION_MS = 860;
    const COLLAPSE_AT_MS = 980;
    const SUB_START_MS = 1040;
    const SUB_DURATION_MS = 640;
    const EXIT_AT_MS = 2150;
    const EXIT_TRANSITION_MS = 480;
    const REDUCED_MOTION_MS = 320;

    let timers = [];
    let rafId = null;

    function clearAll() {
        for (let i = 0; i < timers.length; i++) {
            window.clearTimeout(timers[i]);
        }
        timers = [];
        if (rafId !== null) {
            window.cancelAnimationFrame(rafId);
            rafId = null;
        }
    }

    function schedule(fn, delayMs) {
        const id = window.setTimeout(fn, delayMs);
        timers.push(id);
        return id;
    }

    function hasSeenIntro() {
        try {
            return window.sessionStorage.getItem(STORAGE_KEY) === '1';
        } catch (_) {
            return false;
        }
    }

    function markIntroSeen() {
        try {
            window.sessionStorage.setItem(STORAGE_KEY, '1');
        } catch (_) {
            // Gizli mod veya storage kısıtı durumunda yoksay
        }
    }

    function removeSplashElement(el) {
        clearAll();
        if (!el) {
            return;
        }
        el.hidden = true;
        if (el.parentNode) {
            el.parentNode.removeChild(el);
        }
    }

    function randomGlyph() {
        return CIPHER_CHARS.charAt(Math.floor(Math.random() * CIPHER_CHARS.length));
    }

    function scrambleString(target, progress) {
        const lockedCount = Math.floor(progress * target.length);
        let out = '';
        for (let i = 0; i < target.length; i++) {
            if (target[i] === ' ') {
                out += ' ';
            } else if (i < lockedCount) {
                out += target[i];
            } else {
                out += randomGlyph();
            }
        }
        return out;
    }

    function runIfNeeded() {
        if (typeof document === 'undefined') {
            return;
        }

        const el = document.getElementById('ch-intro-splash');
        if (!el) {
            return;
        }

        if (hasSeenIntro()) {
            removeSplashElement(el);
            return;
        }

        markIntroSeen();
        clearAll();

        const cyberEl = document.getElementById('ch-rx-cyber');
        const heistEl = document.getElementById('ch-rx-heist');
        const subEl = document.getElementById('ch-rx-sub');

        const prefersReducedMotion =
            typeof window.matchMedia === 'function' &&
            window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        el.hidden = false;
        el.setAttribute('aria-hidden', 'false');

        if (prefersReducedMotion) {
            if (cyberEl) cyberEl.textContent = WORD_A;
            if (heistEl) heistEl.textContent = WORD_B;
            if (subEl) subEl.textContent = SUB_TARGET;
            el.classList.add('ch-intro-active', 'ch-intro-collapsed', 'ch-intro-reduced');
            schedule(function () {
                el.classList.add('ch-intro-exit');
                schedule(function () { removeSplashElement(el); }, 220);
            }, REDUCED_MOTION_MS);
            return;
        }

        const startTime = performance.now();
        let lastFrameUpdate = 0;

        window.requestAnimationFrame(function () {
            el.classList.add('ch-intro-active');
        });

        function animate(now) {
            const elapsed = now - startTime;

            // 30fps cipher tick feels crisp & authentic like terminal decryption
            if (now - lastFrameUpdate >= 32) {
                lastFrameUpdate = now;

                if (elapsed <= SCRAMBLE_DURATION_MS) {
                    const p = Math.min(1, elapsed / SCRAMBLE_DURATION_MS);
                    const pA = Math.min(1, p * 1.35);
                    const pB = Math.max(0, Math.min(1, (p - 0.22) / 0.78));
                    if (cyberEl) cyberEl.textContent = scrambleString(WORD_A, pA);
                    if (heistEl) heistEl.textContent = scrambleString(WORD_B, pB);
                } else {
                    if (cyberEl) cyberEl.textContent = WORD_A;
                    if (heistEl) heistEl.textContent = WORD_B;
                }

                if (elapsed >= SUB_START_MS) {
                    const subP = Math.min(1, (elapsed - SUB_START_MS) / SUB_DURATION_MS);
                    if (subEl) subEl.textContent = scrambleString(SUB_TARGET, subP);
                }
            }

            if (elapsed < EXIT_AT_MS) {
                rafId = window.requestAnimationFrame(animate);
            } else {
                if (cyberEl) cyberEl.textContent = WORD_A;
                if (heistEl) heistEl.textContent = WORD_B;
                if (subEl) subEl.textContent = SUB_TARGET;
                rafId = null;
            }
        }

        rafId = window.requestAnimationFrame(animate);

        // Phase 2: Collapse regex syntax tokens so CYBER + HEIST lock into CYBERHEIST
        schedule(function () {
            el.classList.add('ch-intro-collapsed');
        }, COLLAPSE_AT_MS);

        // Phase 3: Smooth dissolve into the real Home page
        schedule(function () {
            el.classList.add('ch-intro-exit');
            schedule(function () {
                removeSplashElement(el);
            }, EXIT_TRANSITION_MS);
        }, EXIT_AT_MS);
    }

    function bindNavigationHooks() {
        if (typeof window === 'undefined') {
            return;
        }

        const attachBlazorHook = function () {
            if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
                window.Blazor.addEventListener('enhancedload', runIfNeeded);
            }
        };

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', function () {
                runIfNeeded();
                attachBlazorHook();
            });
        } else {
            runIfNeeded();
            attachBlazorHook();
        }
    }

    bindNavigationHooks();

    return {
        runIfNeeded: runIfNeeded
    };
})();
