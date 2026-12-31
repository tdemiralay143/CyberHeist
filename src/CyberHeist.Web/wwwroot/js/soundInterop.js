window.cyberHeistSound = (function () {
    let audioCtx = null;

    function getContext() {
        if (!audioCtx) {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (!Ctx) {
                return null;
            }
            audioCtx = new Ctx();
        }
        if (audioCtx.state === 'suspended') {
            audioCtx.resume().catch(function () {
                // Tarayıcı otomatik oynatma politikası nedeniyle reddedilirse yoksay
            });
        }
        return audioCtx;
    }

    function playTone(ctx, type, startFreq, endFreq, startOffset, duration, volume) {
        const now = ctx.currentTime + startOffset;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();

        osc.type = type;
        osc.frequency.setValueAtTime(startFreq, now);
        if (endFreq !== startFreq) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(20, endFreq), now + duration);
        }

        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(volume, now + 0.012);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);

        osc.connect(gain);
        gain.connect(ctx.destination);

        osc.start(now);
        osc.stop(now + duration + 0.02);
    }

    return {
        playSounds: function (cues) {
            if (!Array.isArray(cues) || cues.length === 0) {
                return;
            }
            for (let i = 0; i < cues.length; i++) {
                this.playSound(cues[i]);
            }
        },

        playSound: function (cue) {
            try {
                const ctx = getContext();
                if (!ctx || !cue) {
                    return;
                }

                switch (cue) {
                    case 'hack':
                        playTone(ctx, 'square', 523.25, 659.25, 0.0, 0.08, 0.07);
                        playTone(ctx, 'triangle', 783.99, 1046.5, 0.07, 0.11, 0.09);
                        break;

                    case 'vpn':
                        playTone(ctx, 'sine', 320, 760, 0.0, 0.18, 0.08);
                        playTone(ctx, 'triangle', 640, 960, 0.09, 0.14, 0.06);
                        break;

                    case 'emp':
                        playTone(ctx, 'sawtooth', 980, 95, 0.0, 0.28, 0.11);
                        playTone(ctx, 'square', 1400, 220, 0.03, 0.18, 0.06);
                        break;

                    case 'alert':
                        playTone(ctx, 'sawtooth', 880, 620, 0.0, 0.12, 0.07);
                        playTone(ctx, 'sawtooth', 880, 620, 0.15, 0.12, 0.07);
                        break;

                    case 'exit_open':
                        playTone(ctx, 'triangle', 523.25, 523.25, 0.0, 0.10, 0.09);
                        playTone(ctx, 'triangle', 659.25, 659.25, 0.09, 0.10, 0.09);
                        playTone(ctx, 'triangle', 1046.5, 1174.66, 0.18, 0.22, 0.10);
                        break;

                    case 'win':
                        playTone(ctx, 'triangle', 523.25, 523.25, 0.0, 0.10, 0.09);
                        playTone(ctx, 'triangle', 659.25, 659.25, 0.10, 0.10, 0.09);
                        playTone(ctx, 'triangle', 783.99, 783.99, 0.20, 0.12, 0.10);
                        playTone(ctx, 'sine', 1046.5, 1046.5, 0.32, 0.30, 0.11);
                        break;

                    case 'lose':
                        playTone(ctx, 'sawtooth', 329.63, 293.66, 0.0, 0.16, 0.08);
                        playTone(ctx, 'sawtooth', 261.63, 220.0, 0.16, 0.18, 0.08);
                        playTone(ctx, 'sawtooth', 196.0, 130.81, 0.34, 0.30, 0.09);
                        break;

                    default:
                        playTone(ctx, 'sine', 660, 660, 0.0, 0.06, 0.05);
                        break;
                }
            } catch (_) {
                // Web Audio desteklenmiyorsa veya devre dışıysa sessizce geç
            }
        }
    };
})();
