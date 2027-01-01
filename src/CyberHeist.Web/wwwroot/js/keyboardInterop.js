window.cyberHeistKeyboard = (function () {
    let keydownHandler = null;
    let touchStartHandler = null;
    let touchMoveHandler = null;
    let touchEndHandler = null;
    let touchStartX = 0;
    let touchStartY = 0;
    let touchActiveOnBoard = false;
    let lastSwipeTime = 0;

    const SWIPE_THRESHOLD_PX = 24;
    const SWIPE_COOLDOWN_MS = 95;

    function isEditableTarget(target) {
        if (!target) {
            return false;
        }
        const tag = target.tagName;
        return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target.isContentEditable;
    }

    function isInteractiveElement(target) {
        if (!target) {
            return false;
        }
        const tag = target.tagName;
        return tag === 'INPUT'
            || tag === 'TEXTAREA'
            || tag === 'SELECT'
            || tag === 'BUTTON'
            || tag === 'A'
            || target.isContentEditable;
    }

    function isInsideGameBoard(target) {
        return Boolean(target && typeof target.closest === 'function' && target.closest('.ch-board-wrapper'));
    }

    return {
        register: function (dotNetRef) {
            this.unregister();

            keydownHandler = function (event) {
                const key = event.key;

                if (key === ' ') {
                    if (isInteractiveElement(event.target)) {
                        return;
                    }
                    event.preventDefault();
                    if (event.repeat) {
                        return;
                    }
                    dotNetRef.invokeMethodAsync('HandleKeyDown', ' ').catch(function () {
                        // Bileşen dispose edildiyse sessizce yoksay
                    });
                    return;
                }

                if (isEditableTarget(event.target)) {
                    return;
                }

                const handledKeys = [
                    'w', 'W', 'a', 'A', 's', 'S', 'd', 'D',
                    'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight',
                    'p', 'P'
                ];

                if (!handledKeys.includes(key)) {
                    return;
                }

                event.preventDefault();
                if ((key === 'p' || key === 'P') && event.repeat) {
                    return;
                }
                dotNetRef.invokeMethodAsync('HandleKeyDown', key).catch(function () {
                    // Bileşen dispose edildiyse sessizce yoksay
                });
            };

            // Mobil dokunmatik parmak kaydırma (Swipe) desteği
            touchStartHandler = function (event) {
                if (!event.touches || event.touches.length !== 1) {
                    touchActiveOnBoard = false;
                    return;
                }
                if (!isInsideGameBoard(event.target) || isInteractiveElement(event.target)) {
                    touchActiveOnBoard = false;
                    return;
                }
                touchActiveOnBoard = true;
                touchStartX = event.touches[0].clientX;
                touchStartY = event.touches[0].clientY;
            };

            touchMoveHandler = function (event) {
                if (!touchActiveOnBoard || !event.touches || event.touches.length !== 1) {
                    return;
                }
                const dx = event.touches[0].clientX - touchStartX;
                const dy = event.touches[0].clientY - touchStartY;
                if (Math.abs(dx) < SWIPE_THRESHOLD_PX && Math.abs(dy) < SWIPE_THRESHOLD_PX) {
                    return;
                }

                event.preventDefault();
                const now = performance.now();
                if (now - lastSwipeTime < SWIPE_COOLDOWN_MS) {
                    return;
                }
                lastSwipeTime = now;

                let swipeKey;
                if (Math.abs(dx) >= Math.abs(dy)) {
                    swipeKey = dx > 0 ? 'd' : 'a';
                } else {
                    swipeKey = dy > 0 ? 's' : 'w';
                }

                // Sürekli kaydırma için yeni başlangıç noktasını güncelle
                touchStartX = event.touches[0].clientX;
                touchStartY = event.touches[0].clientY;

                dotNetRef.invokeMethodAsync('HandleKeyDown', swipeKey).catch(function () {
                    // Bileşen dispose edildiyse sessizce yoksay
                });
            };

            touchEndHandler = function () {
                touchActiveOnBoard = false;
            };

            window.addEventListener('keydown', keydownHandler, { passive: false });
            window.addEventListener('touchstart', touchStartHandler, { passive: true });
            window.addEventListener('touchmove', touchMoveHandler, { passive: false });
            window.addEventListener('touchend', touchEndHandler, { passive: true });
            window.addEventListener('touchcancel', touchEndHandler, { passive: true });
        },

        unregister: function () {
            if (keydownHandler) {
                window.removeEventListener('keydown', keydownHandler);
                keydownHandler = null;
            }
            if (touchStartHandler) {
                window.removeEventListener('touchstart', touchStartHandler);
                touchStartHandler = null;
            }
            if (touchMoveHandler) {
                window.removeEventListener('touchmove', touchMoveHandler);
                touchMoveHandler = null;
            }
            if (touchEndHandler) {
                window.removeEventListener('touchend', touchEndHandler);
                window.removeEventListener('touchcancel', touchEndHandler);
                touchEndHandler = null;
            }
            touchActiveOnBoard = false;
        },

        toggleMobileFullscreen: async function () {
            try {
                if (!document.fullscreenElement) {
                    if (document.documentElement.requestFullscreen) {
                        await document.documentElement.requestFullscreen();
                    }
                    if (screen.orientation && typeof screen.orientation.lock === 'function') {
                        try {
                            await screen.orientation.lock('landscape');
                        } catch (_) {
                            // Bazı tarayıcılar yön kilidine izin vermez; kullanıcı telefonu çevirebilir
                        }
                    }
                } else {
                    if (document.exitFullscreen) {
                        await document.exitFullscreen();
                    }
                    if (screen.orientation && typeof screen.orientation.unlock === 'function') {
                        try {
                            screen.orientation.unlock();
                        } catch (_) { }
                    }
                }
            } catch (_) {
                // Tam ekran desteklenmiyorsa sessizce yoksay
            }
        }
    };
})();
