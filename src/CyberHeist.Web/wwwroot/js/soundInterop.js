window.cyberHeistSound = (function () {
    let audioCtx = null;
    let masterGain = null;
    let masterFilter = null;
    let compressor = null;
    let musicGain = null;
    let noiseBuffer = null;

    let musicEnabled = false;
    let musicPlaying = false;
    let musicTimerId = null;
    let musicStep = 0;

    // 110 BPM -> 16'lık nota = 136.36 ms
    const MUSIC_STEP_MS = 136;

    // Karanlık D-minör Cyberpunk Synthwave arpej & sub-bass dizilimi (Hz)
    const ARP_PATTERN = [
        146.83, 220.00, 261.63, 293.66, 349.23, 293.66, 261.63, 220.00,
        116.54, 174.61, 220.00, 233.08, 293.66, 233.08, 220.00, 174.61,
        130.81, 196.00, 261.63, 293.66, 329.63, 293.66, 261.63, 196.00,
        110.00, 164.81, 220.00, 261.63, 329.63, 261.63, 220.00, 164.81
    ];

    const BASS_PATTERN = [
        73.42, // D2
        58.27, // Bb1
        65.41, // C2
        55.00  // A1
    ];

    function ensureAudioGraph() {
        if (!audioCtx) {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (!Ctx) {
                return null;
            }

            audioCtx = new Ctx();

            masterGain = audioCtx.createGain();
            masterGain.gain.setValueAtTime(0.85, audioCtx.currentTime);

            masterFilter = audioCtx.createBiquadFilter();
            masterFilter.type = 'lowpass';
            masterFilter.frequency.setValueAtTime(9200, audioCtx.currentTime);
            masterFilter.Q.setValueAtTime(0.6, audioCtx.currentTime);

            compressor = audioCtx.createDynamicsCompressor();
            compressor.threshold.setValueAtTime(-16, audioCtx.currentTime);
            compressor.knee.setValueAtTime(18, audioCtx.currentTime);
            compressor.ratio.setValueAtTime(4, audioCtx.currentTime);
            compressor.attack.setValueAtTime(0.005, audioCtx.currentTime);
            compressor.release.setValueAtTime(0.15, audioCtx.currentTime);

            musicGain = audioCtx.createGain();
            musicGain.gain.setValueAtTime(0.0001, audioCtx.currentTime);

            masterGain.connect(masterFilter);
            masterFilter.connect(compressor);
            compressor.connect(audioCtx.destination);

            musicGain.connect(masterGain);

            // Beyaz gürültü tamponu (EMP & Lose glitch efektleri için)
            const sampleRate = audioCtx.sampleRate || 44100;
            const bufferLen = Math.floor(sampleRate * 0.6);
            noiseBuffer = audioCtx.createBuffer(1, bufferLen, sampleRate);
            const data = noiseBuffer.getChannelData(0);
            for (let i = 0; i < bufferLen; i++) {
                data[i] = Math.random() * 2 - 1;
            }
        }

        if (audioCtx.state === 'suspended') {
            audioCtx.resume().catch(function () {
                // Tarayıcı autoplay politikası nedeniyle engellenirse sessizce geç
            });
        }

        return audioCtx;
    }

    function playFilteredOsc(ctx, opts) {
        const now = ctx.currentTime + (opts.offset || 0);
        const dur = opts.duration || 0.15;
        const osc = ctx.createOscillator();
        const filter = ctx.createBiquadFilter();
        const gain = ctx.createGain();

        osc.type = opts.type || 'sine';
        osc.frequency.setValueAtTime(Math.max(20, opts.startFreq), now);
        if (opts.endFreq && opts.endFreq !== opts.startFreq) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(20, opts.endFreq), now + dur);
        }
        if (opts.detune) {
            osc.detune.setValueAtTime(opts.detune, now);
        }

        filter.type = opts.filterType || 'lowpass';
        filter.frequency.setValueAtTime(opts.filterStart || 4500, now);
        if (opts.filterEnd && opts.filterEnd !== opts.filterStart) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(60, opts.filterEnd), now + dur);
        }
        filter.Q.setValueAtTime(opts.q || 1.2, now);

        const attack = opts.attack || 0.01;
        const vol = opts.volume || 0.08;
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(vol, now + attack);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);

        osc.connect(filter);
        filter.connect(gain);
        gain.connect(opts.destination || masterGain);

        osc.start(now);
        osc.stop(now + dur + 0.03);
    }

    function playNoiseBurst(ctx, opts) {
        if (!noiseBuffer) {
            return;
        }
        const now = ctx.currentTime + (opts.offset || 0);
        const dur = opts.duration || 0.2;
        const src = ctx.createBufferSource();
        src.buffer = noiseBuffer;

        const filter = ctx.createBiquadFilter();
        filter.type = opts.filterType || 'bandpass';
        filter.frequency.setValueAtTime(opts.filterStart || 1800, now);
        if (opts.filterEnd) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(80, opts.filterEnd), now + dur);
        }
        filter.Q.setValueAtTime(opts.q || 1.8, now);

        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(opts.volume || 0.09, now + 0.008);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);

        src.connect(filter);
        filter.connect(gain);
        gain.connect(opts.destination || masterGain);

        src.start(now);
        src.stop(now + dur + 0.02);
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const stepIdx = musicStep % ARP_PATTERN.length;
        const barIdx = Math.floor(stepIdx / 8) % BASS_PATTERN.length;
        const arpFreq = ARP_PATTERN[stepIdx];

        // 16'lık karanlık synthwave arpej
        playFilteredOsc(audioCtx, {
            type: 'sawtooth',
            startFreq: arpFreq,
            endFreq: arpFreq,
            duration: 0.13,
            volume: 0.22,
            filterType: 'lowpass',
            filterStart: 1350,
            filterEnd: 420,
            q: 2.2,
            attack: 0.006,
            destination: musicGain
        });

        // Yumuşak üst oktav parıltısı (her 4 adımda bir)
        if (stepIdx % 4 === 0) {
            playFilteredOsc(audioCtx, {
                type: 'triangle',
                startFreq: arpFreq * 2,
                endFreq: arpFreq * 2,
                duration: 0.18,
                volume: 0.11,
                filterType: 'lowpass',
                filterStart: 1900,
                filterEnd: 650,
                q: 1.0,
                attack: 0.01,
                destination: musicGain
            });
        }

        // Derin sub-bass nabzı (her 8 adımda yeni akor kökü, 4. adımda oktav geçişi)
        if (stepIdx % 8 === 0 || stepIdx % 8 === 4) {
            const bassFreq = BASS_PATTERN[barIdx] * (stepIdx % 8 === 4 ? 1.0 : 1.0);
            playFilteredOsc(audioCtx, {
                type: 'sine',
                startFreq: bassFreq,
                endFreq: bassFreq,
                duration: 0.48,
                volume: 0.45,
                filterType: 'lowpass',
                filterStart: 280,
                filterEnd: 160,
                q: 0.8,
                attack: 0.018,
                destination: musicGain
            });
        }

        // Hafif mekanik hi-hat darbesi (her 2 adımda bir)
        if (stepIdx % 2 === 1) {
            playNoiseBurst(audioCtx, {
                duration: 0.035,
                volume: 0.06,
                filterType: 'highpass',
                filterStart: 5800,
                filterEnd: 6200,
                q: 1.2,
                destination: musicGain
            });
        }

        musicStep = (musicStep + 1) % ARP_PATTERN.length;
    }

    function startMusicInternal() {
        const ctx = ensureAudioGraph();
        if (!ctx || !musicGain) {
            return;
        }

        if (musicPlaying) {
            return;
        }

        musicPlaying = true;
        musicStep = 0;

        const now = ctx.currentTime;
        musicGain.gain.cancelScheduledValues(now);
        musicGain.gain.setValueAtTime(Math.max(0.0001, musicGain.gain.value), now);
        musicGain.gain.linearRampToValueAtTime(0.085, now + 0.45);

        scheduleMusicStep();
        musicTimerId = window.setInterval(scheduleMusicStep, MUSIC_STEP_MS);
    }

    function stopMusicInternal() {
        if (musicTimerId !== null) {
            window.clearInterval(musicTimerId);
            musicTimerId = null;
        }

        musicPlaying = false;

        if (audioCtx && musicGain) {
            try {
                const now = audioCtx.currentTime;
                musicGain.gain.cancelScheduledValues(now);
                musicGain.gain.setValueAtTime(Math.max(0.0001, musicGain.gain.value), now);
                musicGain.gain.linearRampToValueAtTime(0.0001, now + 0.25);
            } catch (_) {
                // Devre veya audio context kapandıysa yoksay
            }
        }
    }

    return {
        startMusic: function () {
            try {
                if (musicEnabled) {
                    startMusicInternal();
                }
            } catch (_) {
                // Sessizce geç
            }
        },

        stopMusic: function () {
            try {
                stopMusicInternal();
            } catch (_) {
                // Sessizce geç
            }
        },

        setMusicEnabled: function (enabled) {
            musicEnabled = Boolean(enabled);
            try {
                if (musicEnabled) {
                    startMusicInternal();
                } else {
                    stopMusicInternal();
                }
            } catch (_) {
                // Sessizce geç
            }
        },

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
                const ctx = ensureAudioGraph();
                if (!ctx || !cue) {
                    return;
                }

                switch (cue) {
                    case 'hack': {
                        // 3 notalı yükselen siber veri çözme arpeji (sawtooth + triangle + filtre sweep)
                        const notes = [523.25, 659.25, 1046.50];
                        for (let i = 0; i < notes.length; i++) {
                            const off = i * 0.055;
                            playFilteredOsc(ctx, {
                                type: 'sawtooth',
                                startFreq: notes[i],
                                endFreq: notes[i] * 1.03,
                                offset: off,
                                duration: 0.11,
                                volume: 0.065,
                                filterStart: 1200,
                                filterEnd: 4600,
                                q: 2.5
                            });
                            playFilteredOsc(ctx, {
                                type: 'triangle',
                                startFreq: notes[i] * 2,
                                endFreq: notes[i] * 2,
                                offset: off + 0.01,
                                duration: 0.12,
                                volume: 0.055,
                                filterStart: 3200,
                                filterEnd: 5600,
                                q: 1.0
                            });
                        }
                        break;
                    }

                    case 'vpn': {
                        // Uzaysal faz kaydırma / stealth cloak hissi (detuned sine/triangle sweep)
                        playFilteredOsc(ctx, {
                            type: 'sine',
                            startFreq: 260,
                            endFreq: 740,
                            offset: 0.0,
                            duration: 0.28,
                            volume: 0.09,
                            filterStart: 600,
                            filterEnd: 3200,
                            q: 2.0
                        });
                        playFilteredOsc(ctx, {
                            type: 'triangle',
                            startFreq: 263,
                            endFreq: 748,
                            detune: 14,
                            offset: 0.02,
                            duration: 0.26,
                            volume: 0.065,
                            filterType: 'bandpass',
                            filterStart: 900,
                            filterEnd: 2800,
                            q: 3.0
                        });
                        playFilteredOsc(ctx, {
                            type: 'sine',
                            startFreq: 980,
                            endFreq: 1320,
                            offset: 0.12,
                            duration: 0.18,
                            volume: 0.045,
                            filterStart: 2400,
                            filterEnd: 4200
                        });
                        break;
                    }

                    case 'emp': {
                        // Derin sub-bass darbesi (120Hz -> 35Hz) + filtrelenmiş beyaz gürültü elektrik patlaması
                        playFilteredOsc(ctx, {
                            type: 'sine',
                            startFreq: 125,
                            endFreq: 34,
                            offset: 0.0,
                            duration: 0.42,
                            volume: 0.22,
                            filterStart: 420,
                            filterEnd: 90,
                            q: 1.5,
                            attack: 0.005
                        });
                        playFilteredOsc(ctx, {
                            type: 'sawtooth',
                            startFreq: 860,
                            endFreq: 72,
                            offset: 0.0,
                            duration: 0.30,
                            volume: 0.09,
                            filterStart: 3800,
                            filterEnd: 240,
                            q: 3.5
                        });
                        playNoiseBurst(ctx, {
                            offset: 0.01,
                            duration: 0.32,
                            volume: 0.14,
                            filterType: 'bandpass',
                            filterStart: 3600,
                            filterEnd: 320,
                            q: 1.6
                        });
                        break;
                    }

                    case 'alert': {
                        // Gerilimli çift-tonlu siber radar sireni
                        for (let i = 0; i < 2; i++) {
                            const off = i * 0.17;
                            playFilteredOsc(ctx, {
                                type: 'sawtooth',
                                startFreq: 920,
                                endFreq: 610,
                                offset: off,
                                duration: 0.14,
                                volume: 0.075,
                                filterStart: 2600,
                                filterEnd: 900,
                                q: 3.0
                            });
                            playFilteredOsc(ctx, {
                                type: 'sawtooth',
                                startFreq: 920,
                                endFreq: 610,
                                detune: 18,
                                offset: off,
                                duration: 0.14,
                                volume: 0.055,
                                filterStart: 2200,
                                filterEnd: 850,
                                q: 2.5
                            });
                        }
                        break;
                    }

                    case 'exit_open': {
                        // Epik 4 notalı majör synthwave akoru (kilit açılma)
                        const chord = [523.25, 659.25, 783.99, 1046.50];
                        for (let i = 0; i < chord.length; i++) {
                            const off = i * 0.065;
                            playFilteredOsc(ctx, {
                                type: 'triangle',
                                startFreq: chord[i],
                                endFreq: chord[i],
                                offset: off,
                                duration: 0.34,
                                volume: 0.08,
                                filterStart: 1600,
                                filterEnd: 5200,
                                q: 1.2
                            });
                            playFilteredOsc(ctx, {
                                type: 'sawtooth',
                                startFreq: chord[i] * 0.5,
                                endFreq: chord[i] * 0.5,
                                detune: 8,
                                offset: off,
                                duration: 0.32,
                                volume: 0.04,
                                filterStart: 1200,
                                filterEnd: 2800
                            });
                        }
                        break;
                    }

                    case 'win': {
                        // Yükselen cyberpunk zafer fanfarı (harmonik akor dizisi)
                        const fanfare = [
                            { freq: 523.25, off: 0.00, dur: 0.16 },
                            { freq: 659.25, off: 0.11, dur: 0.16 },
                            { freq: 783.99, off: 0.22, dur: 0.18 },
                            { freq: 1046.50, off: 0.34, dur: 0.48 },
                            { freq: 1318.51, off: 0.36, dur: 0.46 }
                        ];
                        for (let i = 0; i < fanfare.length; i++) {
                            const n = fanfare[i];
                            playFilteredOsc(ctx, {
                                type: 'triangle',
                                startFreq: n.freq,
                                endFreq: n.freq,
                                offset: n.off,
                                duration: n.dur,
                                volume: 0.09,
                                filterStart: 2200,
                                filterEnd: 6000
                            });
                            playFilteredOsc(ctx, {
                                type: 'sawtooth',
                                startFreq: n.freq * 0.5,
                                endFreq: n.freq * 0.5,
                                detune: -9,
                                offset: n.off,
                                duration: n.dur,
                                volume: 0.045,
                                filterStart: 1400,
                                filterEnd: 3400
                            });
                        }
                        break;
                    }

                    case 'lose': {
                        // Düşen glitch power-down efekti (pitch drop + distortion hiss)
                        playFilteredOsc(ctx, {
                            type: 'sawtooth',
                            startFreq: 340,
                            endFreq: 58,
                            offset: 0.0,
                            duration: 0.55,
                            volume: 0.11,
                            filterStart: 2400,
                            filterEnd: 180,
                            q: 4.0
                        });
                        playFilteredOsc(ctx, {
                            type: 'square',
                            startFreq: 220,
                            endFreq: 45,
                            detune: -25,
                            offset: 0.08,
                            duration: 0.48,
                            volume: 0.065,
                            filterStart: 1600,
                            filterEnd: 140,
                            q: 2.5
                        });
                        playNoiseBurst(ctx, {
                            offset: 0.04,
                            duration: 0.42,
                            volume: 0.10,
                            filterType: 'bandpass',
                            filterStart: 1400,
                            filterEnd: 220,
                            q: 2.0
                        });
                        break;
                    }

                    default:
                        playFilteredOsc(ctx, {
                            type: 'sine',
                            startFreq: 660,
                            endFreq: 660,
                            offset: 0.0,
                            duration: 0.07,
                            volume: 0.05
                        });
                        break;
                }
            } catch (_) {
                // Web Audio desteklenmiyorsa veya devre dışıysa sessizce geç
            }
        }
    };
})();
