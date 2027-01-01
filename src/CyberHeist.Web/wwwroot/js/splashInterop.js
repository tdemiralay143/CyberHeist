window.cyberHeistSplash = (function () {
    const STORAGE_KEY = 'cyberheist_intro_seen';
    const GRANTED_AT_MS = 680;
    const EXIT_AT_MS = 1780;
    const EXIT_TRANSITION_MS = 400;
    const REDUCED_MOTION_MS = 280;

    let timers = [];

    function clearTimers() {
        for (let i = 0; i < timers.length; i++) {
            window.clearTimeout(timers[i]);
        }
        timers = [];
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
        clearTimers();
        if (!el) {
            return;
        }
        el.hidden = true;
        if (el.parentNode) {
            el.parentNode.removeChild(el);
        }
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
        clearTimers();

        const statusEl = document.getElementById('ch-breach-status');
        const prefersReducedMotion =
            typeof window.matchMedia === 'function' &&
            window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        el.hidden = false;
        el.setAttribute('aria-hidden', 'false');

        if (prefersReducedMotion) {
            if (statusEl) statusEl.textContent = 'ACCESS GRANTED';
            el.classList.add('ch-intro-active', 'ch-breach-granted');
            schedule(function () {
                el.classList.add('ch-intro-exit');
                schedule(function () { removeSplashElement(el); }, 200);
            }, REDUCED_MOTION_MS);
            return;
        }

        const enterBtn = document.getElementById('ch-breach-enter-btn');
        let started = false;

        function startBreachSequence() {
            if (started) {
                return;
            }
            started = true;

            el.classList.remove('ch-intro-waiting');
            el.removeEventListener('click', onSplashClick);
            window.removeEventListener('keydown', onSplashKeyDown);

            if (enterBtn) {
                enterBtn.disabled = true;
            }

            // Kullanıcı tıklaması anında ses motoru 100% kilit açılmış olarak çalar
            try {
                if (window.cyberHeistSound && typeof window.cyberHeistSound.playSound === 'function') {
                    window.cyberHeistSound.playSound('intro_breach');
                }
            } catch (_) {
                // Sessizce devam et
            }

            window.requestAnimationFrame(function () {
                el.classList.add('ch-intro-active');
            });

            schedule(function () {
                if (statusEl) {
                    statusEl.textContent = '✓ ACCESS GRANTED';
                }
                el.classList.add('ch-breach-granted');
            }, GRANTED_AT_MS);

            schedule(function () {
                el.classList.add('ch-intro-exit');
                schedule(function () {
                    removeSplashElement(el);
                    try {
                        if (window.cyberHeistSound && typeof window.cyberHeistSound.startMusic === 'function') {
                            window.cyberHeistSound.startMusic();
                        }
                    } catch (_) {
                        // Sessizce geç
                    }
                }, EXIT_TRANSITION_MS);
            }, EXIT_AT_MS);
        }

        function onSplashClick() {
            startBreachSequence();
        }

        function onSplashKeyDown(ev) {
            if (ev.key === 'Enter' || ev.key === ' ') {
                ev.preventDefault();
                startBreachSequence();
            }
        }

        el.classList.add('ch-intro-waiting');
        el.addEventListener('click', onSplashClick);
        window.addEventListener('keydown', onSplashKeyDown);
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
