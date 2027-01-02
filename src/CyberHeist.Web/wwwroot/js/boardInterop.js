window.cyberHeistBoard = window.cyberHeistBoard || (function () {
    function isSafeSpritePath(path) {
        return typeof path === 'string'
            && path.startsWith('images/sprites/')
            && !path.includes('..')
            && path.endsWith('.svg');
    }

    return {
        // Yalnızca değişen ~5-12 hücreyi doğrudan DOM üzerinde günceller (0 innerHTML, 0 Blazor 315-hücre diff'i)
        patchCells: function (gridId, deltas, useVisualSprites) {
            if (!Array.isArray(deltas) || deltas.length === 0) {
                return;
            }
            const grid = document.getElementById(gridId);
            if (!grid) {
                return;
            }
            const children = grid.children;
            const len = children.length;

            for (let i = 0; i < deltas.length; i++) {
                const d = deltas[i];
                const idx = d.i;
                if (idx < 0 || idx >= len) {
                    continue;
                }

                const el = children[idx];
                const nextClass = 'ch-cell ' + (d.c || '');
                if (el.className !== nextClass) {
                    el.className = nextClass;
                }

                const nextOpacity = d.o || '';
                if (el.style.opacity !== nextOpacity) {
                    el.style.opacity = nextOpacity;
                }

                if (useVisualSprites && d.p && isSafeSpritePath(d.p)) {
                    let img = el.firstElementChild;
                    if (!img || img.tagName !== 'IMG') {
                        el.textContent = '';
                        img = document.createElement('img');
                        img.draggable = false;
                        el.appendChild(img);
                    }
                    if (img.getAttribute('src') !== d.p) {
                        img.setAttribute('src', d.p);
                    }
                    const imgClass = d.x ? ('sprite-icon ' + d.x) : 'sprite-icon';
                    if (img.className !== imgClass) {
                        img.className = imgClass;
                    }
                } else {
                    const nextText = (useVisualSprites && d.s === '#') ? '' : (d.s || '');
                    if (el.firstElementChild || el.textContent !== nextText) {
                        el.textContent = nextText;
                    }
                }
            }
        }
    };
})();
