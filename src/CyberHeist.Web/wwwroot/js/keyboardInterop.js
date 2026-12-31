window.cyberHeistKeyboard = (function () {
    let keydownHandler = null;

    function isEditableTarget(target) {
        if (!target) {
            return false;
        }
        const tag = target.tagName;
        return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target.isContentEditable;
    }

    return {
        register: function (dotNetRef) {
            this.unregister();

            keydownHandler = function (event) {
                if (isEditableTarget(event.target)) {
                    return;
                }

                const key = event.key;
                const handledKeys = [
                    'w', 'W', 'a', 'A', 's', 'S', 'd', 'D',
                    'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight',
                    'p', 'P'
                ];

                if (!handledKeys.includes(key)) {
                    return;
                }

                event.preventDefault();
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
