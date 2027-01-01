window.cyberHeistSound = window.cyberHeistSound || (function () {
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
    let autoAmbientSuppressed = false;
    let musicTimerId = null;
    let musicStep = 0;
    let activePadNodes = [];
    let lastStepSoundAt = 0;
    let softNoiseBuffer = null;

    function getLevelTier(level) {
        const lvl = Number(level) || 0;
        if (lvl <= 0) {
            return 0;
        }
        // Her 10 bölümde bir (Bölge 1: 1-10, Bölge 2: 11-20, ..., Bölge 10: 91-100) müzik teması değişir
        const chapterIndex = Math.floor((lvl - 1) / 10);
        return (chapterIndex % 3) + 1;
    }

    const LEVEL_THEMES = {
        0: {
            name: 'Şampiyonlar Siber Marşı (Menü)',
            stepMs: 215,
            volume: 0.28
        },
        1: {
            name: 'Hızlı Sızma Temposu',
            stepMs: 220,
            volume: 0.26
        },
        2: {
            name: 'Turbo Operasyon Temposu',
            stepMs: 205,
            volume: 0.27
        },
        3: {
            name: 'Final Şampiyonluk Protokolü',
            stepMs: 192,
            volume: 0.28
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

            // 2.4 sn Sinematik Salon Yankısı (Mobilde CPU kasmaması için ağır ConvolverNode atlanır)
            const isMobileAudio = Boolean(window.matchMedia && window.matchMedia('(pointer: coarse)').matches);
            reverbSend = audioCtx.createGain();
            reverbSend.gain.setValueAtTime(isMobileAudio ? 0.16 : 0.62, audioCtx.currentTime);

            reverbFilter = audioCtx.createBiquadFilter();
            reverbFilter.type = 'lowpass';
            reverbFilter.frequency.setValueAtTime(2600, audioCtx.currentTime);
            reverbFilter.Q.setValueAtTime(0.55, audioCtx.currentTime);

            if (isMobileAudio) {
                reverbSend.connect(reverbFilter);
            } else {
                reverbNode = audioCtx.createConvolver();
                reverbNode.buffer = buildCinematicReverbImpulse(audioCtx);
                reverbSend.connect(reverbNode);
                reverbNode.connect(reverbFilter);
            }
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

            // Sinematik sistem kapanma / yankılı statik sönümlenme için çift-filtrelenmiş yumuşak tampon (1.8 sn)
            const softLen = Math.floor(sampleRate * 1.8);
            softNoiseBuffer = audioCtx.createBuffer(1, softLen, sampleRate);
            const softData = softNoiseBuffer.getChannelData(0);
            let lp = 0;
            for (let i = 0; i < softLen; i++) {
                const w = Math.random() * 2 - 1;
                lp = lp * 0.88 + w * 0.12;
                softData[i] = lp;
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

        const startF = Math.max(20, opts.startFreq || 220);
        osc.frequency.setValueAtTime(startF, now);
        if (opts.endFreq && opts.endFreq !== startF) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(20, opts.endFreq), now + dur);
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

    // Enerjik elektronik davul ve anime-synth yardımcı sesleri
    function playPunchyKick(ctx, dest, volume, offset) {
        const now = ctx.currentTime + (offset || 0);
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(155, now);
        osc.frequency.exponentialRampToValueAtTime(42, now + 0.11);
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(volume || 0.42, now + 0.004);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + 0.16);
        osc.connect(gain);
        gain.connect(dest || masterGain);
        osc.start(now);
        osc.stop(now + 0.18);
    }

    function playCrispSnare(ctx, dest, volume, offset) {
        const now = ctx.currentTime + (offset || 0);
        const vol = volume || 0.2;
        // Sıkı trampet gövdesi
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: 230,
            endFreq: 120,
            offset: offset || 0,
            duration: 0.09,
            volume: vol * 0.8,
            filterStart: 1800,
            filterEnd: 600,
            attack: 0.003,
            reverb: 0.22,
            destination: dest || masterGain
        });
        // Parlak trampet çıtırtısı
        if (microClickBuffer) {
            const src = ctx.createBufferSource();
            src.buffer = microClickBuffer;
            const hp = ctx.createBiquadFilter();
            hp.type = 'highpass';
            hp.frequency.setValueAtTime(1900, now);
            const g = ctx.createGain();
            g.gain.setValueAtTime(0.0001, now);
            g.gain.linearRampToValueAtTime(vol * 1.15, now + 0.003);
            g.gain.exponentialRampToValueAtTime(0.0001, now + 0.085);
            src.connect(hp);
            hp.connect(g);
            g.connect(dest || masterGain);
            src.start(now);
            src.stop(now + 0.095);
        }
    }

    function playHiHat(ctx, dest, volume, openHat) {
        if (!microClickBuffer) {
            return;
        }
        const now = ctx.currentTime;
        const dur = openHat ? 0.09 : 0.032;
        const src = ctx.createBufferSource();
        src.buffer = microClickBuffer;
        const hp = ctx.createBiquadFilter();
        hp.type = 'highpass';
        hp.frequency.setValueAtTime(6200, now);
        const g = ctx.createGain();
        g.gain.setValueAtTime(0.0001, now);
        g.gain.linearRampToValueAtTime(volume || 0.09, now + 0.002);
        g.gain.exponentialRampToValueAtTime(0.0001, now + dur);
        src.connect(hp);
        hp.connect(g);
        g.connect(dest || masterGain);
        src.start(now);
        src.stop(now + dur + 0.01);
    }

    function playHeroicLead(ctx, freq, duration, volume, dest) {
        // Parlak, coşkulu anime-synth ana melodisi (çift detune triangle + sine harmonik)
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq,
            detune: -5,
            duration: duration,
            volume: volume,
            filterStart: 4200,
            filterEnd: 2100,
            attack: 0.008,
            reverb: 0.42,
            destination: dest || musicGain
        });
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq,
            detune: 6,
            duration: duration,
            volume: volume * 0.72,
            filterStart: 3800,
            filterEnd: 1800,
            attack: 0.01,
            reverb: 0.46,
            destination: dest || musicGain
        });
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const tier = getLevelTier(currentLevel);
        const step = musicStep;
        const barStep = step % 8;

        if (tier === 0) {
            // ANA MENÜ: Captain Tsubasa Rise of New Champions tarzı coşkulu, hareketli kahramanlık marşı (Am - F - C - G, ~139 BPM)
            // 1) Enerjik stadyum kick + trampet + hi-hat ritmi
            if (barStep === 0 || barStep === 3 || barStep === 4) {
                playPunchyKick(audioCtx, musicGain, barStep === 0 ? 0.44 : 0.34, 0);
            }
            if (barStep === 2 || barStep === 6) {
                playCrispSnare(audioCtx, musicGain, 0.21, 0);
            }
            playHiHat(audioCtx, musicGain, barStep % 2 === 1 ? 0.11 : 0.06, barStep === 7);

            // 2) Hareketli oktav synth bas (Am -> F -> C -> G)
            const bassRoots = [110.00, 87.31, 130.81, 98.00]; // A2, F2, C3, G2
            const root = bassRoots[Math.floor((step % 32) / 8)];
            const bassFreq = barStep % 2 === 1 ? root * 2 : root;
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: bassFreq,
                duration: 0.19,
                volume: barStep % 2 === 0 ? 0.28 : 0.18,
                filterStart: 980,
                filterEnd: 380,
                attack: 0.006,
                reverb: 0.14,
                destination: musicGain
            });

            // 3) Akılda kalıcı yükselen anime-synth ana melodisi (32 adımlık döngü)
            const heroMelody = [
                // Bar 1 (Am): E5 - G5 - A5 - B5 - C6
                659.25, 0, 783.99, 880.00, 0, 987.77, 1046.50, 987.77,
                // Bar 2 (F): A5 - G5 - E5 - F5 - G5
                880.00, 0, 783.99, 659.25, 698.46, 0, 783.99, 0,
                // Bar 3 (C): C6 - B5 - A5 - G5 - E5 - G5
                1046.50, 0, 987.77, 880.00, 783.99, 659.25, 783.99, 880.00,
                // Bar 4 (G): B5 - A5 - G5 - E5 - D5 - E5
                987.77, 0, 880.00, 783.99, 659.25, 587.33, 659.25, 0
            ];
            const lead = heroMelody[step % heroMelody.length];
            if (lead > 0) {
                playHeroicLead(audioCtx, lead, 0.24, 0.16, musicGain);
            }

            // 4) Her ölçü başında parlak coşkulu synth akor vuruşu
            if (barStep === 0 || barStep === 4) {
                const chords = [
                    [220.00, 261.63, 329.63], // Am
                    [174.61, 220.00, 261.63], // F
                    [261.63, 329.63, 392.00], // C
                    [196.00, 246.94, 293.66]  // G
                ];
                const chord = chords[Math.floor((step % 32) / 8)];
                for (let i = 0; i < chord.length; i++) {
                    playCleanTone(audioCtx, {
                        type: 'triangle',
                        startFreq: chord[i],
                        duration: barStep === 0 ? 0.42 : 0.24,
                        volume: 0.085,
                        filterStart: 2200,
                        filterEnd: 900,
                        attack: 0.01,
                        reverb: 0.38,
                        destination: musicGain
                    });
                }
            }
        } else if (tier === 1) {
            // BÖLGE 1/4/7/10: Hızlı ve dinamik siber-aksiyon temposu (Em - C - D - Bm)
            if (barStep === 0 || barStep === 3 || barStep === 4) {
                playPunchyKick(audioCtx, musicGain, 0.40, 0);
            }
            if (barStep === 2 || barStep === 6) {
                playCrispSnare(audioCtx, musicGain, 0.19, 0);
            }
            playHiHat(audioCtx, musicGain, barStep % 2 === 1 ? 0.10 : 0.055, false);

            const bassRoots = [82.41, 130.81, 146.83, 123.47]; // E2, C3, D3, B2
            const root = bassRoots[Math.floor((step % 32) / 8)];
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: barStep % 2 === 1 ? root * 2 : root,
                duration: 0.18,
                volume: 0.26,
                filterStart: 1050,
                filterEnd: 360,
                attack: 0.005,
                reverb: 0.14,
                destination: musicGain
            });

            const actionMelody = [
                659.25, 0, 739.99, 783.99, 0, 987.77, 880.00, 783.99,
                739.99, 0, 659.25, 587.33, 659.25, 0, 783.99, 0,
                880.00, 0, 987.77, 1174.66, 0, 987.77, 880.00, 783.99,
                739.99, 783.99, 880.00, 0, 739.99, 659.25, 587.33, 0
            ];
            const note = actionMelody[step % actionMelody.length];
            if (note > 0) {
                playHeroicLead(audioCtx, note, 0.22, 0.145, musicGain);
            }
        } else if (tier === 2) {
            // BÖLGE 2/5/8: Turbo anime-kapışma enerjisi (Dm - Bb - C - A)
            if (barStep === 0 || barStep === 2 || barStep === 4 || barStep === 6) {
                playPunchyKick(audioCtx, musicGain, 0.42, 0);
            }
            if (barStep === 2 || barStep === 6) {
                playCrispSnare(audioCtx, musicGain, 0.22, 0);
            }
            playHiHat(audioCtx, musicGain, 0.095, barStep === 3 || barStep === 7);

            const bassRoots = [73.42, 116.54, 130.81, 110.00]; // D2, Bb2, C3, A2
            const root = bassRoots[Math.floor((step % 32) / 8)];
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: barStep % 2 === 1 ? root * 2 : root,
                duration: 0.17,
                volume: 0.29,
                filterStart: 1200,
                filterEnd: 400,
                attack: 0.005,
                reverb: 0.14,
                destination: musicGain
            });

            const turboRiff = [
                587.33, 698.46, 880.00, 0, 1046.50, 987.77, 880.00, 698.46,
                587.33, 0, 698.46, 783.99, 880.00, 0, 1046.50, 0,
                1174.66, 0, 1046.50, 880.00, 783.99, 880.00, 1046.50, 880.00,
                880.00, 0, 783.99, 698.46, 659.25, 587.33, 659.25, 0
            ];
            const note = turboRiff[step % turboRiff.length];
            if (note > 0) {
                playHeroicLead(audioCtx, note, 0.20, 0.155, musicGain);
            }
        } else {
            // BÖLGE 3/6/9: Final Şampiyonluk Protokolü (yüksek adrenalinli epik synth-rock)
            if (barStep === 0 || barStep === 3 || barStep === 4 || barStep === 6) {
                playPunchyKick(audioCtx, musicGain, 0.45, 0);
            }
            if (barStep === 2 || barStep === 6) {
                playCrispSnare(audioCtx, musicGain, 0.24, 0);
            }
            playHiHat(audioCtx, musicGain, 0.11, barStep === 7);

            const bassRoots = [110.00, 98.00, 87.31, 82.41]; // A2, G2, F2, E2
            const root = bassRoots[Math.floor((step % 32) / 8)];
            playCleanTone(audioCtx, {
                type: 'triangle',
                startFreq: barStep % 2 === 1 ? root * 2 : root,
                duration: 0.16,
                volume: 0.31,
                filterStart: 1350,
                filterEnd: 440,
                attack: 0.004,
                reverb: 0.14,
                destination: musicGain
            });

            const finalHook = [
                880.00, 0, 987.77, 1046.50, 1318.51, 0, 1174.66, 1046.50,
                987.77, 0, 880.00, 783.99, 880.00, 987.77, 1046.50, 0,
                1318.51, 0, 1174.66, 1046.50, 987.77, 1046.50, 1174.66, 1318.51,
                1567.98, 0, 1318.51, 1174.66, 1046.50, 987.77, 880.00, 0
            ];
            const note = finalHook[step % finalHook.length];
            if (note > 0) {
                playHeroicLead(audioCtx, note, 0.19, 0.165, musicGain);
            }
        }

        musicStep = (musicStep + 1) % 64;
    }

    function startMusicInternal(fadeSeconds) {
        const ctx = ensureAudioGraph();
        if (!ctx || !musicGain) {
            return;
        }

        // Tarayıcı AudioContext'i henüz uyandırmadıysa zamanlayıcı başlatma (seslerin birikip bozulmasını önler)
        if (ctx.state === 'suspended') {
            ctx.resume().then(function () {
                if (ctx.state === 'running' && musicEnabled && !autoAmbientSuppressed && !musicPlaying) {
                    startMusicInternal(fadeSeconds);
                }
            }).catch(function () {
                // İlk tıklamada onFirstGesture tarafından temizce başlatılacak
            });
            syncNavAudioUi();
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

    function stopMusicImmediate(suppressAuto) {
        if (suppressAuto) {
            autoAmbientSuppressed = true;
        }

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
                musicGain.gain.linearRampToValueAtTime(0.0001, now + 0.03);
            } catch (_) {
                // Yoksay
            }
        }

        stopActivePads();
        syncNavAudioUi();
    }

    function playFilteredStaticDecay(ctx, opts) {
        if (!softNoiseBuffer) {
            return;
        }

        const now = ctx.currentTime + (opts.offset || 0);
        const dur = Math.max(0.15, opts.duration || 1.4);
        const src = ctx.createBufferSource();
        src.buffer = softNoiseBuffer;

        const filter = ctx.createBiquadFilter();
        filter.type = 'bandpass';
        filter.frequency.setValueAtTime(opts.startFreq || 950, now);
        filter.frequency.exponentialRampToValueAtTime(Math.max(120, opts.endFreq || 180), now + dur);
        filter.Q.setValueAtTime(opts.q || 1.2, now);

        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(opts.volume || 0.14, now + Math.min(0.08, dur * 0.2));
        gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);

        src.connect(filter);
        filter.connect(gain);
        gain.connect(masterGain);

        if (opts.reverb && reverbSend) {
            const wet = ctx.createGain();
            wet.gain.setValueAtTime(opts.reverb, now);
            gain.connect(wet);
            wet.connect(reverbSend);
        }

        src.start(now);
        src.stop(now + dur + 0.05);
    }

    function playSoundInternal(cue) {
        try {
            const ctx = ensureAudioGraph();
            if (!ctx || !cue) {
                return;
            }

            if (cue === 'win' || cue === 'lose') {
                stopMusicImmediate(true);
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

                case 'intro_breach': {
                    if (ctx.state === 'suspended') {
                        // Yeni alan adında tarayıcı ilk tıklama olmadan otomatik sesi engelliyorsa
                        // sonradan ana sayfaya tıklayınca gecikmeli çalmaması için atla
                        break;
                    }
                    // Enerjik, hareketli kahramanlık fanfarı: hızlı yükselen arpej + stadyum kick + parlak zafer akoru
                    playPunchyKick(ctx, masterGain, 0.45, 0.0);
                    playPunchyKick(ctx, masterGain, 0.38, 0.34);
                    playCrispSnare(ctx, masterGain, 0.24, 0.62);
                    const fanfareNotes = [440.00, 523.25, 659.25, 783.99, 880.00, 1046.50];
                    for (let i = 0; i < fanfareNotes.length; i++) {
                        playCleanTone(ctx, {
                            type: 'triangle',
                            startFreq: fanfareNotes[i],
                            offset: i * 0.095,
                            duration: 0.26,
                            volume: 0.14,
                            filterStart: 4200,
                            filterEnd: 1800,
                            attack: 0.008,
                            reverb: 0.55
                        });
                    }
                    // 0.68s: ACCESS GRANTED parlak kahramanlık akoru (A4 - C5 - E5 - A5)
                    playPunchyKick(ctx, masterGain, 0.48, 0.68);
                    const grantedChord = [440.00, 523.25, 659.25, 880.00];
                    for (let i = 0; i < grantedChord.length; i++) {
                        playGlassBellNote(ctx, grantedChord[i], {
                            offset: 0.68 + i * 0.045,
                            duration: 0.92 + i * 0.08,
                            volume: 0.115 - i * 0.012,
                            reverb: 0.92
                        });
                    }
                    break;
                }

                case 'bonus_cache': {
                    // Şifreli Veri Kasası: parlak kristal yankılı altın-elmas onay tınısı
                    playGlassMicroClick(ctx, 0.06, 2100, 0);
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 220.00,
                        endFreq: 329.63,
                        offset: 0.0,
                        duration: 0.36,
                        volume: 0.12,
                        filterStart: 780,
                        filterEnd: 360,
                        attack: 0.01,
                        reverb: 0.62
                    });
                    const cacheNotes = [587.33, 880.00, 1174.66, 1396.91]; // D5, A5, D6, F6
                    for (let i = 0; i < cacheNotes.length; i++) {
                        playGlassBellNote(ctx, cacheNotes[i], {
                            offset: 0.02 + i * 0.055,
                            duration: 0.62 + i * 0.08,
                            volume: 0.115 - i * 0.012,
                            reverb: 0.90
                        });
                    }
                    break;
                }

                case 'skill_pickup': {
                    // Tok + parlak yankılı siber güçlenme onay tınısı (karanlık gerilim estetiği)
                    playGlassMicroClick(ctx, 0.055, 1850, 0);
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 146.83,
                        endFreq: 220.00,
                        offset: 0.0,
                        duration: 0.34,
                        volume: 0.15,
                        filterStart: 520,
                        filterEnd: 240,
                        attack: 0.012,
                        reverb: 0.55
                    });
                    playGlassBellNote(ctx, 440.00, { offset: 0.02, duration: 0.58, volume: 0.12, reverb: 0.84 });
                    playGlassBellNote(ctx, 587.33, { offset: 0.085, duration: 0.68, volume: 0.13, reverb: 0.88 });
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 659.25,
                        offset: 0.13,
                        duration: 0.42,
                        volume: 0.06,
                        filterStart: 2400,
                        filterEnd: 900,
                        attack: 0.01,
                        reverb: 0.82
                    });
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
                    // Epik Sinematik Zafer (~3.0 sn):
                    // 1) Güçlü bas temeli (D2 -> F2 -> C2 -> D2)
                    const winBass = [
                        { freq: 73.42, offset: 0.00, dur: 0.62, vol: 0.34 },
                        { freq: 87.31, offset: 0.56, dur: 0.62, vol: 0.34 },
                        { freq: 65.41, offset: 1.12, dur: 0.62, vol: 0.36 },
                        { freq: 73.42, offset: 1.68, dur: 1.38, vol: 0.42 }
                    ];
                    for (let i = 0; i < winBass.length; i++) {
                        const b = winBass[i];
                        playCleanTone(ctx, {
                            type: 'sine',
                            startFreq: b.freq,
                            offset: b.offset,
                            duration: b.dur,
                            volume: b.vol,
                            filterStart: 280,
                            filterEnd: 130,
                            attack: 0.03,
                            reverb: 0.48
                        });
                    }

                    // 2) 4 kademeli yükselen sinematik karanlık zafer akor dizisi (Dm -> F -> C -> Dmaj9)
                    const winChords = [
                        { offset: 0.00, dur: 0.72, vol: 0.14, notes: [293.66, 349.23, 440.00] },                       // Dm
                        { offset: 0.56, dur: 0.72, vol: 0.15, notes: [349.23, 440.00, 523.25] },                       // F
                        { offset: 1.12, dur: 0.74, vol: 0.16, notes: [261.63, 329.63, 392.00, 523.25] },               // C
                        { offset: 1.68, dur: 1.42, vol: 0.18, notes: [293.66, 369.99, 440.00, 554.37, 659.25] }        // Dmaj9
                    ];
                    for (let c = 0; c < winChords.length; c++) {
                        const ch = winChords[c];
                        for (let n = 0; n < ch.notes.length; n++) {
                            playCleanTone(ctx, {
                                type: n % 2 === 0 ? 'triangle' : 'sine',
                                startFreq: ch.notes[n],
                                detune: n % 2 === 0 ? -4 : 4,
                                offset: ch.offset + n * 0.025,
                                duration: ch.dur,
                                volume: ch.vol,
                                filterStart: 2400,
                                filterEnd: 780,
                                attack: 0.035,
                                reverb: 0.85
                            });
                        }
                    }

                    // 3) Yükselen kristal melodi vurgusu + parlak yankılı final parıltısı
                    const winMelody = [
                        { freq: 587.33, offset: 0.04, dur: 0.55, vol: 0.18 },
                        { freq: 698.46, offset: 0.60, dur: 0.55, vol: 0.19 },
                        { freq: 783.99, offset: 1.16, dur: 0.58, vol: 0.20 },
                        { freq: 880.00, offset: 1.70, dur: 1.25, vol: 0.22 },
                        { freq: 1174.66, offset: 1.84, dur: 1.20, vol: 0.18 },
                        { freq: 1479.98, offset: 1.98, dur: 1.15, vol: 0.14 }
                    ];
                    for (let i = 0; i < winMelody.length; i++) {
                        const m = winMelody[i];
                        playGlassBellNote(ctx, m.freq, {
                            offset: m.offset,
                            duration: m.dur,
                            volume: m.vol,
                            reverb: 0.94
                        });
                    }
                    break;
                }

                case 'lose': {
                    // Sinematik Ölüm / Bağlantı Kesildi (~2.8 sn, belirgin & dramatik):
                    // 1) Derin ağır sub-bass çöküşü (120Hz -> 24Hz)
                    playCleanTone(ctx, {
                        type: 'sine',
                        startFreq: 120.0,
                        endFreq: 24.0,
                        offset: 0.0,
                        duration: 2.75,
                        volume: 0.44,
                        filterStart: 320,
                        filterEnd: 85,
                        attack: 0.02,
                        reverb: 0.58
                    });

                    // 2) Sistem kapanma uğultusu (power-down düşüşü)
                    playCleanTone(ctx, {
                        type: 'triangle',
                        startFreq: 260.0,
                        endFreq: 48.0,
                        offset: 0.04,
                        duration: 2.35,
                        volume: 0.22,
                        filterStart: 1250,
                        filterEnd: 150,
                        attack: 0.03,
                        reverb: 0.72
                    });

                    // 3) Karanlık minör-ikili gerilim akoru (D3 + Eb3 + A3 + Bb3)
                    const tensionChord = [146.83, 155.56, 220.00, 233.08];
                    for (let i = 0; i < tensionChord.length; i++) {
                        playCleanTone(ctx, {
                            type: i % 2 === 0 ? 'triangle' : 'sine',
                            startFreq: tensionChord[i],
                            endFreq: tensionChord[i] * 0.92,
                            detune: i % 2 === 0 ? -6 : 6,
                            offset: 0.06 + i * 0.03,
                            duration: 2.35,
                            volume: 0.145,
                            filterStart: 1350,
                            filterEnd: 260,
                            attack: 0.06,
                            reverb: 0.88
                        });
                    }

                    // 4) Düşen sinematik çan/piyano vuruşları (Eb4 -> D4 -> Bb3 -> A3)
                    const loseNotes = [311.13, 293.66, 233.08, 220.00];
                    for (let i = 0; i < loseNotes.length; i++) {
                        playGlassBellNote(ctx, loseNotes[i], {
                            offset: i * 0.36,
                            duration: 1.55,
                            volume: 0.24 - i * 0.018,
                            reverb: 0.92
                        });
                    }

                    // 5) Yankılı sistem kapanma statik sönümlenmesi
                    playFilteredStaticDecay(ctx, {
                        offset: 0.18,
                        duration: 1.75,
                        startFreq: 1150,
                        endFreq: 170,
                        q: 1.1,
                        volume: 0.16,
                        reverb: 0.86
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
        if (musicEnabled && !musicPlaying && !autoAmbientSuppressed) {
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
                        autoAmbientSuppressed = false;
                        startMusicInternal(0.9);
                    } else {
                        stopMusicImmediate(false);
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

        const onPageReady = function () {
            syncNavAudioUi();
            tryAutoStartAmbient();
        };

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', onPageReady);
        } else {
            onPageReady();
        }

        const attachBlazorAudioHook = function () {
            if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
                window.Blazor.addEventListener('enhancedload', onPageReady);
            }
        };
        if (window.Blazor) {
            attachBlazorAudioHook();
        } else {
            window.addEventListener('load', attachBlazorAudioHook, { once: true });
        }

        window.addEventListener('popstate', function () {
            window.setTimeout(onPageReady, 80);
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
            autoAmbientSuppressed = false;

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
            autoAmbientSuppressed = false;
            try {
                if (musicEnabled && !musicPlaying) {
                    startMusicInternal(0.95);
                } else {
                    syncNavAudioUi();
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

        stopMusicImmediate: function (suppressAuto) {
            try {
                stopMusicImmediate(Boolean(suppressAuto));
            } catch (_) {
                // Sessizce geç
            }
        },

        setMusicEnabled: function (enabled) {
            musicEnabled = Boolean(enabled);
            persistPrefs();
            try {
                if (musicEnabled) {
                    autoAmbientSuppressed = false;
                    if (!musicPlaying) {
                        startMusicInternal(0.9);
                    } else {
                        syncNavAudioUi();
                    }
                } else {
                    stopMusicImmediate(false);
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
