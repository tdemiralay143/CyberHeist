window.cyberHeistSplash = (function () {
    const STORAGE_KEY = 'cyberheist_intro_seen';
    const SHOW_DURATION_MS = 1700;
    const EXIT_TRANSITION_MS = 460;
    const REDUCED_MOTION_MS = 320;

    let activeExitTimer = null;
    let activeCleanupTimer = null;

    function clearTimers() {
        if (activeExitTimer !== null) {
            window.clearTimeout(activeExitTimer);
            activeExitTimer = null;
        }
        if (activeCleanupTimer !== null) {
            window.clearTimeout(activeCleanupTimer);
            activeCleanupTimer = null;
        }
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

        const prefersReducedMotion =
            typeof window.matchMedia === 'function' &&
            window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        el.hidden = false;
        el.setAttribute('aria-hidden', 'false');

        if (prefersReducedMotion) {
            el.classList.add('ch-intro-active', 'ch-intro-reduced');
            activeExitTimer = window.setTimeout(function () {
                el.classList.add('ch-intro-exit');
                activeCleanupTimer = window.setTimeout(function () {
                    removeSplashElement(el);
                }, 220);
            }, REDUCED_MOTION_MS);
            return;
        }

        window.requestAnimationFrame(function () {
            el.classList.add('ch-intro-active');
        });

        activeExitTimer = window.setTimeout(function () {
            el.classList.add('ch-intro-exit');
            activeCleanupTimer = window.setTimeout(function () {
                removeSplashElement(el);
            }, EXIT_TRANSITION_MS);
        }, SHOW_DURATION_MS);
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
