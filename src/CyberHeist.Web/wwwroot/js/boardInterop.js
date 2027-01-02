window.cyberHeistBoard = window.cyberHeistBoard || (function () {
    function isSafeSpritePath(path) {
        return typeof path === 'string'
            && path.startsWith('images/sprites/')
            && !path.includes('..')
            && path.endsWith('.svg');
    }

    return {
        // 315 hücreyi 1 kez JS'de oluşturur; sonraki her karede yalnızca değişen ~5-12 hücreyi günceller
        // (Blazor sanal DOM'u hücrelere hiç dokunmadığı için geri sayım/alarm/VPN geçişlerinde asla silinmez!)
        patchCells: function (gridId, totalCells, deltas, useVisualSprites) {
            const grid = document.getElementById(gridId);
            if (!grid) {
                return;
            }

            if (grid.children.length !== totalCells) {
                grid.textContent = '';
                const frag = document.createDocumentFragment();
                for (let k = 0; k < totalCells; k++) {
                    const sp = document.createElement('span');
                    sp.className = 'ch-cell ch-tile-corridor';
                    frag.appendChild(sp);
                }
                grid.appendChild(frag);
            }

            if (!Array.isArray(deltas) || deltas.length === 0) {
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
