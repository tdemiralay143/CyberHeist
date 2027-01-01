window.cyberHeistKeyboard = (function () {
    let keydownHandler = null;
    let touchStartHandler = null;
    let touchMoveHandler = null;
    let touchEndHandler = null;
    let dpadDownHandler = null;
    let dpadUpHandler = null;
    let dpadIntervalId = null;
    let activeDpadBtn = null;
    let touchStartX = 0;
    let touchStartY = 0;
    let touchActiveOnBoard = false;
    let lastSwipeTime = 0;
    let lastRepeatKeyTime = 0;
    let lastRepeatKey = '';

    const SWIPE_THRESHOLD_PX = 24;
    const SWIPE_COOLDOWN_MS = 110;
    const DPAD_REPEAT_MS = 145;
    const KEY_REPEAT_COOLDOWN_MS = 120;

    function stopDpadHold() {
        if (dpadIntervalId !== null) {
            window.clearInterval(dpadIntervalId);
            dpadIntervalId = null;
        }
        if (activeDpadBtn) {
            activeDpadBtn.classList.remove('cyber-dpad-btn-held');
            activeDpadBtn = null;
        }
    }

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

                // Aynı yön tuşuna basılı tutarken 30 kez/sn SignalR selini engelle (yeni yön anında gider)
                const now = performance.now();
                const normalizedKey = key.length === 1 ? key.toLowerCase() : key;
                if (event.repeat && normalizedKey === lastRepeatKey && (now - lastRepeatKeyTime) < KEY_REPEAT_COOLDOWN_MS) {
                    return;
                }
                lastRepeatKey = normalizedKey;
                lastRepeatKeyTime = now;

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

            // Sıfır gecikmeli istemci tarafı D-Pad (Blazor SignalR pointer gidiş-gelişi yok)
            dpadDownHandler = function (event) {
                const btn = event.target && typeof event.target.closest === 'function'
                    ? event.target.closest('[data-dpad-key]')
                    : null;
                if (!btn || btn.disabled) {
                    return;
                }
                const dirKey = btn.getAttribute('data-dpad-key');
                if (!dirKey) {
                    return;
                }
                event.preventDefault();
                stopDpadHold();
                activeDpadBtn = btn;
                btn.classList.add('cyber-dpad-btn-held');

                dotNetRef.invokeMethodAsync('HandleKeyDown', dirKey).catch(function () { });
                dpadIntervalId = window.setInterval(function () {
                    if (!activeDpadBtn || activeDpadBtn.disabled) {
                        stopDpadHold();
                        return;
                    }
                    dotNetRef.invokeMethodAsync('HandleKeyDown', dirKey).catch(function () { });
                }, DPAD_REPEAT_MS);
            };

            dpadUpHandler = function () {
                stopDpadHold();
            };

            window.addEventListener('keydown', keydownHandler, { passive: false });
            window.addEventListener('touchstart', touchStartHandler, { passive: true });
            window.addEventListener('touchmove', touchMoveHandler, { passive: false });
            window.addEventListener('touchend', touchEndHandler, { passive: true });
            window.addEventListener('touchcancel', touchEndHandler, { passive: true });
            window.addEventListener('pointerdown', dpadDownHandler, { passive: false });
            window.addEventListener('pointerup', dpadUpHandler, { passive: true });
            window.addEventListener('pointercancel', dpadUpHandler, { passive: true });
            window.addEventListener('blur', dpadUpHandler, { passive: true });
        },

        unregister: function () {
            stopDpadHold();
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
            if (dpadDownHandler) {
                window.removeEventListener('pointerdown', dpadDownHandler);
                dpadDownHandler = null;
            }
            if (dpadUpHandler) {
                window.removeEventListener('pointerup', dpadUpHandler);
                window.removeEventListener('pointercancel', dpadUpHandler);
                window.removeEventListener('blur', dpadUpHandler);
                dpadUpHandler = null;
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
