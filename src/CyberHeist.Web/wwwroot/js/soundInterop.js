window.cyberHeistSound = (function () {
    let audioCtx = null;
    let masterGain = null;
    let masterFilter = null;
    let compressor = null;
    let musicGain = null;
    let noiseBuffer = null;

    let uiSoundsEnabled = true;
    let uiSoundsInstalled = false;
    let musicEnabled = true;
    let musicPlaying = false;
    let musicTimerId = null;
    let musicStep = 0;
    let currentTrack = 0;
    let lastStepSoundAt = 0;

    // 3 Seçilebilir Cyberpunk Arka Plan Müziği
    const TRACKS = [
        {
            // 0: Neon Infiltration — 110 BPM gizlilik synthwave (D minör)
            name: 'Neon Infiltration',
            stepMs: 136,
            volume: 0.085,
            arp: [
                146.83, 220.00, 261.63, 293.66, 349.23, 293.66, 261.63, 220.00,
                116.54, 174.61, 220.00, 233.08, 293.66, 233.08, 220.00, 174.61,
                130.81, 196.00, 261.63, 293.66, 329.63, 293.66, 261.63, 196.00,
                110.00, 164.81, 220.00, 261.63, 329.63, 261.63, 220.00, 164.81
            ],
            bass: [73.42, 58.27, 65.41, 55.00],
            style: 'stealth'
        },
        {
            // 1: Quantum Pulse — 122 BPM ritmik cyber-electro (A minör)
            name: 'Quantum Pulse',
            stepMs: 123,
            volume: 0.09,
            arp: [
                220.00, 261.63, 329.63, 392.00, 329.63, 261.63, 440.00, 329.63,
                174.61, 220.00, 261.63, 349.23, 261.63, 220.00, 329.63, 261.63,
                196.00, 246.94, 293.66, 392.00, 293.66, 246.94, 349.23, 293.66,
                164.81, 196.00, 246.94, 329.63, 293.66, 246.94, 220.00, 196.00
            ],
            bass: [55.00, 87.31, 98.00, 82.41],
            style: 'pulse'
        },
        {
            // 2: Citadel Overdrive — 132 BPM tempolu final synth lead + bass (E minör)
            name: 'Citadel Overdrive',
            stepMs: 114,
            volume: 0.092,
            arp: [
                329.63, 392.00, 493.88, 659.25, 493.88, 392.00, 587.33, 493.88,
                261.63, 329.63, 392.00, 523.25, 392.00, 329.63, 493.88, 392.00,
                293.66, 369.99, 440.00, 587.33, 440.00, 369.99, 523.25, 440.00,
                246.94, 293.66, 369.99, 493.88, 587.33, 493.88, 440.00, 369.99
            ],
            bass: [82.41, 65.41, 73.42, 61.74],
            style: 'overdrive'
        }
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
            masterFilter.frequency.setValueAtTime(9600, audioCtx.currentTime);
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
                // Tarayıcı autoplay politikası engellerse sessizce geç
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

    function playKick(ctx, dest, volume) {
        playFilteredOsc(ctx, {
            type: 'sine',
            startFreq: 135,
            endFreq: 42,
            duration: 0.14,
            volume: volume || 0.5,
            filterType: 'lowpass',
            filterStart: 260,
            filterEnd: 90,
            q: 0.9,
            attack: 0.004,
            destination: dest
        });
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const track = TRACKS[currentTrack] || TRACKS[0];
        const stepIdx = musicStep % track.arp.length;
        const barIdx = Math.floor(stepIdx / 8) % track.bass.length;
        const arpFreq = track.arp[stepIdx];
        const bassFreq = track.bass[barIdx];

        if (track.style === 'stealth') {
            // Track 0: Neon Infiltration (110 BPM)
            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: arpFreq,
                endFreq: arpFreq,
                duration: 0.13,
                volume: 0.21,
                filterType: 'lowpass',
                filterStart: 1350,
                filterEnd: 420,
                q: 2.2,
                attack: 0.006,
                destination: musicGain
            });

            if (stepIdx % 4 === 0) {
                playFilteredOsc(audioCtx, {
                    type: 'triangle',
                    startFreq: arpFreq * 2,
                    endFreq: arpFreq * 2,
                    duration: 0.18,
                    volume: 0.10,
                    filterType: 'lowpass',
                    filterStart: 1900,
                    filterEnd: 650,
                    q: 1.0,
                    attack: 0.01,
                    destination: musicGain
                });
            }

            if (stepIdx % 8 === 0 || stepIdx % 8 === 4) {
                playFilteredOsc(audioCtx, {
                    type: 'sine',
                    startFreq: bassFreq,
                    endFreq: bassFreq,
                    duration: 0.48,
                    volume: 0.44,
                    filterType: 'lowpass',
                    filterStart: 280,
                    filterEnd: 150,
                    q: 0.8,
                    attack: 0.018,
                    destination: musicGain
                });
            }

            if (stepIdx % 2 === 1) {
                playNoiseBurst(audioCtx, {
                    duration: 0.032,
                    volume: 0.055,
                    filterType: 'highpass',
                    filterStart: 5800,
                    filterEnd: 6200,
                    q: 1.2,
                    destination: musicGain
                });
            }
        } else if (track.style === 'pulse') {
            // Track 1: Quantum Pulse (122 BPM cyber-electro)
            if (stepIdx % 4 === 0) {
                playKick(audioCtx, musicGain, 0.52);
            }

            // Off-beat octave bass
            const pulseBass = stepIdx % 2 === 0 ? bassFreq : bassFreq * 2;
            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: pulseBass,
                endFreq: pulseBass,
                duration: 0.11,
                volume: 0.24,
                filterType: 'lowpass',
                filterStart: 780,
                filterEnd: 220,
                q: 2.0,
                attack: 0.005,
                destination: musicGain
            });

            // Syncopated electro pluck
            if (stepIdx % 2 === 0 || stepIdx % 8 === 3 || stepIdx % 8 === 7) {
                playFilteredOsc(audioCtx, {
                    type: 'triangle',
                    startFreq: arpFreq,
                    endFreq: arpFreq,
                    duration: 0.11,
                    volume: 0.19,
                    filterType: 'bandpass',
                    filterStart: 2200,
                    filterEnd: 900,
                    q: 1.6,
                    attack: 0.005,
                    destination: musicGain
                });
            }

            // Ritmik hi-hat pulse
            if (stepIdx % 2 === 1) {
                playNoiseBurst(audioCtx, {
                    duration: 0.04,
                    volume: stepIdx % 4 === 3 ? 0.085 : 0.055,
                    filterType: 'highpass',
                    filterStart: 6400,
                    filterEnd: 7200,
                    q: 1.4,
                    destination: musicGain
                });
            }
        } else {
            // Track 2: Citadel Overdrive (132 BPM final synth lead + bass)
            if (stepIdx % 4 === 0) {
                playKick(audioCtx, musicGain, 0.56);
            }

            if (stepIdx % 8 === 4) {
                // Cyber snare clap
                playNoiseBurst(audioCtx, {
                    duration: 0.095,
                    volume: 0.14,
                    filterType: 'bandpass',
                    filterStart: 2400,
                    filterEnd: 1100,
                    q: 1.1,
                    destination: musicGain
                });
            }

            // Driving 16th bass
            const driveBass = stepIdx % 2 === 1 ? bassFreq * 2 : bassFreq;
            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: driveBass,
                endFreq: driveBass,
                duration: 0.095,
                volume: 0.26,
                filterType: 'lowpass',
                filterStart: 980,
                filterEnd: 280,
                q: 2.6,
                attack: 0.004,
                destination: musicGain
            });

            // Tempolu final synth lead
            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: arpFreq,
                endFreq: arpFreq,
                detune: stepIdx % 2 === 0 ? 6 : -6,
                duration: 0.105,
                volume: 0.18,
                filterType: 'lowpass',
                filterStart: 2600,
                filterEnd: 850,
                q: 2.2,
                attack: 0.004,
                destination: musicGain
            });

            if (stepIdx % 2 === 1) {
                playNoiseBurst(audioCtx, {
                    duration: 0.028,
                    volume: 0.065,
                    filterType: 'highpass',
                    filterStart: 7000,
                    filterEnd: 7800,
                    q: 1.3,
                    destination: musicGain
                });
            }
        }

        musicStep = (musicStep + 1) % track.arp.length;
    }

    function startMusicInternal() {
        const ctx = ensureAudioGraph();
        if (!ctx || !musicGain) {
            return;
        }

        const track = TRACKS[currentTrack] || TRACKS[0];

        if (musicTimerId !== null) {
            window.clearInterval(musicTimerId);
            musicTimerId = null;
        }

        musicPlaying = true;
        musicStep = 0;

        const now = ctx.currentTime;
        musicGain.gain.cancelScheduledValues(now);
        musicGain.gain.setValueAtTime(Math.max(0.0001, musicGain.gain.value), now);
        musicGain.gain.linearRampToValueAtTime(track.volume, now + 0.35);

        scheduleMusicStep();
        musicTimerId = window.setInterval(scheduleMusicStep, track.stepMs);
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
                musicGain.gain.linearRampToValueAtTime(0.0001, now + 0.22);
            } catch (_) {
                // Devre veya audio context kapandıysa yoksay
            }
        }
    }

    function playSoundInternal(cue) {
        try {
            const ctx = ensureAudioGraph();
            if (!ctx || !cue) {
                return;
            }

            switch (cue) {
                case 'ui_click': {
                    // Hafif, temiz, fütüristik UI tıklama tıkı
                    playFilteredOsc(ctx, {
                        type: 'triangle',
                        startFreq: 1120,
                        endFreq: 760,
                        duration: 0.042,
                        volume: 0.042,
                        filterStart: 3600,
                        filterEnd: 1400,
                        q: 1.4,
                        attack: 0.003
                    });
                    break;
                }

                case 'mission_start': {
                    // Epik görev başlatma güç yüklemesi
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 75,
                        endFreq: 196,
                        offset: 0.0,
                        duration: 0.36,
                        volume: 0.14,
                        filterStart: 320,
                        filterEnd: 1200,
                        q: 1.5
                    });
                    const chord = [293.66, 440.00, 587.33, 880.00];
                    for (let i = 0; i < chord.length; i++) {
                        playFilteredOsc(ctx, {
                            type: 'triangle',
                            startFreq: chord[i],
                            endFreq: chord[i] * 1.02,
                            offset: 0.05 + i * 0.055,
                            duration: 0.26,
                            volume: 0.068,
                            filterStart: 1400,
                            filterEnd: 4800,
                            q: 1.6
                        });
                    }
                    break;
                }

                case 'step': {
                    // Çok hafif, rahatsız etmeyen mekanik adım tıkı (rate-limited)
                    const nowMs = performance.now();
                    if (nowMs - lastStepSoundAt < 95) {
                        return;
                    }
                    lastStepSoundAt = nowMs;

                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 210,
                        endFreq: 125,
                        duration: 0.028,
                        volume: 0.022,
                        filterStart: 900,
                        filterEnd: 350,
                        q: 0.9,
                        attack: 0.002
                    });
                    break;
                }

                case 'portal': {
                    // Kuantum ışınlanma warp sesi
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 240,
                        endFreq: 1480,
                        offset: 0.0,
                        duration: 0.24,
                        volume: 0.085,
                        filterStart: 900,
                        filterEnd: 5200,
                        q: 2.4
                    });
                    playFilteredOsc(ctx, {
                        type: 'triangle',
                        startFreq: 960,
                        endFreq: 320,
                        detune: 18,
                        offset: 0.06,
                        duration: 0.26,
                        volume: 0.065,
                        filterType: 'bandpass',
                        filterStart: 2800,
                        filterEnd: 750,
                        q: 2.8
                    });
                    break;
                }

                case 'overclock': {
                    // Yükselen turbo hız aşırtma akoru
                    const notes = [440.00, 554.37, 659.25, 880.00, 1108.73];
                    for (let i = 0; i < notes.length; i++) {
                        playFilteredOsc(ctx, {
                            type: 'sawtooth',
                            startFreq: notes[i],
                            endFreq: notes[i] * 1.04,
                            offset: i * 0.042,
                            duration: 0.14,
                            volume: 0.06,
                            filterStart: 1600,
                            filterEnd: 5600,
                            q: 2.2
                        });
                    }
                    break;
                }

                case 'hack': {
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

    function installGlobalUiSoundsInternal() {
        if (uiSoundsInstalled) {
            return;
        }
        uiSoundsInstalled = true;

        document.addEventListener('click', function (ev) {
            if (!uiSoundsEnabled) {
                return;
            }
            const target = ev.target;
            if (!target || typeof target.closest !== 'function') {
                return;
            }
            const interactive = target.closest('button:not(:disabled), a[href], .ch-map-card, [role="button"], .nav-link');
            if (!interactive) {
                return;
            }
            // D-Pad yön tuşları için oyun adım sesi zaten çalar, çift tık olmasın
            if (interactive.classList.contains('cyber-dpad-btn')) {
                return;
            }
            playSoundInternal('ui_click');
        }, { passive: true });
    }

    // Sayfa yüklendiğinde site geneli UI tıklama seslerini otomatik kur
    if (typeof document !== 'undefined') {
        installGlobalUiSoundsInternal();
    }

    return {
        installGlobalUiSounds: function () {
            installGlobalUiSoundsInternal();
        },

        setUiSoundsEnabled: function (enabled) {
            uiSoundsEnabled = Boolean(enabled);
        },

        setMusicTrack: function (index) {
            const normalized = ((Number(index) || 0) % TRACKS.length + TRACKS.length) % TRACKS.length;
            currentTrack = normalized;
            try {
                if (musicPlaying && musicEnabled) {
                    startMusicInternal();
                }
            } catch (_) {
                // Sessizce geç
            }
        },

        getMusicTrack: function () {
            return currentTrack;
        },

        getMusicTrackName: function (index) {
            const idx = index === undefined ? currentTrack : ((Number(index) || 0) % TRACKS.length + TRACKS.length) % TRACKS.length;
            return TRACKS[idx].name;
        },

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
                playSoundInternal(cues[i]);
            }
        },

        playSound: function (cue) {
            playSoundInternal(cue);
        }
    };
})();
