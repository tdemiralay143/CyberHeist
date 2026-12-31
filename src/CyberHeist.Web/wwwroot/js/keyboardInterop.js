window.cyberHeistKeyboard = (function () {
    let keydownHandler = null;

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

            window.addEventListener('keydown', keydownHandler, { passive: false });
        },

        unregister: function () {
            if (keydownHandler) {
                window.removeEventListener('keydown', keydownHandler);
                keydownHandler = null;
            }
        }
    };
})();
