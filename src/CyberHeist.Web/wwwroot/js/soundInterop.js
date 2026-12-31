window.cyberHeistSound = (function () {
    const STORAGE_AMBIENT = 'ch_audio_ambient';
    const STORAGE_SFX = 'ch_audio_sfx';
    const STORAGE_TRACK = 'ch_audio_track';

    let audioCtx = null;
    let masterGain = null;
    let masterFilter = null;
    let compressor = null;
    let musicGain = null;
    let reverbNode = null;
    let reverbSend = null;
    let reverbFilter = null;
    let noiseBuffer = null;

    let uiSoundsEnabled = readBoolStorage(STORAGE_SFX, true);
    let musicEnabled = readBoolStorage(STORAGE_AMBIENT, true);
    let currentTrack = readTrackStorage();

    let globalListenersInstalled = false;
    let musicPlaying = false;
    let musicTimerId = null;
    let musicStep = 0;
    let activeDroneNodes = [];
    let lastStepSoundAt = 0;

    // 3 Olgun, Karanlık Gerilim / Hacker Arka Plan Teması
    const TRACKS = [
        {
            name: 'Karanlık Sunucu Odası',
            stepMs: 968, // 62 BPM kalp atışı alt bas döngüsü
            volume: 0.24,
            style: 'server_room'
        },
        {
            name: 'Blackout Protokolü',
            stepMs: 480, // Karanlık sinematik gizli sızma ostinato
            volume: 0.22,
            style: 'blackout'
        },
        {
            name: 'Kırmızı Alarm',
            stepMs: 268, // ~112 BPM derin endüstriyel nabız + minör-ikili gerilim
            volume: 0.23,
            style: 'red_alert'
        }
    ];

    function readBoolStorage(key, fallback) {
        try {
            const raw = window.localStorage.getItem(key);
            if (raw === null) {
                return fallback;
            }
            return raw === '1' || raw === 'true';
        } catch (_) {
            return fallback;
        }
    }

    function readTrackStorage() {
        try {
            const raw = window.localStorage.getItem(STORAGE_TRACK);
            const parsed = Number(raw);
            if (Number.isInteger(parsed) && parsed >= 0 && parsed < 3) {
                return parsed;
            }
        } catch (_) {
            // Yoksay
        }
        return 0;
    }

    function persistPrefs() {
        try {
            window.localStorage.setItem(STORAGE_AMBIENT, musicEnabled ? '1' : '0');
            window.localStorage.setItem(STORAGE_SFX, uiSoundsEnabled ? '1' : '0');
            window.localStorage.setItem(STORAGE_TRACK, String(currentTrack));
        } catch (_) {
            // Gizli mod vb. durumlarda yoksay
        }
    }

    function buildDarkReverbImpulse(ctx) {
        const sampleRate = ctx.sampleRate || 44100;
        const seconds = 2.4;
        const length = Math.floor(sampleRate * seconds);
        const impulse = ctx.createBuffer(2, length, sampleRate);

        for (let ch = 0; ch < 2; ch++) {
            const data = impulse.getChannelData(ch);
            let lp = 0;
            for (let i = 0; i < length; i++) {
                const t = i / length;
                const decay = Math.pow(1 - t, 2.75);
                const white = Math.random() * 2 - 1;
                // Tek kutuplu alçak geçiren yumuşatma — soğuk, derin veri merkezi yankısı
                lp = lp * 0.86 + white * 0.14;
                data[i] = lp * decay * 0.9;
            }
        }
        return impulse;
    }

    function ensureAudioGraph() {
        if (!audioCtx) {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (!Ctx) {
                return null;
            }

            audioCtx = new Ctx();

            masterGain = audioCtx.createGain();
            masterGain.gain.setValueAtTime(0.88, audioCtx.currentTime);

            // Karanlık, olgun ton profili — tiz cızırtıları keser
            masterFilter = audioCtx.createBiquadFilter();
            masterFilter.type = 'lowpass';
            masterFilter.frequency.setValueAtTime(5200, audioCtx.currentTime);
            masterFilter.Q.setValueAtTime(0.55, audioCtx.currentTime);

            compressor = audioCtx.createDynamicsCompressor();
            compressor.threshold.setValueAtTime(-18, audioCtx.currentTime);
            compressor.knee.setValueAtTime(20, audioCtx.currentTime);
            compressor.ratio.setValueAtTime(4.5, audioCtx.currentTime);
            compressor.attack.setValueAtTime(0.006, audioCtx.currentTime);
            compressor.release.setValueAtTime(0.18, audioCtx.currentTime);

            // Prosedürel Karanlık Yankı (ConvolverNode Reverb)
            reverbSend = audioCtx.createGain();
            reverbSend.gain.setValueAtTime(0.55, audioCtx.currentTime);

            reverbNode = audioCtx.createConvolver();
            reverbNode.buffer = buildDarkReverbImpulse(audioCtx);

            reverbFilter = audioCtx.createBiquadFilter();
            reverbFilter.type = 'lowpass';
            reverbFilter.frequency.setValueAtTime(1650, audioCtx.currentTime);
            reverbFilter.Q.setValueAtTime(0.6, audioCtx.currentTime);

            reverbSend.connect(reverbNode);
            reverbNode.connect(reverbFilter);
            reverbFilter.connect(masterGain);

            musicGain = audioCtx.createGain();
            musicGain.gain.setValueAtTime(0.0001, audioCtx.currentTime);
            musicGain.connect(masterGain);

            masterGain.connect(masterFilter);
            masterFilter.connect(compressor);
            compressor.connect(audioCtx.destination);

            const sampleRate = audioCtx.sampleRate || 44100;
            const bufferLen = Math.floor(sampleRate * 1.0);
            noiseBuffer = audioCtx.createBuffer(1, bufferLen, sampleRate);
            const data = noiseBuffer.getChannelData(0);
            for (let i = 0; i < bufferLen; i++) {
                data[i] = Math.random() * 2 - 1;
            }
        }

        if (audioCtx.state === 'suspended') {
            audioCtx.resume().catch(function () {
                // Autoplay politikası nedeniyle bekliyorsa sessizce geç
            });
        }

        return audioCtx;
    }

    function playFilteredOsc(ctx, opts) {
        const now = ctx.currentTime + (opts.offset || 0);
        const dur = opts.duration || 0.2;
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
        filter.frequency.setValueAtTime(opts.filterStart || 1400, now);
        if (opts.filterEnd && opts.filterEnd !== opts.filterStart) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(45, opts.filterEnd), now + dur);
        }
        filter.Q.setValueAtTime(opts.q || 1.1, now);

        const attack = Math.min(opts.attack || 0.012, dur * 0.45);
        const vol = opts.volume || 0.08;
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(vol, now + attack);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);

        osc.connect(filter);
        filter.connect(gain);
        gain.connect(opts.destination || masterGain);

        if (opts.reverb && reverbSend) {
            const wet = ctx.createGain();
            wet.gain.setValueAtTime(opts.reverb, now);
            gain.connect(wet);
            wet.connect(reverbSend);
        }

        osc.start(now);
        osc.stop(now + dur + 0.04);
    }

    function playNoiseBurst(ctx, opts) {
        if (!noiseBuffer) {
            return;
        }
        const now = ctx.currentTime + (opts.offset || 0);
        const dur = opts.duration || 0.16;
        const src = ctx.createBufferSource();
        src.buffer = noiseBuffer;

        const filter = ctx.createBiquadFilter();
        filter.type = opts.filterType || 'bandpass';
        filter.frequency.setValueAtTime(opts.filterStart || 800, now);
        if (opts.filterEnd && opts.filterEnd !== opts.filterStart) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(60, opts.filterEnd), now + dur);
        }
        filter.Q.setValueAtTime(opts.q || 1.4, now);

        const attack = Math.min(opts.attack || 0.006, dur * 0.4);
        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(opts.volume || 0.07, now + attack);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);

        src.connect(filter);
        filter.connect(gain);
        gain.connect(opts.destination || masterGain);

        if (opts.reverb && reverbSend) {
            const wet = ctx.createGain();
            wet.gain.setValueAtTime(opts.reverb, now);
            gain.connect(wet);
            wet.connect(reverbSend);
        }

        src.start(now);
        src.stop(now + dur + 0.03);
    }

    function stopActiveDrones() {
        for (let i = 0; i < activeDroneNodes.length; i++) {
            const node = activeDroneNodes[i];
            try {
                if (typeof node.stop === 'function') {
                    node.stop();
                }
                if (typeof node.disconnect === 'function') {
                    node.disconnect();
                }
            } catch (_) {
                // Zaten durdurulmuş olabilir
            }
        }
        activeDroneNodes = [];
    }

    function startTrackDrone(ctx, style) {
        stopActiveDrones();

        const now = ctx.currentTime;
        const droneFilter = ctx.createBiquadFilter();
        droneFilter.type = 'lowpass';

        const lfo = ctx.createOscillator();
        const lfoGain = ctx.createGain();
        const droneGain = ctx.createGain();
        const droneWet = ctx.createGain();

        let oscSpecs = [];
        if (style === 'server_room') {
            // 0: 38Hz / 57Hz detuned sub-bass drone + yavaş LFO'lu 160Hz low-pass
            droneFilter.frequency.setValueAtTime(160, now);
            droneFilter.Q.setValueAtTime(1.8, now);
            lfo.frequency.setValueAtTime(0.11, now);
            lfoGain.gain.setValueAtTime(48, now);
            droneGain.gain.setValueAtTime(0.32, now);
            droneWet.gain.setValueAtTime(0.45, now);
            oscSpecs = [
                { type: 'sine', freq: 38.0, detune: 0, gain: 0.65 },
                { type: 'sawtooth', freq: 57.0, detune: -7, gain: 0.24 },
                { type: 'triangle', freq: 38.25, detune: 5, gain: 0.30 }
            ];
        } else if (style === 'blackout') {
            // 1: Soğuk derin karanlık sunucu katmanı (C1 / G1)
            droneFilter.frequency.setValueAtTime(140, now);
            droneFilter.Q.setValueAtTime(1.5, now);
            lfo.frequency.setValueAtTime(0.08, now);
            lfoGain.gain.setValueAtTime(42, now);
            droneGain.gain.setValueAtTime(0.28, now);
            droneWet.gain.setValueAtTime(0.55, now);
            oscSpecs = [
                { type: 'sine', freq: 32.70, detune: 0, gain: 0.68 },
                { type: 'sawtooth', freq: 49.00, detune: -9, gain: 0.22 },
                { type: 'triangle', freq: 65.41, detune: 6, gain: 0.18 }
            ];
        } else {
            // 2: Kırmızı Alarm — gergin minör-ikili (55Hz A1 + 58.27Hz Bb1) gerilim drone'u
            droneFilter.frequency.setValueAtTime(195, now);
            droneFilter.Q.setValueAtTime(2.6, now);
            lfo.frequency.setValueAtTime(0.19, now);
            lfoGain.gain.setValueAtTime(68, now);
            droneGain.gain.setValueAtTime(0.30, now);
            droneWet.gain.setValueAtTime(0.48, now);
            oscSpecs = [
                { type: 'sawtooth', freq: 55.00, detune: -5, gain: 0.42 },
                { type: 'sawtooth', freq: 58.27, detune: 6, gain: 0.34 },
                { type: 'sine', freq: 27.50, detune: 0, gain: 0.55 }
            ];
        }

        lfo.type = 'sine';
        lfo.connect(lfoGain);
        lfoGain.connect(droneFilter.frequency);

        droneFilter.connect(droneGain);
        droneGain.connect(musicGain);
        if (reverbSend) {
            droneGain.connect(droneWet);
            droneWet.connect(reverbSend);
        }

        activeDroneNodes.push(droneFilter, lfo, lfoGain, droneGain, droneWet);

        for (let i = 0; i < oscSpecs.length; i++) {
            const spec = oscSpecs[i];
            const osc = ctx.createOscillator();
            const g = ctx.createGain();
            osc.type = spec.type;
            osc.frequency.setValueAtTime(spec.freq, now);
            osc.detune.setValueAtTime(spec.detune, now);
            g.gain.setValueAtTime(spec.gain, now);
            osc.connect(g);
            g.connect(droneFilter);
            osc.start(now);
            activeDroneNodes.push(osc, g);
        }

        lfo.start(now);
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const track = TRACKS[currentTrack] || TRACKS[0];
        const step = musicStep;

        if (track.style === 'server_room') {
            // 62 BPM derin kalp atışı alt bas (lub-dub)
            playFilteredOsc(audioCtx, {
                type: 'sine',
                startFreq: 54,
                endFreq: 30,
                offset: 0.0,
                duration: 0.22,
                volume: 0.52,
                filterStart: 130,
                filterEnd: 60,
                q: 0.9,
                attack: 0.012,
                destination: musicGain,
                reverb: 0.16
            });
            playFilteredOsc(audioCtx, {
                type: 'sine',
                startFreq: 46,
                endFreq: 26,
                offset: 0.25,
                duration: 0.20,
                volume: 0.36,
                filterStart: 115,
                filterEnd: 55,
                q: 0.9,
                attack: 0.012,
                destination: musicGain,
                reverb: 0.14
            });

            // Uzaktan gelen yankılı karanlık radar/sonar tınısı (her 6 vuruşta bir)
            if (step % 6 === 2) {
                const sonarFreq = step % 12 === 2 ? 392.0 : 311.13;
                playFilteredOsc(audioCtx, {
                    type: 'sine',
                    startFreq: sonarFreq,
                    endFreq: sonarFreq * 0.985,
                    offset: 0.08,
                    duration: 0.65,
                    volume: 0.085,
                    filterStart: 720,
                    filterEnd: 280,
                    q: 2.2,
                    attack: 0.018,
                    destination: musicGain,
                    reverb: 0.85
                });
            }

            // Çok hafif derin sunucu soğutma havalandırma fısıltısı
            if (step % 8 === 0) {
                playNoiseBurst(audioCtx, {
                    duration: 0.9,
                    volume: 0.032,
                    filterType: 'lowpass',
                    filterStart: 280,
                    filterEnd: 140,
                    q: 0.7,
                    attack: 0.28,
                    destination: musicGain,
                    reverb: 0.4
                });
            }
        } else if (track.style === 'blackout') {
            // Karanlık sinematik minör bas ostinato (C minör / Phrygian gerilim)
            const bassSeq = [65.41, 65.41, 61.74, 58.27, 49.00, 49.00, 51.91, 43.65];
            const bassFreq = bassSeq[step % bassSeq.length];

            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: bassFreq,
                endFreq: bassFreq * 0.99,
                duration: 0.36,
                volume: step % 2 === 0 ? 0.30 : 0.20,
                filterStart: 230,
                filterEnd: 95,
                q: 2.0,
                attack: 0.018,
                destination: musicGain,
                reverb: 0.32
            });

            // Soğuk atmosferik pad şişmeleri (her 8 adımda bir)
            if (step % 8 === 0) {
                const padChord = step % 16 === 0
                    ? [130.81, 155.56, 196.00]
                    : [116.54, 146.83, 174.61];
                for (let i = 0; i < padChord.length; i++) {
                    playFilteredOsc(audioCtx, {
                        type: 'triangle',
                        startFreq: padChord[i],
                        endFreq: padChord[i] * 0.995,
                        detune: i === 1 ? -8 : 6,
                        duration: 2.6,
                        volume: 0.075,
                        filterStart: 420,
                        filterEnd: 180,
                        q: 1.0,
                        attack: 0.85,
                        destination: musicGain,
                        reverb: 0.78
                    });
                }
            }

            // Hafif dijital statik fısıltısı
            if (step % 4 === 3) {
                playNoiseBurst(audioCtx, {
                    duration: 0.14,
                    volume: 0.035,
                    filterType: 'bandpass',
                    filterStart: 1350,
                    filterEnd: 780,
                    q: 3.5,
                    attack: 0.02,
                    destination: musicGain,
                    reverb: 0.45
                });
            }
        } else {
            // Kırmızı Alarm — derin endüstriyel nabızlı karanlık bas
            const industrialSeq = [55.00, 55.00, 58.27, 55.00, 55.00, 51.91, 58.27, 49.00];
            const freq = industrialSeq[step % industrialSeq.length];

            playFilteredOsc(audioCtx, {
                type: 'sawtooth',
                startFreq: freq,
                endFreq: freq * 0.96,
                duration: 0.21,
                volume: step % 2 === 0 ? 0.36 : 0.22,
                filterStart: step % 4 === 0 ? 340 : 210,
                filterEnd: 90,
                q: 2.8,
                attack: 0.008,
                destination: musicGain,
                reverb: 0.25
            });

            // Derin endüstriyel mekanik darbe
            if (step % 4 === 0) {
                playFilteredOsc(audioCtx, {
                    type: 'sine',
                    startFreq: 92,
                    endFreq: 32,
                    duration: 0.19,
                    volume: 0.44,
                    filterStart: 180,
                    filterEnd: 65,
                    q: 1.0,
                    attack: 0.005,
                    destination: musicGain,
                    reverb: 0.22
                });
            }

            // Uzaktan gelen boğuk metalik gerilim darbesi
            if (step % 8 === 4) {
                playNoiseBurst(audioCtx, {
                    duration: 0.18,
                    volume: 0.09,
                    filterType: 'bandpass',
                    filterStart: 620,
                    filterEnd: 240,
                    q: 2.4,
                    attack: 0.005,
                    destination: musicGain,
                    reverb: 0.65
                });
            }
        }

        musicStep = (musicStep + 1) % 64;
    }

    function startMusicInternal(fadeSeconds) {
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

        startTrackDrone(ctx, track.style);

        const now = ctx.currentTime;
        const ramp = typeof fadeSeconds === 'number' ? fadeSeconds : 1.1;
        musicGain.gain.cancelScheduledValues(now);
        musicGain.gain.setValueAtTime(Math.max(0.0001, musicGain.gain.value), now);
        musicGain.gain.linearRampToValueAtTime(track.volume, now + ramp);

        scheduleMusicStep();
        musicTimerId = window.setInterval(scheduleMusicStep, track.stepMs);
        syncNavAudioUi();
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
                musicGain.gain.linearRampToValueAtTime(0.0001, now + 0.35);
            } catch (_) {
                // Yoksay
            }
        }

        window.setTimeout(function () {
            if (!musicPlaying) {
                stopActiveDrones();
            }
        }, 380);

        syncNavAudioUi();
    }

    function playSoundInternal(cue) {
        try {
            const ctx = ensureAudioGraph();
            if (!ctx || !cue) {
                return;
            }

            switch (cue) {
                case 'ui_click': {
                    // Tok, düşük frekanslı mekanik siber şalter tıkı (asla tiz bip değil)
                    playNoiseBurst(ctx, {
                        duration: 0.022,
                        volume: 0.065,
                        filterType: 'bandpass',
                        filterStart: 880,
                        filterEnd: 420,
                        q: 2.2,
                        attack: 0.002,
                        reverb: 0.14
                    });
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 132,
                        endFreq: 64,
                        duration: 0.042,
                        volume: 0.095,
                        filterStart: 320,
                        filterEnd: 110,
                        q: 0.9,
                        attack: 0.002,
                        reverb: 0.12
                    });
                    break;
                }

                case 'mission_start': {
                    // Derin sinematik sub-bass düşüşü (95Hz -> 32Hz) + metalik kilit açılma sesi
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 95,
                        endFreq: 32,
                        offset: 0.0,
                        duration: 0.85,
                        volume: 0.28,
                        filterStart: 220,
                        filterEnd: 75,
                        q: 1.0,
                        attack: 0.015,
                        reverb: 0.45
                    });
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 142,
                        endFreq: 54,
                        offset: 0.02,
                        duration: 0.52,
                        volume: 0.09,
                        filterStart: 540,
                        filterEnd: 140,
                        q: 2.2,
                        attack: 0.01,
                        reverb: 0.55
                    });
                    // Metalik kilit darbesi
                    playNoiseBurst(ctx, {
                        offset: 0.04,
                        duration: 0.085,
                        volume: 0.11,
                        filterType: 'bandpass',
                        filterStart: 1200,
                        filterEnd: 480,
                        q: 3.2,
                        attack: 0.003,
                        reverb: 0.55
                    });
                    playFilteredOsc(ctx, {
                        type: 'triangle',
                        startFreq: 196,
                        endFreq: 146.83,
                        offset: 0.12,
                        duration: 0.36,
                        volume: 0.075,
                        filterStart: 620,
                        filterEnd: 240,
                        q: 1.4,
                        reverb: 0.65
                    });
                    break;
                }

                case 'step': {
                    // Çok yumuşak, boğuk, yankılı gizli ayak sesi darbesi
                    const nowMs = performance.now();
                    if (nowMs - lastStepSoundAt < 110) {
                        return;
                    }
                    lastStepSoundAt = nowMs;

                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 78,
                        endFreq: 42,
                        duration: 0.048,
                        volume: 0.045,
                        filterStart: 180,
                        filterEnd: 85,
                        q: 0.8,
                        attack: 0.004,
                        reverb: 0.25
                    });
                    playNoiseBurst(ctx, {
                        duration: 0.035,
                        volume: 0.025,
                        filterType: 'lowpass',
                        filterStart: 260,
                        filterEnd: 120,
                        q: 0.9,
                        attack: 0.004,
                        reverb: 0.22
                    });
                    break;
                }

                case 'hack': {
                    // Gerçekçi dijital şifre çözme veri akışı + koyu minör onay tınısı
                    const clickFreqs = [340, 420, 310, 480];
                    for (let i = 0; i < clickFreqs.length; i++) {
                        playNoiseBurst(ctx, {
                            offset: i * 0.042,
                            duration: 0.024,
                            volume: 0.055,
                            filterType: 'bandpass',
                            filterStart: clickFreqs[i] * 2.1,
                            filterEnd: clickFreqs[i],
                            q: 3.4,
                            attack: 0.002,
                            reverb: 0.22
                        });
                    }
                    // Koyu minör onay tınısı (D minör)
                    const confirmNotes = [146.83, 174.61, 220.00];
                    for (let i = 0; i < confirmNotes.length; i++) {
                        playFilteredOsc(ctx, {
                            type: 'triangle',
                            startFreq: confirmNotes[i],
                            endFreq: confirmNotes[i],
                            offset: 0.16 + i * 0.03,
                            duration: 0.34,
                            volume: 0.075,
                            filterStart: 680,
                            filterEnd: 260,
                            q: 1.2,
                            attack: 0.015,
                            reverb: 0.62
                        });
                    }
                    break;
                }

                case 'vpn': {
                    // Derin faz kaydırmalı gizlilik perdesi (dark stealth cloak whoosh)
                    playNoiseBurst(ctx, {
                        offset: 0.0,
                        duration: 0.44,
                        volume: 0.095,
                        filterType: 'lowpass',
                        filterStart: 1050,
                        filterEnd: 170,
                        q: 1.8,
                        attack: 0.08,
                        reverb: 0.72
                    });
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 165,
                        endFreq: 82,
                        offset: 0.0,
                        duration: 0.46,
                        volume: 0.11,
                        filterStart: 420,
                        filterEnd: 150,
                        q: 1.5,
                        attack: 0.05,
                        reverb: 0.68
                    });
                    playFilteredOsc(ctx, {
                        type: 'triangle',
                        startFreq: 168,
                        endFreq: 84,
                        detune: -14,
                        offset: 0.03,
                        duration: 0.44,
                        volume: 0.07,
                        filterType: 'bandpass',
                        filterStart: 480,
                        filterEnd: 190,
                        q: 2.5,
                        attack: 0.06,
                        reverb: 0.75
                    });
                    break;
                }

                case 'emp': {
                    // Sinematik derin sub-bass şok dalgası + yüksek voltaj elektrik arkı
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 118,
                        endFreq: 24,
                        offset: 0.0,
                        duration: 0.68,
                        volume: 0.32,
                        filterStart: 280,
                        filterEnd: 65,
                        q: 1.2,
                        attack: 0.006,
                        reverb: 0.55
                    });
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 380,
                        endFreq: 42,
                        offset: 0.0,
                        duration: 0.42,
                        volume: 0.11,
                        filterStart: 1600,
                        filterEnd: 180,
                        q: 3.0,
                        attack: 0.004,
                        reverb: 0.60
                    });
                    playNoiseBurst(ctx, {
                        offset: 0.01,
                        duration: 0.38,
                        volume: 0.16,
                        filterType: 'bandpass',
                        filterStart: 2400,
                        filterEnd: 260,
                        q: 2.0,
                        attack: 0.004,
                        reverb: 0.62
                    });
                    break;
                }

                case 'alert': {
                    // Tüyler ürpertici düşük tonlu alarm/foghorn şişmesi + gergin sonar pinging
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 73.42,
                        endFreq: 70.0,
                        offset: 0.0,
                        duration: 0.72,
                        volume: 0.13,
                        filterStart: 220,
                        filterEnd: 520,
                        q: 2.6,
                        attack: 0.12,
                        reverb: 0.78
                    });
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 77.78, // minör-ikili disonans
                        endFreq: 74.5,
                        detune: 9,
                        offset: 0.02,
                        duration: 0.70,
                        volume: 0.11,
                        filterStart: 210,
                        filterEnd: 480,
                        q: 2.4,
                        attack: 0.14,
                        reverb: 0.80
                    });
                    // Gergin yankılı sonar ping
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 523.25,
                        endFreq: 512.0,
                        offset: 0.06,
                        duration: 0.38,
                        volume: 0.065,
                        filterStart: 900,
                        filterEnd: 340,
                        q: 2.0,
                        attack: 0.008,
                        reverb: 0.88
                    });
                    break;
                }

                case 'portal': {
                    // Derin kuantum vakum / ışınlanma dalgası
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 62,
                        endFreq: 240,
                        offset: 0.0,
                        duration: 0.22,
                        volume: 0.14,
                        filterStart: 280,
                        filterEnd: 920,
                        q: 2.2,
                        attack: 0.04,
                        reverb: 0.65
                    });
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 240,
                        endFreq: 48,
                        offset: 0.18,
                        duration: 0.36,
                        volume: 0.15,
                        filterStart: 880,
                        filterEnd: 140,
                        q: 2.0,
                        attack: 0.01,
                        reverb: 0.75
                    });
                    playNoiseBurst(ctx, {
                        offset: 0.04,
                        duration: 0.34,
                        volume: 0.085,
                        filterType: 'bandpass',
                        filterStart: 320,
                        filterEnd: 1100,
                        q: 2.6,
                        attack: 0.06,
                        reverb: 0.72
                    });
                    break;
                }

                case 'overclock': {
                    // Ağır güç çekirdeği hızlanma uğultusu
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 55,
                        endFreq: 165,
                        offset: 0.0,
                        duration: 0.48,
                        volume: 0.12,
                        filterStart: 240,
                        filterEnd: 1100,
                        q: 2.4,
                        attack: 0.06,
                        reverb: 0.50
                    });
                    playFilteredOsc(ctx, {
                        type: 'triangle',
                        startFreq: 110,
                        endFreq: 330,
                        detune: 10,
                        offset: 0.04,
                        duration: 0.44,
                        volume: 0.085,
                        filterStart: 360,
                        filterEnd: 1400,
                        q: 1.8,
                        attack: 0.06,
                        reverb: 0.55
                    });
                    break;
                }

                case 'exit_open': {
                    // Ağır metalik kasa kilidi açılma darbesi + karanlık çözülen akor
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 96,
                        endFreq: 34,
                        offset: 0.0,
                        duration: 0.34,
                        volume: 0.22,
                        filterStart: 240,
                        filterEnd: 80,
                        q: 1.1,
                        attack: 0.005,
                        reverb: 0.52
                    });
                    playNoiseBurst(ctx, {
                        offset: 0.02,
                        duration: 0.09,
                        volume: 0.11,
                        filterType: 'bandpass',
                        filterStart: 950,
                        filterEnd: 380,
                        q: 3.0,
                        attack: 0.003,
                        reverb: 0.58
                    });
                    const chord = [110.00, 164.81, 220.00, 261.63];
                    for (let i = 0; i < chord.length; i++) {
                        playFilteredOsc(ctx, {
                            type: 'triangle',
                            startFreq: chord[i],
                            endFreq: chord[i],
                            offset: 0.12 + i * 0.06,
                            duration: 0.68,
                            volume: 0.078,
                            filterStart: 780,
                            filterEnd: 280,
                            q: 1.2,
                            attack: 0.04,
                            reverb: 0.78
                        });
                    }
                    break;
                }

                case 'win': {
                    // Atmosferik karanlık sinematik zafer akoru (A minör 9)
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 55.00,
                        endFreq: 55.00,
                        offset: 0.0,
                        duration: 1.35,
                        volume: 0.22,
                        filterStart: 180,
                        filterEnd: 95,
                        q: 0.9,
                        attack: 0.08,
                        reverb: 0.65
                    });
                    const chord = [110.00, 164.81, 220.00, 246.94, 329.63];
                    for (let i = 0; i < chord.length; i++) {
                        playFilteredOsc(ctx, {
                            type: 'triangle',
                            startFreq: chord[i],
                            endFreq: chord[i],
                            detune: i % 2 === 0 ? -5 : 5,
                            offset: 0.06 + i * 0.09,
                            duration: 1.15,
                            volume: 0.075,
                            filterStart: 920,
                            filterEnd: 340,
                            q: 1.2,
                            attack: 0.09,
                            reverb: 0.85
                        });
                    }
                    break;
                }

                case 'lose': {
                    // Ani güç kesilmesi / sistem çöküşü (derin pitch çöküşü + statik sönümlenme)
                    playFilteredOsc(ctx, {
                        type: 'sawtooth',
                        startFreq: 162,
                        endFreq: 24,
                        offset: 0.0,
                        duration: 0.88,
                        volume: 0.18,
                        filterStart: 980,
                        filterEnd: 85,
                        q: 2.8,
                        attack: 0.008,
                        reverb: 0.65
                    });
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 110,
                        endFreq: 22,
                        offset: 0.04,
                        duration: 0.92,
                        volume: 0.24,
                        filterStart: 320,
                        filterEnd: 60,
                        q: 1.2,
                        attack: 0.01,
                        reverb: 0.60
                    });
                    playNoiseBurst(ctx, {
                        offset: 0.02,
                        duration: 0.72,
                        volume: 0.12,
                        filterType: 'lowpass',
                        filterStart: 1200,
                        filterEnd: 120,
                        q: 1.6,
                        attack: 0.01,
                        reverb: 0.70
                    });
                    break;
                }

                default: {
                    playFilteredOsc(ctx, {
                        type: 'sine',
                        startFreq: 140,
                        endFreq: 80,
                        duration: 0.06,
                        volume: 0.06,
                        filterStart: 360,
                        filterEnd: 140,
                        reverb: 0.2
                    });
                    break;
                }
            }
        } catch (_) {
            // Web Audio desteklenmiyorsa veya devre dışıysa sessizce geç
        }
    }

    function syncNavAudioUi() {
        if (typeof document === 'undefined') {
            return;
        }

        const track = TRACKS[currentTrack] || TRACKS[0];

        const ambientButtons = document.querySelectorAll('[data-ch-audio-action="toggle-ambient"]');
        for (let i = 0; i < ambientButtons.length; i++) {
            const btn = ambientButtons[i];
            btn.setAttribute('aria-pressed', musicEnabled ? 'true' : 'false');
            btn.classList.toggle('ch-nav-audio-active', musicEnabled);
            btn.title = musicEnabled
                ? 'Atmosfer açık (' + track.name + ') — kapatmak için tıkla'
                : 'Karanlık veri merkezi atmosferini aç';
            const label = btn.querySelector('[data-ch-audio-ambient-label]');
            if (label) {
                label.textContent = musicEnabled ? '🎧 Atmosfer' : '🔇 Atmosfer';
            }
        }

        const trackButtons = document.querySelectorAll('[data-ch-audio-action="cycle-track"]');
        for (let i = 0; i < trackButtons.length; i++) {
            const btn = trackButtons[i];
            btn.title = 'Tema değiştir: ' + track.name;
            btn.classList.toggle('ch-nav-audio-active', musicEnabled);
            const label = btn.querySelector('[data-ch-audio-track-label]');
            if (label) {
                label.textContent = '⏭ ' + (currentTrack + 1) + '/' + TRACKS.length;
            }
        }

        const sfxButtons = document.querySelectorAll('[data-ch-audio-action="toggle-sfx"]');
        for (let i = 0; i < sfxButtons.length; i++) {
            const btn = sfxButtons[i];
            btn.setAttribute('aria-pressed', uiSoundsEnabled ? 'true' : 'false');
            btn.classList.toggle('ch-nav-sfx-active', uiSoundsEnabled);
            btn.title = uiSoundsEnabled ? 'Ses efektlerini kapat' : 'Ses efektlerini aç';
            const label = btn.querySelector('[data-ch-audio-sfx-label]');
            if (label) {
                label.textContent = uiSoundsEnabled ? '🔊' : '🔇';
            }
        }
    }

    function tryAutoStartAmbient() {
        if (musicEnabled && !musicPlaying) {
            startMusicInternal(1.6);
        }
    }

    function installGlobalListenersInternal() {
        if (globalListenersInstalled) {
            return;
        }
        globalListenersInstalled = true;

        // İlk kullanıcı etkileşiminde (tarayıcı autoplay politikasına uyumlu) site geneli karanlık atmosferi yumuşak fade-in ile başlat
        const onFirstGesture = function () {
            tryAutoStartAmbient();
        };
        document.addEventListener('pointerdown', onFirstGesture, { passive: true });
        document.addEventListener('keydown', onFirstGesture, { passive: true });

        document.addEventListener('click', function (ev) {
            const target = ev.target;
            if (!target || typeof target.closest !== 'function') {
                return;
            }

            // NavMenu atmosfer / tema / efekt kontrolleri
            const audioBtn = target.closest('[data-ch-audio-action]');
            if (audioBtn) {
                const action = audioBtn.getAttribute('data-ch-audio-action');
                if (action === 'toggle-ambient') {
                    musicEnabled = !musicEnabled;
                    persistPrefs();
                    if (musicEnabled) {
                        startMusicInternal(0.9);
                    } else {
                        stopMusicInternal();
                    }
                    if (uiSoundsEnabled) {
                        playSoundInternal('ui_click');
                    }
                    return;
                }
                if (action === 'cycle-track') {
                    currentTrack = (currentTrack + 1) % TRACKS.length;
                    musicEnabled = true;
                    persistPrefs();
                    startMusicInternal(0.7);
                    if (uiSoundsEnabled) {
                        playSoundInternal('ui_click');
                    }
                    return;
                }
                if (action === 'toggle-sfx') {
                    uiSoundsEnabled = !uiSoundsEnabled;
                    persistPrefs();
                    syncNavAudioUi();
                    if (uiSoundsEnabled) {
                        playSoundInternal('ui_click');
                    }
                    return;
                }
            }

            if (!uiSoundsEnabled) {
                return;
            }

            const interactive = target.closest('button:not(:disabled), a[href], .ch-map-card, .ch-card, [role="button"], .nav-link');
            if (!interactive) {
                return;
            }
            if (interactive.classList.contains('cyber-dpad-btn')) {
                return;
            }
            playSoundInternal('ui_click');
        }, { passive: true });

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', syncNavAudioUi);
        } else {
            syncNavAudioUi();
        }

        // Blazor enhanced navigation sonrası NavMenu buton durumunu güncel tut
        window.addEventListener('popstate', function () {
            window.setTimeout(syncNavAudioUi, 80);
        });
    }

    if (typeof document !== 'undefined') {
        installGlobalListenersInternal();
    }

    return {
        installGlobalUiSounds: function () {
            installGlobalListenersInternal();
            syncNavAudioUi();
        },

        getAudioState: function () {
            syncNavAudioUi();
            return {
                ambientEnabled: musicEnabled,
                sfxEnabled: uiSoundsEnabled,
                trackIndex: currentTrack
            };
        },

        setUiSoundsEnabled: function (enabled) {
            uiSoundsEnabled = Boolean(enabled);
            persistPrefs();
            syncNavAudioUi();
        },

        setMusicTrack: function (index) {
            const normalized = ((Number(index) || 0) % TRACKS.length + TRACKS.length) % TRACKS.length;
            currentTrack = normalized;
            persistPrefs();
            try {
                if (musicPlaying && musicEnabled) {
                    startMusicInternal(0.65);
                } else {
                    syncNavAudioUi();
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
                    startMusicInternal(1.0);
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
            persistPrefs();
            try {
                if (musicEnabled) {
                    startMusicInternal(0.9);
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
