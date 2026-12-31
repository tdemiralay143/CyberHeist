window.cyberHeistSound = (function () {
    const STORAGE_AMBIENT = 'ch_audio_ambient';
    const STORAGE_SFX = 'ch_audio_sfx';

    let audioCtx = null;
    let masterGain = null;
    let masterFilter = null;
    let compressor = null;
    let musicGain = null;
    let reverbNode = null;
    let reverbSend = null;
    let reverbFilter = null;
    let microClickBuffer = null;

    let uiSoundsEnabled = readBoolStorage(STORAGE_SFX, true);
    let musicEnabled = readBoolStorage(STORAGE_AMBIENT, true);
    let currentLevel = 0; // 0: Menü/Ana Sayfa, 1-2: Gizli Sızma, 3-4: Gergin, 5-6+: Final Gerilim

    let globalListenersInstalled = false;
    let musicPlaying = false;
    let musicTimerId = null;
    let musicStep = 0;
    let activePadNodes = [];
    let lastStepSoundAt = 0;

    function getLevelTier(level) {
        const lvl = Number(level) || 0;
        if (lvl <= 0) {
            return 0;
        }
        if (lvl <= 2) {
            return 1;
        }
        if (lvl <= 4) {
            return 2;
        }
        return 3;
    }

    const LEVEL_THEMES = {
        0: {
            name: 'Menü Atmosferi',
            stepMs: 1150,
            volume: 0.24
        },
        1: {
            name: 'Gizli Sızma (Bölüm 1-2)',
            stepMs: 520,
            volume: 0.23
        },
        2: {
            name: 'Yüksek Dikkat (Bölüm 3-4)',
            stepMs: 360,
            volume: 0.24
        },
        3: {
            name: 'Final Protokolü (Bölüm 5-6)',
            stepMs: 260,
            volume: 0.25
        }
    };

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

    function persistPrefs() {
        try {
            window.localStorage.setItem(STORAGE_AMBIENT, musicEnabled ? '1' : '0');
            window.localStorage.setItem(STORAGE_SFX, uiSoundsEnabled ? '1' : '0');
        } catch (_) {
            // Gizli mod vb. durumlarda yoksay
        }
    }

    // 2.4 saniyelik pürüzsüz, sıcak ve karanlık cam/salon yankısı (ConvolverNode)
    function buildCinematicReverbImpulse(ctx) {
        const sampleRate = ctx.sampleRate || 44100;
        const seconds = 2.4;
        const length = Math.floor(sampleRate * seconds);
        const impulse = ctx.createBuffer(2, length, sampleRate);

        for (let ch = 0; ch < 2; ch++) {
            const data = impulse.getChannelData(ch);
            let lp1 = 0;
            let lp2 = 0;
            for (let i = 0; i < length; i++) {
                const t = i / length;
                // Yumuşak üstel sönümleme + mikro ön-gecikme
                const env = i < 400 ? (i / 400) : Math.pow(1 - t, 2.65);
                const white = Math.random() * 2 - 1;
                // Çift kademeli yumuşak alçak geçiren — sıfır kumlanma / kristal yankı
                lp1 = lp1 * 0.84 + white * 0.16;
                lp2 = lp2 * 0.78 + lp1 * 0.22;
                data[i] = lp2 * env * 0.85;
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
            masterGain.gain.setValueAtTime(0.86, audioCtx.currentTime);

            // Temiz, sıcak üst sınır filtresi — sert tizleri yumuşatır
            masterFilter = audioCtx.createBiquadFilter();
            masterFilter.type = 'lowpass';
            masterFilter.frequency.setValueAtTime(6800, audioCtx.currentTime);
            masterFilter.Q.setValueAtTime(0.5, audioCtx.currentTime);

            compressor = audioCtx.createDynamicsCompressor();
            compressor.threshold.setValueAtTime(-16, audioCtx.currentTime);
            compressor.knee.setValueAtTime(22, audioCtx.currentTime);
            compressor.ratio.setValueAtTime(3.5, audioCtx.currentTime);
            compressor.attack.setValueAtTime(0.008, audioCtx.currentTime);
            compressor.release.setValueAtTime(0.22, audioCtx.currentTime);

            // 2.4 sn Sinematik Salon Yankısı
            reverbSend = audioCtx.createGain();
            reverbSend.gain.setValueAtTime(0.62, audioCtx.currentTime);

            reverbNode = audioCtx.createConvolver();
            reverbNode.buffer = buildCinematicReverbImpulse(audioCtx);

            reverbFilter = audioCtx.createBiquadFilter();
            reverbFilter.type = 'lowpass';
            reverbFilter.frequency.setValueAtTime(2600, audioCtx.currentTime);
            reverbFilter.Q.setValueAtTime(0.55, audioCtx.currentTime);

            reverbSend.connect(reverbNode);
            reverbNode.connect(reverbFilter);
            reverbFilter.connect(masterGain);

            musicGain = audioCtx.createGain();
            musicGain.gain.setValueAtTime(0.0001, audioCtx.currentTime);
            musicGain.connect(masterGain);

            masterGain.connect(masterFilter);
            masterFilter.connect(compressor);
            compressor.connect(audioCtx.destination);

            // Sadece 18 ms'lik yüksek kaliteli cam mikro-tık için çok kısa, pürüzsüz tampon
            const sampleRate = audioCtx.sampleRate || 44100;
            const clickLen = Math.floor(sampleRate * 0.04);
            microClickBuffer = audioCtx.createBuffer(1, clickLen, sampleRate);
            const data = microClickBuffer.getChannelData(0);
            for (let i = 0; i < clickLen; i++) {
                const env = Math.exp(-i / (sampleRate * 0.006));
                data[i] = (Math.random() * 2 - 1) * env;
            }
        }

        if (audioCtx.state === 'suspended') {
            audioCtx.resume().catch(function () {
                // Autoplay politikası nedeniyle bekliyorsa sessizce geç
            });
        }

        return audioCtx;
    }

    // Yalnızca saf sine veya yumuşak triangle kullanan sıfır-cızırtı ton üreteci
    function playCleanTone(ctx, opts) {
        const now = ctx.currentTime + (opts.offset || 0);
        const dur = Math.max(0.02, opts.duration || 0.25);
        const osc = ctx.createOscillator();
        const filter = ctx.createBiquadFilter();
        const gain = ctx.createGain();

        // KURAL: Asla sawtooth veya square yok! Yalnızca sine / triangle.
        const safeType = opts.type === 'triangle' ? 'triangle' : 'sine';
        osc.type = safeType;

        const startF = Math.max(36, opts.startFreq || 220);
        osc.frequency.setValueAtTime(startF, now);
        if (opts.endFreq && opts.endFreq !== startF) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(36, opts.endFreq), now + dur);
        }
        if (opts.detune) {
            osc.detune.setValueAtTime(opts.detune, now);
        }

        filter.type = opts.filterType || 'lowpass';
        filter.frequency.setValueAtTime(opts.filterStart || 2800, now);
        if (opts.filterEnd && opts.filterEnd !== opts.filterStart) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(120, opts.filterEnd), now + dur);
        }
        filter.Q.setValueAtTime(opts.q || 0.7, now);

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
        osc.stop(now + dur + 0.05);
    }

    // Mr. Robot / Deus Ex tarzı kristal piyano / cam çanı notası
    function playGlassBellNote(ctx, freq, opts) {
        const o = opts || {};
        const offset = o.offset || 0;
        const duration = o.duration || 1.1;
        const volume = o.volume || 0.11;
        const reverb = o.reverb !== undefined ? o.reverb : 0.78;
        const dest = o.destination || masterGain;

        // Ana gövde: saf sine
        playCleanTone(ctx, {
            type: 'sine',
            startFreq: freq,
            offset: offset,
            duration: duration,
            volume: volume,
            filterStart: 3600,
            filterEnd: 950,
            attack: 0.008,
            reverb: reverb,
            destination: dest
        });

        // 2. harmonik: yumuşak triangle (piyano/cam gövdesi)
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq * 2,
            detune: 3,
            offset: offset,
            duration: duration * 0.55,
            volume: volume * 0.28,
            filterStart: 2800,
            filterEnd: 700,
            attack: 0.006,
            reverb: reverb * 0.9,
            destination: dest
        });

        // 3. harmonik: ince kristal parıltı (hızlı sönen saf sine)
        if (freq * 3 < 4600) {
            playCleanTone(ctx, {
                type: 'sine',
                startFreq: freq * 3,
                offset: offset,
                duration: Math.min(0.28, duration * 0.3),
                volume: volume * 0.11,
                filterStart: 4200,
                filterEnd: 1600,
                attack: 0.004,
                reverb: reverb,
                destination: dest
            });
        }
    }

    // 18 ms yüksek-kalite 1600Hz bandpass cam mikro-tık (sıfır boğukluk, sıfır cızırtı)
    function playGlassMicroClick(ctx, volume, freq, offset) {
        if (!microClickBuffer) {
            return;
        }
        const now = ctx.currentTime + (offset || 0);
        const src = ctx.createBufferSource();
        src.buffer = microClickBuffer;

        const bp = ctx.createBiquadFilter();
        bp.type = 'bandpass';
        bp.frequency.setValueAtTime(freq || 1600, now);
        bp.Q.setValueAtTime(2.6, now);

        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(volume || 0.065, now + 0.002);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + 0.018);

        src.connect(bp);
        bp.connect(gain);
        gain.connect(masterGain);

        if (reverbSend) {
            const wet = ctx.createGain();
            wet.gain.setValueAtTime(0.18, now);
            gain.connect(wet);
            wet.connect(reverbSend);
        }

        src.start(now);
        src.stop(now + 0.024);
    }

    function stopActivePads() {
        for (let i = 0; i < activePadNodes.length; i++) {
            const node = activePadNodes[i];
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
        activePadNodes = [];
    }

    // Tamamen saf sine + triangle karanlık cam-pad katmanı (0 sawtooth, 0 cızırtı)
    function startAmbientGlassPad(ctx, tier) {
        stopActivePads();

        const now = ctx.currentTime;
        const padFilter = ctx.createBiquadFilter();
        padFilter.type = 'lowpass';

        const lfo = ctx.createOscillator();
        const lfoGain = ctx.createGain();
        const padGain = ctx.createGain();
        const padWet = ctx.createGain();

        let voices = [];
        if (tier === 0) {
            // Menü: Minimal, ürpertici Mr. Robot tarzı karanlık D minör cam-pad (D3, A3, E4)
            padFilter.frequency.setValueAtTime(480, now);
            padFilter.Q.setValueAtTime(0.8, now);
            lfo.frequency.setValueAtTime(0.08, now);
            lfoGain.gain.setValueAtTime(140, now);
            padGain.gain.setValueAtTime(0.16, now);
            padWet.gain.setValueAtTime(0.75, now);
            voices = [
                { type: 'sine', freq: 73.42, detune: 0, gain: 0.42 },      // D2 temiz alt sine
                { type: 'sine', freq: 146.83, detune: -4, gain: 0.34 },    // D3
                { type: 'triangle', freq: 220.00, detune: 5, gain: 0.16 }, // A3
                { type: 'sine', freq: 329.63, detune: -3, gain: 0.10 }     // E4 (add9 gizem)
            ];
        } else if (tier === 1) {
            // Bölüm 1-2: Gizli sızma derin cam-pad (D2, D3, F3)
            padFilter.frequency.setValueAtTime(420, now);
            padFilter.Q.setValueAtTime(0.9, now);
            lfo.frequency.setValueAtTime(0.11, now);
            lfoGain.gain.setValueAtTime(120, now);
            padGain.gain.setValueAtTime(0.15, now);
            padWet.gain.setValueAtTime(0.68, now);
            voices = [
                { type: 'sine', freq: 73.42, detune: 0, gain: 0.48 },
                { type: 'sine', freq: 146.83, detune: -5, gain: 0.28 },
                { type: 'triangle', freq: 174.61, detune: 4, gain: 0.15 }
            ];
        } else if (tier === 2) {
            // Bölüm 3-4: Gergin karanlık pad (D2, A2, F3, Bb3)
            padFilter.frequency.setValueAtTime(520, now);
            padFilter.Q.setValueAtTime(1.1, now);
            lfo.frequency.setValueAtTime(0.15, now);
            lfoGain.gain.setValueAtTime(160, now);
            padGain.gain.setValueAtTime(0.16, now);
            padWet.gain.setValueAtTime(0.70, now);
            voices = [
                { type: 'sine', freq: 73.42, detune: 0, gain: 0.44 },
                { type: 'sine', freq: 110.00, detune: -4, gain: 0.26 },
                { type: 'triangle', freq: 174.61, detune: 6, gain: 0.16 },
                { type: 'sine', freq: 233.08, detune: -6, gain: 0.12 }
            ];
        } else {
            // Bölüm 5-6+: Final gerilim pad (D2, A2, E3, F3 — koyu sinematik gerilim)
            padFilter.frequency.setValueAtTime(600, now);
            padFilter.Q.setValueAtTime(1.2, now);
            lfo.frequency.setValueAtTime(0.18, now);
            lfoGain.gain.setValueAtTime(190, now);
            padGain.gain.setValueAtTime(0.17, now);
            padWet.gain.setValueAtTime(0.72, now);
            voices = [
                { type: 'sine', freq: 73.42, detune: 0, gain: 0.46 },
                { type: 'triangle', freq: 146.83, detune: -5, gain: 0.24 },
                { type: 'sine', freq: 164.81, detune: 5, gain: 0.14 },
                { type: 'triangle', freq: 174.61, detune: -4, gain: 0.14 }
            ];
        }

        lfo.type = 'sine';
        lfo.connect(lfoGain);
        lfoGain.connect(padFilter.frequency);

        padFilter.connect(padGain);
        padGain.connect(musicGain);
        if (reverbSend) {
            padGain.connect(padWet);
            padWet.connect(reverbSend);
        }

        activePadNodes.push(padFilter, lfo, lfoGain, padGain, padWet);

        for (let i = 0; i < voices.length; i++) {
            const v = voices[i];
            const osc = ctx.createOscillator();
            const g = ctx.createGain();
            osc.type = v.type;
            osc.frequency.setValueAtTime(v.freq, now);
            osc.detune.setValueAtTime(v.detune, now);
            g.gain.setValueAtTime(v.gain, now);
            osc.connect(g);
            g.connect(padFilter);
            osc.start(now);
            activePadNodes.push(osc, g);
        }

        lfo.start(now);
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const tier = getLevelTier(currentLevel);
        const step = musicStep;

        if (tier === 0) {
            // Menü / Ana Sayfa: Minimal, ürpertici Mr. Robot tarzı uzaktan gelen yankılı minör piyano notaları
            const menuPattern = [
                293.66, 0, 440.00, 0,
                349.23, 0, 329.63, 0,
                261.63, 0, 293.66, 0,
                233.08, 0, 220.00, 0
            ];
            const note = menuPattern[step % menuPattern.length];
            if (note > 0) {
                playGlassBellNote(audioCtx, note, {
                    duration: 2.0,
                    volume: 0.14,
                    reverb: 0.92,
                    destination: musicGain
                });
            }

            // Her 8 adımda bir çok yumuşak, derin saf sine nabız (D2 / C2)
            if (step % 8 === 0) {
                const subNote = step % 16 === 0 ? 73.42 : 65.41;
                playCleanTone(audioCtx, {
                    type: 'sine',
                    startFreq: subNote,
                    duration: 2.2,
                    volume: 0.24,
                    filterStart: 220,
                    filterEnd: 140,
                    attack: 0.35,
                    reverb: 0.35,
                    destination: musicGain
                });
            }
        } else if (tier === 1) {
            // Bölüm 1-2: Gizli sızma temposunda yumuşak karanlık minör arpej + temiz alt sine bas
            const arp = [
                293.66, 440.00, 349.23, 329.63,
                293.66, 440.00, 523.25, 440.00,
                233.08, 349.23, 293.66, 261.63,
                220.00, 329.63, 293.66, 220.00
            ];
            const note = arp[step % arp.length];
            playGlassBellNote(audioCtx, note, {
                duration: 0.72,
                volume: step % 4 === 0 ? 0.16 : 0.11,
                reverb: 0.76,
                destination: musicGain
            });

            // Temiz saf sine alt bas (4 adımda bir)
            if (step % 4 === 0) {
                const bassSeq = [73.42, 73.42, 58.27, 65.41]; // D2, D2, Bb1, C2
                const bass = bassSeq[Math.floor(step / 4) % bassSeq.length];
                playCleanTone(audioCtx, {
                    type: 'sine',
                    startFreq: bass,
                    duration: 1.15,
                    volume: 0.32,
                    filterStart: 200,
                    filterEnd: 120,
                    attack: 0.04,
                    reverb: 0.24,
                    destination: musicGain
                });
            }
        } else if (tier === 2) {
            // Bölüm 3-4: Daha gergin, hızlanmış karanlık arpej + gizemli üst harmonikler
            const arp = [
                293.66, 349.23, 440.00, 349.23,
                329.63, 440.00, 523.25, 440.00,
                233.08, 293.66, 349.23, 293.66,
                220.00, 277.18, 329.63, 440.00
            ];
            const note = arp[step % arp.length];
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: note,
                duration: 0.42,
                volume: step % 2 === 0 ? 0.14 : 0.095,
                filterStart: 1500,
                filterEnd: 460,
                attack: 0.01,
                reverb: 0.68,
                destination: musicGain
            });

            // Temiz saf sine alt bas (2 adımda bir nabız)
            if (step % 2 === 0) {
                const bassSeq = [73.42, 73.42, 73.42, 73.42, 58.27, 58.27, 55.00, 55.00];
                const bass = bassSeq[Math.floor(step / 2) % bassSeq.length];
                playCleanTone(audioCtx, {
                    type: 'sine',
                    startFreq: bass,
                    duration: 0.56,
                    volume: step % 4 === 0 ? 0.34 : 0.22,
                    filterStart: 220,
                    filterEnd: 110,
                    attack: 0.015,
                    reverb: 0.22,
                    destination: musicGain
                });
            }

            // Gizemli üst cam harmonikleri (her 8 adımda bir)
            if (step % 8 === 3) {
                const highNotes = [698.46, 659.25, 587.33, 554.37]; // F5, E5, D5, C#5
                const hi = highNotes[Math.floor(step / 8) % highNotes.length];
                playGlassBellNote(audioCtx, hi, {
                    duration: 1.35,
                    volume: 0.11,
                    reverb: 0.90,
                    destination: musicGain
                });
            }
        } else {
            // Bölüm 5-6+: Yüksek gerilimli final siber-gerilim ostinato + dramatik minör akorlar
            const ostinato = [
                293.66, 440.00, 349.23, 440.00,
                329.63, 440.00, 311.13, 293.66,
                233.08, 349.23, 293.66, 349.23,
                220.00, 329.63, 277.18, 329.63
            ];
            const note = ostinato[step % ostinato.length];
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: note,
                duration: 0.28,
                volume: step % 4 === 0 ? 0.17 : 0.11,
                filterStart: 1950,
                filterEnd: 520,
                attack: 0.007,
                reverb: 0.62,
                destination: musicGain
            });

            // Temiz saf sine gerilim nabzı (her 2 adımda bir)
            if (step % 2 === 0) {
                const bassSeq = [73.42, 73.42, 73.42, 73.42, 58.27, 58.27, 55.00, 55.00];
                const bass = bassSeq[Math.floor(step / 2) % bassSeq.length];
                playCleanTone(audioCtx, {
                    type: 'sine',
                    startFreq: bass * 1.02,
                    endFreq: bass,
                    duration: 0.34,
                    volume: step % 4 === 0 ? 0.38 : 0.25,
                    filterStart: 240,
                    filterEnd: 110,
                    attack: 0.008,
                    reverb: 0.22,
                    destination: musicGain
                });
            }

            // Dramatik minör akor şişmesi (her 16 adımda bir)
            if (step % 16 === 0) {
                const chords = [
                    [293.66, 349.23, 440.00], // Dm
                    [233.08, 293.66, 349.23], // Bb
                    [196.00, 233.08, 293.66], // Gm
                    [220.00, 277.18, 329.63]  // A
                ];
                const chord = chords[Math.floor(step / 16) % chords.length];
                for (let i = 0; i < chord.length; i++) {
                    playCleanTone(audioCtx, {
                        type: 'sine',
                        startFreq: chord[i],
                        detune: i === 1 ? -4 : 4,
                        duration: 2.2,
                        volume: 0.085,
                        filterStart: 1200,
                        filterEnd: 420,
                        attack: 0.55,
                        reverb: 0.85,
                        destination: musicGain
                    });
                }
            }
        }

        musicStep = (musicStep + 1) % 64;
    }

    function startMusicInternal(fadeSeconds) {
        const ctx = ensureAudioGraph();
        if (!ctx || !musicGain) {
            return;
        }

        const tier = getLevelTier(currentLevel);
        const theme = LEVEL_THEMES[tier] || LEVEL_THEMES[0];

        if (musicTimerId !== null) {
            window.clearInterval(musicTimerId);
            musicTimerId = null;
        }

        musicPlaying = true;
        musicStep = 0;

        startAmbientGlassPad(ctx, tier);

        const now = ctx.currentTime;
        const ramp = typeof fadeSeconds === 'number' ? fadeSeconds : 1.0;
        musicGain.gain.cancelScheduledValues(now);
        musicGain.gain.setValueAtTime(Math.max(0.0001, musicGain.gain.value), now);
        musicGain.gain.linearRampToValueAtTime(theme.volume, now + ramp);

        scheduleMusicStep();
        musicTimerId = window.setInterval(scheduleMusicStep, theme.stepMs);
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
                stopActivePads();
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
                    // Premium, zarif, cam gibi keskin siber dokunuş:
                    // 18 ms yüksek-kalite 1600Hz bandpass mikro tık + 580Hz yumuşak sine parıltı
                    playGlassMicroClick(ctx, 0.075, 1600, 0);
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 580,
                        endFreq: 540,
                        duration: 0.055,
                        volume: 0.065,
                        filterStart: 2200,
                        filterEnd: 1100,
                        attack: 0.002,
                        reverb: 0.22
                    });
                    break;
                }

                case 'countdown_3': {
                    // Gergin, kristal netliğinde yankılı sinematik vuruş: D4
                    playGlassBellNote(ctx, 293.66, { duration: 0.65, volume: 0.16, reverb: 0.80 });
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        endFreq: 144.0,
                        duration: 0.52,
                        volume: 0.14,
                        filterStart: 420,
                        filterEnd: 180,
                        attack: 0.008,
                        reverb: 0.45
                    });
                    break;
                }

                case 'countdown_2': {
                    // D4 + hafif daha gergin üst parıltı
                    playGlassBellNote(ctx, 293.66, { duration: 0.65, volume: 0.17, reverb: 0.82 });
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 440.00,
                        duration: 0.35,
                        volume: 0.045,
                        filterStart: 1800,
                        filterEnd: 700,
                        attack: 0.01,
                        reverb: 0.72
                    });
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        duration: 0.52,
                        volume: 0.15,
                        filterStart: 460,
                        filterEnd: 180,
                        attack: 0.008,
                        reverb: 0.45
                    });
                    break;
                }

                case 'countdown_1': {
                    // F4 — yükselen gerilim
                    playGlassBellNote(ctx, 349.23, { duration: 0.68, volume: 0.18, reverb: 0.85 });
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        duration: 0.55,
                        volume: 0.16,
                        filterStart: 500,
                        filterEnd: 200,
                        attack: 0.008,
                        reverb: 0.50
                    });
                    break;
                }

                case 'countdown_go': {
                    // A4 + D5 + F5 parlak karanlık sinematik akor!
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        endFreq: 73.42,
                        duration: 1.05,
                        volume: 0.22,
                        filterStart: 420,
                        filterEnd: 150,
                        attack: 0.01,
                        reverb: 0.55
                    });
                    const goChord = [440.00, 587.33, 698.46];
                    for (let i = 0; i < goChord.length; i++) {
                        playGlassBellNote(ctx, goChord[i], {
                            offset: i * 0.035,
                            duration: 1.25,
                            volume: 0.14,
                            reverb: 0.88
                        });
                    }
                    break;
                }

                case 'mission_start': {
                    // Uzun ve detaylı (~2.0 sn): Yükselen karanlık minör synth pad şişmesi + kristal harmonik kilit açılma akoru
                    const padChord = [146.83, 174.61, 220.00, 329.63]; // D3, F3, A3, E4
                    for (let i = 0; i < padChord.length; i++) {
                        playCleanTone(ctx, {
                            type: i % 2 === 0 ? 'sine' : 'triangle',
                            startFreq: padChord[i],
                            detune: i % 2 === 0 ? -4 : 4,
                            offset: 0.0,
                            duration: 1.95,
                            volume: 0.075,
                            filterStart: 320,
                            filterEnd: 1650,
                            attack: 0.65,
                            reverb: 0.82
                        });
                    }
                    // Temiz saf sine derin temel
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 73.42,
                        offset: 0.05,
                        duration: 1.85,
                        volume: 0.18,
                        filterStart: 220,
                        filterEnd: 140,
                        attack: 0.35,
                        reverb: 0.50
                    });
                    // Kristal harmonik kilit açılma akoru
                    const unlockNotes = [293.66, 440.00, 587.33, 698.46]; // D4, A4, D5, F5
                    for (let i = 0; i < unlockNotes.length; i++) {
                        playGlassBellNote(ctx, unlockNotes[i], {
                            offset: 0.45 + i * 0.18,
                            duration: 1.15,
                            volume: 0.11,
                            reverb: 0.88
                        });
                    }
                    break;
                }

                case 'step': {
                    // Çok hafif, yumuşak gizli adım dokunuşu (sıfır gürültü)
                    const nowMs = performance.now();
                    if (nowMs - lastStepSoundAt < 110) {
                        return;
                    }
                    lastStepSoundAt = nowMs;

                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 185,
                        endFreq: 125,
                        duration: 0.052,
                        volume: 0.032,
                        filterStart: 420,
                        filterEnd: 180,
                        attack: 0.005,
                        reverb: 0.25
                    });
                    break;
                }

                case 'hack': {
                    // Temiz kristal veri kilidi çözülmesi + yankılı minör onay
                    const dataSparkles = [587.33, 698.46, 880.00];
                    for (let i = 0; i < dataSparkles.length; i++) {
                        playGlassMicroClick(ctx, 0.045, 1750 + i * 220, i * 0.048);
                        playCleanTone(ctx, {
                            type: 'sine',
                            startFreq: dataSparkles[i],
                            offset: i * 0.048,
                            duration: 0.22,
                            volume: 0.085,
                            filterStart: 2800,
                            filterEnd: 1100,
                            attack: 0.005,
                            reverb: 0.65
                        });
                    }
                    playGlassBellNote(ctx, 440.00, { offset: 0.16, duration: 0.62, volume: 0.10, reverb: 0.78 });
                    playGlassBellNote(ctx, 587.33, { offset: 0.22, duration: 0.72, volume: 0.11, reverb: 0.82 });
                    break;
                }

                case 'vpn': {
                    // İpeksi, temiz gizlilik perdesi (saf sine + triangle faz süzülmesi)
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 440.00,
                        endFreq: 220.00,
                        offset: 0.0,
                        duration: 0.52,
                        volume: 0.11,
                        filterStart: 1400,
                        filterEnd: 380,
                        attack: 0.06,
                        reverb: 0.82
                    });
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 329.63,
                        endFreq: 164.81,
                        detune: -8,
                        offset: 0.04,
                        duration: 0.55,
                        volume: 0.075,
                        filterStart: 1100,
                        filterEnd: 300,
                        attack: 0.08,
                        reverb: 0.85
                    });
                    break;
                }

                case 'emp': {
                    // Yüksek-teknoloji temiz frekans inişi + parlak kristal kıvılcım
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 880.00,
                        endFreq: 110.00,
                        offset: 0.0,
                        duration: 0.55,
                        volume: 0.18,
                        filterStart: 2800,
                        filterEnd: 260,
                        attack: 0.006,
                        reverb: 0.72
                    });
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 440.00,
                        endFreq: 73.42,
                        offset: 0.02,
                        duration: 0.62,
                        volume: 0.12,
                        filterStart: 1600,
                        filterEnd: 180,
                        attack: 0.008,
                        reverb: 0.70
                    });
                    // Parlak kristal kıvılcımlar
                    playGlassBellNote(ctx, 1318.51, { offset: 0.04, duration: 0.35, volume: 0.08, reverb: 0.85 });
                    playGlassBellNote(ctx, 1760.00, { offset: 0.11, duration: 0.42, volume: 0.07, reverb: 0.88 });
                    break;
                }

                case 'alert': {
                    // Splinter Cell tarzı yankılı kristal sonar çift-ping
                    playGlassBellNote(ctx, 880.00, { offset: 0.0, duration: 0.52, volume: 0.14, reverb: 0.92 });
                    playGlassBellNote(ctx, 1174.66, { offset: 0.14, duration: 0.68, volume: 0.15, reverb: 0.94 });
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        endFreq: 138.59,
                        offset: 0.02,
                        duration: 0.65,
                        volume: 0.12,
                        filterStart: 420,
                        filterEnd: 180,
                        attack: 0.02,
                        reverb: 0.65
                    });
                    break;
                }

                case 'portal': {
                    // Kuantum kristal ışınlanma yayı
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 293.66,
                        endFreq: 698.46,
                        offset: 0.0,
                        duration: 0.24,
                        volume: 0.11,
                        filterStart: 1600,
                        filterEnd: 3200,
                        attack: 0.03,
                        reverb: 0.78
                    });
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 698.46,
                        endFreq: 349.23,
                        offset: 0.18,
                        duration: 0.38,
                        volume: 0.095,
                        filterStart: 2400,
                        filterEnd: 680,
                        attack: 0.02,
                        reverb: 0.85
                    });
                    break;
                }

                case 'overclock': {
                    // Parlak, temiz turbo hızlanma arpeji
                    const ocNotes = [293.66, 440.00, 587.33, 880.00];
                    for (let i = 0; i < ocNotes.length; i++) {
                        playGlassBellNote(ctx, ocNotes[i], {
                            offset: i * 0.065,
                            duration: 0.48,
                            volume: 0.11,
                            reverb: 0.76
                        });
                    }
                    break;
                }

                case 'exit_open': {
                    // Kasa kilidi açılma — derin saf sine temel + çözülen kristal akor
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        endFreq: 73.42,
                        offset: 0.0,
                        duration: 0.85,
                        volume: 0.18,
                        filterStart: 360,
                        filterEnd: 140,
                        attack: 0.015,
                        reverb: 0.62
                    });
                    const exitChord = [293.66, 349.23, 440.00, 587.33];
                    for (let i = 0; i < exitChord.length; i++) {
                        playGlassBellNote(ctx, exitChord[i], {
                            offset: 0.08 + i * 0.08,
                            duration: 0.92,
                            volume: 0.11,
                            reverb: 0.85
                        });
                    }
                    break;
                }

                case 'win': {
                    // Zafer (~2.6 sn): Yükselen atmosferik zafer arpeji (D4 -> F4 -> A4 -> C#5 -> D5) + sıcak yankılı pad kapanışı
                    const winArp = [293.66, 349.23, 440.00, 554.37, 587.33];
                    for (let i = 0; i < winArp.length; i++) {
                        playGlassBellNote(ctx, winArp[i], {
                            offset: i * 0.19,
                            duration: 1.45,
                            volume: 0.14,
                            reverb: 0.90
                        });
                    }
                    // Sıcak yankılı pad kapanışı (~2.6 sn)
                    const warmPad = [146.83, 220.00, 349.23, 440.00, 587.33];
                    for (let i = 0; i < warmPad.length; i++) {
                        playCleanTone(ctx, {
                            type: i % 2 === 0 ? 'sine' : 'triangle',
                            startFreq: warmPad[i],
                            detune: i % 2 === 0 ? -4 : 4,
                            offset: 0.45,
                            duration: 2.15,
                            volume: 0.072,
                            filterStart: 1400,
                            filterEnd: 460,
                            attack: 0.45,
                            reverb: 0.88
                        });
                    }
                    // Temiz sıcak alt sine temel
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 73.42,
                        offset: 0.1,
                        duration: 2.45,
                        volume: 0.20,
                        filterStart: 220,
                        filterEnd: 120,
                        attack: 0.25,
                        reverb: 0.55
                    });
                    break;
                }

                case 'lose': {
                    // Ölüm/Yakalanma (~2.4 sn): Yankılı düşen minör piyano/çan notaları (Eb4 -> D4 -> Bb3 -> A3)
                    // + temiz saf sine bas sönümlenmesi (110Hz -> 55Hz, sıfır cızırtı!)
                    const loseNotes = [311.13, 293.66, 233.08, 220.00]; // Eb4, D4, Bb3, A3
                    for (let i = 0; i < loseNotes.length; i++) {
                        playGlassBellNote(ctx, loseNotes[i], {
                            offset: i * 0.34,
                            duration: 1.35,
                            volume: 0.15 - i * 0.012,
                            reverb: 0.92
                        });
                    }
                    // Temiz saf sine bas sönümlenmesi (110Hz -> 55Hz)
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 110.00,
                        endFreq: 55.00,
                        offset: 0.02,
                        duration: 2.35,
                        volume: 0.24,
                        filterStart: 260,
                        filterEnd: 95,
                        attack: 0.04,
                        reverb: 0.65
                    });
                    // Karanlık sönen minör pad fısıltısı
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 146.83,
                        endFreq: 110.00,
                        offset: 0.25,
                        duration: 2.05,
                        volume: 0.065,
                        filterStart: 580,
                        filterEnd: 180,
                        attack: 0.25,
                        reverb: 0.85
                    });
                    break;
                }

                default: {
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 440,
                        endFreq: 380,
                        duration: 0.08,
                        volume: 0.05,
                        filterStart: 1600,
                        filterEnd: 600,
                        reverb: 0.25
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

        const tier = getLevelTier(currentLevel);
        const theme = LEVEL_THEMES[tier] || LEVEL_THEMES[0];

        const ambientButtons = document.querySelectorAll('[data-ch-audio-action="toggle-ambient"]');
        for (let i = 0; i < ambientButtons.length; i++) {
            const btn = ambientButtons[i];
            btn.setAttribute('aria-pressed', musicEnabled ? 'true' : 'false');
            btn.classList.toggle('ch-nav-audio-active', musicEnabled);
            btn.title = musicEnabled
                ? 'Müzik açık (' + theme.name + ') — kapatmak için tıkla'
                : 'Gerilim müziğini aç';
            const label = btn.querySelector('[data-ch-audio-ambient-label]');
            if (label) {
                label.textContent = musicEnabled ? '🎧 Müzik' : '🔇 Müzik';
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
            startMusicInternal(1.4);
        }
    }

    function installGlobalListenersInternal() {
        if (globalListenersInstalled) {
            return;
        }
        globalListenersInstalled = true;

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

            // NavMenu müzik / ses efekt kontrolleri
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
                level: currentLevel
            };
        },

        setUiSoundsEnabled: function (enabled) {
            uiSoundsEnabled = Boolean(enabled);
            persistPrefs();
            syncNavAudioUi();
        },

        setLevelMusic: function (levelNumber) {
            const nextLevel = Math.max(0, Number(levelNumber) || 0);
            const prevTier = getLevelTier(currentLevel);
            const nextTier = getLevelTier(nextLevel);
            currentLevel = nextLevel;

            try {
                if (musicEnabled) {
                    if (!musicPlaying || prevTier !== nextTier) {
                        startMusicInternal(0.85);
                    } else {
                        syncNavAudioUi();
                    }
                } else {
                    syncNavAudioUi();
                }
            } catch (_) {
                // Sessizce geç
            }
        },

        startMusic: function () {
            try {
                if (musicEnabled) {
                    startMusicInternal(0.95);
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
