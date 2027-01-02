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
            name: 'Karanlık Veri Merkezi Gerilimi (Menü)',
            stepMs: 250,
            volume: 0.30
        },
        1: {
            name: 'Sessiz Sızma Gerilimi',
            stepMs: 235,
            volume: 0.28
        },
        2: {
            name: 'Yüksek Alarm Protokolü',
            stepMs: 215,
            volume: 0.29
        },
        3: {
            name: 'Çekirdek Kuşatma Finali',
            stepMs: 198,
            volume: 0.30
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

    // Sinematik derin alt-bas vuruşu (film/AAA oyun gerilim davulu — pop davulu değil!)
    function playCinemaSubBoom(ctx, dest, volume, offset) {
        const now = ctx.currentTime + (offset || 0);
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(98, now);
        osc.frequency.exponentialRampToValueAtTime(34, now + 0.19);
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.linearRampToValueAtTime(volume || 0.46, now + 0.008);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + 0.28);
        osc.connect(gain);
        gain.connect(dest || masterGain);
        osc.start(now);
        osc.stop(now + 0.30);
    }

    // Derin, nefes alan analog Reese gerilim bası (Mr. Robot / Watch Dogs / sinematik thriller dokusu)
    function playReesePulse(ctx, freq, duration, volume, dest, offset) {
        const off = offset || 0;
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq,
            detune: -9,
            offset: off,
            duration: duration,
            volume: volume,
            filterStart: 420,
            filterEnd: 135,
            q: 2.2,
            attack: 0.04,
            reverb: 0.32,
            destination: dest || musicGain
        });
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq,
            detune: 9,
            offset: off,
            duration: duration,
            volume: volume * 0.9,
            filterStart: 460,
            filterEnd: 145,
            q: 2.0,
            attack: 0.04,
            reverb: 0.35,
            destination: dest || musicGain
        });
        playCleanTone(ctx, {
            type: 'sine',
            startFreq: freq * 0.5,
            offset: off,
            duration: duration,
            volume: volume * 0.85,
            filterStart: 180,
            filterEnd: 95,
            attack: 0.03,
            reverb: 0.15,
            destination: dest || musicGain
        });
    }

    // Koyu, sıkı, düşük filtreli modern siber-gerilim ostinato pluck (0 basit 8-bit bip!)
    function playDarkPluck(ctx, freq, duration, volume, dest) {
        playCleanTone(ctx, {
            type: 'triangle',
            startFreq: freq,
            detune: -4,
            duration: duration,
            volume: volume,
            filterStart: 1280,
            filterEnd: 220,
            q: 1.4,
            attack: 0.005,
            reverb: 0.64,
            destination: dest || musicGain
        });
        playCleanTone(ctx, {
            type: 'sine',
            startFreq: freq,
            duration: duration * 0.85,
            volume: volume * 0.55,
            filterStart: 900,
            filterEnd: 260,
            attack: 0.004,
            reverb: 0.55,
            destination: dest || musicGain
        });
    }

    // Metalik endüstriyel gerilim tıkı (trampet yerine siber-saat/kilit nabzı)
    function playIndustrialTick(ctx, dest, volume, accent) {
        if (!microClickBuffer) {
            return;
        }
        const now = ctx.currentTime;
        const src = ctx.createBufferSource();
        src.buffer = microClickBuffer;
        const bp = ctx.createBiquadFilter();
        bp.type = 'bandpass';
        bp.frequency.setValueAtTime(accent ? 3100 : 4800, now);
        bp.Q.setValueAtTime(accent ? 4.5 : 3.2, now);
        const g = ctx.createGain();
        g.gain.setValueAtTime(0.0001, now);
        g.gain.linearRampToValueAtTime(volume || 0.07, now + 0.002);
        g.gain.exponentialRampToValueAtTime(0.0001, now + (accent ? 0.055 : 0.028));
        src.connect(bp);
        bp.connect(g);
        g.connect(dest || masterGain);
        if (reverbSend && accent) {
            const wet = ctx.createGain();
            wet.gain.setValueAtTime(0.35, now);
            g.connect(wet);
            wet.connect(reverbSend);
        }
        src.start(now);
        src.stop(now + 0.065);
    }

    function scheduleMusicStep() {
        if (!musicPlaying || !audioCtx || audioCtx.state !== 'running') {
            return;
        }

        const tier = getLevelTier(currentLevel);
        const step = musicStep;
        const barStep = step % 8;
        const barIndex = Math.floor((step % 32) / 8);

        if (tier === 0) {
            // ANA MENÜ: Sinematik Karanlık Siber-Gerilim (Reese Bas + Sıkı Ostinato + Derin Sub-Boom + Minör-9 Akorlar)
            if (barStep === 0 || barStep === 5) {
                playCinemaSubBoom(audioCtx, musicGain, barStep === 0 ? 0.44 : 0.26, 0);
            }
            if (barStep === 2 || barStep === 6 || barStep === 7) {
                playIndustrialTick(audioCtx, musicGain, barStep === 6 ? 0.095 : 0.05, barStep === 6);
            }

            // Her ölçü başında derin nefes alan Reese gerilim bası (D2 -> Bb1 -> G1 -> A1)
            if (barStep === 0) {
                const roots = [73.42, 58.27, 49.00, 55.00];
                playReesePulse(audioCtx, roots[barIndex], 1.85, 0.24, musicGain, 0);

                // Geniş, karanlık sinematik minör-9 yaylı/pad şişmesi
                const darkChords = [
                    [146.83, 220.00, 329.63, 349.23], // Dm9
                    [116.54, 174.61, 261.63, 293.66], // Bbmaj7
                    [196.00, 233.08, 293.66, 329.63], // Gm6
                    [110.00, 164.81, 220.00, 277.18]  // A (gerilim)
                ];
                const chord = darkChords[barIndex];
                for (let i = 0; i < chord.length; i++) {
                    playCleanTone(audioCtx, {
                        type: 'sine',
                        startFreq: chord[i],
                        duration: 1.95,
                        volume: 0.068,
                        filterStart: 780,
                        filterEnd: 300,
                        attack: 0.35,
                        reverb: 0.85,
                        destination: musicGain
                    });
                }
            }

            // Koyu, sürükleyici gerilim ostinato pluck (Mr. Robot / Watch Dogs temposu)
            const darkOstinato = [
                146.83, 220.00, 174.61, 220.00, 164.81, 220.00, 174.61, 146.83,
                116.54, 174.61, 146.83, 174.61, 130.81, 174.61, 146.83, 116.54,
                196.00, 233.08, 293.66, 233.08, 196.00, 233.08, 261.63, 233.08,
                110.00, 164.81, 220.00, 164.81, 138.59, 164.81, 220.00, 138.59
            ];
            playDarkPluck(audioCtx, darkOstinato[step % darkOstinato.length], 0.24, barStep % 2 === 0 ? 0.14 : 0.095, musicGain);

            // Uzaktan yankılanan karanlık piyano gerilim notası (seyrek & sinematik)
            if (step % 16 === 6 || step % 16 === 14) {
                const haunt = [587.33, 523.25, 466.16, 440.00];
                playGlassBellNote(audioCtx, haunt[Math.floor(step / 8) % haunt.length], {
                    duration: 1.8,
                    volume: 0.085,
                    reverb: 0.92,
                    destination: musicGain
                });
            }
        } else if (tier === 1) {
            // BÖLGE 1/4/7/10: Sessiz Sızma Gerilimi (C-Minör karanlık nabız + sıkı ostinato)
            if (barStep === 0 || barStep === 4) {
                playCinemaSubBoom(audioCtx, musicGain, barStep === 0 ? 0.42 : 0.28, 0);
            }
            playIndustrialTick(audioCtx, musicGain, barStep % 2 === 1 ? 0.075 : 0.04, barStep === 2 || barStep === 6);

            if (barStep === 0) {
                const roots = [65.41, 51.91, 43.65, 49.00]; // C2, Ab1, F1, G1
                playReesePulse(audioCtx, roots[barIndex], 1.7, 0.25, musicGain, 0);
            }

            const stealthOstinato = [
                130.81, 196.00, 155.56, 196.00, 146.83, 196.00, 155.56, 130.81,
                103.83, 155.56, 130.81, 155.56, 116.54, 155.56, 130.81, 103.83,
                174.61, 207.65, 261.63, 207.65, 174.61, 207.65, 233.08, 207.65,
                196.00, 246.94, 293.66, 246.94, 196.00, 246.94, 261.63, 246.94
            ];
            playDarkPluck(audioCtx, stealthOstinato[step % stealthOstinato.length], 0.21, barStep % 2 === 0 ? 0.145 : 0.10, musicGain);
        } else if (tier === 2) {
            // BÖLGE 2/5/8: Yüksek Alarm Protokolü (hızlı nabız + yoğun gerilim bası)
            if (barStep === 0 || barStep === 3 || barStep === 4) {
                playCinemaSubBoom(audioCtx, musicGain, barStep === 0 ? 0.45 : 0.30, 0);
            }
            playIndustrialTick(audioCtx, musicGain, barStep % 2 === 0 ? 0.08 : 0.055, barStep === 2 || barStep === 6);

            if (barStep === 0 || barStep === 4) {
                const roots = [73.42, 65.41, 58.27, 55.00];
                playReesePulse(audioCtx, roots[barIndex], 0.85, 0.26, musicGain, 0);
            }

            const alarmOstinato = [
                146.83, 220.00, 233.08, 220.00, 174.61, 220.00, 164.81, 146.83,
                130.81, 196.00, 220.00, 196.00, 164.81, 196.00, 146.83, 130.81,
                116.54, 174.61, 196.00, 174.61, 146.83, 174.61, 130.81, 116.54,
                110.00, 164.81, 220.00, 207.65, 164.81, 138.59, 164.81, 220.00
            ];
            playDarkPluck(audioCtx, alarmOstinato[step % alarmOstinato.length], 0.19, barStep % 2 === 0 ? 0.155 : 0.105, musicGain);

            if (step % 8 === 4) {
                const tenseHi = [698.46, 659.25, 587.33, 554.37];
                playGlassBellNote(audioCtx, tenseHi[barIndex], {
                    duration: 1.2,
                    volume: 0.08,
                    reverb: 0.88,
                    destination: musicGain
                });
            }
        } else {
            // BÖLGE 3/6/9: Çekirdek Kuşatma Finali (maksimum sinematik gerilim & tempo)
            if (barStep === 0 || barStep === 2 || barStep === 4 || barStep === 6) {
                playCinemaSubBoom(audioCtx, musicGain, barStep % 4 === 0 ? 0.48 : 0.30, 0);
            }
            playIndustrialTick(audioCtx, musicGain, 0.09, barStep === 2 || barStep === 6 || barStep === 7);

            if (barStep === 0 || barStep === 4) {
                const roots = [82.41, 77.78, 73.42, 61.74]; // E2, Eb2, D2, B1
                playReesePulse(audioCtx, roots[barIndex], 0.78, 0.28, musicGain, 0);
            }

            const siegeOstinato = [
                164.81, 246.94, 196.00, 246.94, 261.63, 246.94, 196.00, 164.81,
                155.56, 233.08, 196.00, 233.08, 246.94, 233.08, 196.00, 155.56,
                146.83, 220.00, 174.61, 220.00, 233.08, 220.00, 174.61, 146.83,
                123.47, 185.00, 246.94, 233.08, 196.00, 185.00, 155.56, 123.47
            ];
            playDarkPluck(audioCtx, siegeOstinato[step % siegeOstinato.length], 0.17, 0.16, musicGain);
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
                    // Sinematik film-fragmanı siber açılış: derin Reese bas yükselişi + kilit tıkları + 0.68s dev sub-boom & Dm9 akoru
                    playReesePulse(ctx, 55.0, 0.68, 0.22, masterGain, 0.0);
                    playGlassMicroClick(ctx, 0.055, 2100, 0.12);
                    playGlassMicroClick(ctx, 0.065, 2600, 0.34);
                    playGlassMicroClick(ctx, 0.075, 3200, 0.54);
                    // 0.68s: ACCESS GRANTED sinematik sub-boom + derin Dm9 gerilim akoru
                    playCinemaSubBoom(ctx, masterGain, 0.52, 0.68);
                    playReesePulse(ctx, 73.42, 1.35, 0.24, masterGain, 0.68);
                    const grantedChord = [146.83, 220.00, 329.63, 349.23];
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

    function isIntroSplashVisible() {
        if (typeof document === 'undefined') {
            return false;
        }
        const splash = document.getElementById('ch-intro-splash');
        if (!splash) {
            return false;
        }
        if (!splash.hidden && splash.style.display !== 'none') {
            return true;
        }
        // Splash DOM'da var ama splashInterop henüz açmadıysa (ilk ziyaret) müziği erken başlatma
        try {
            if (window.sessionStorage.getItem('cyberheist_intro_seen') !== '1') {
                return true;
            }
        } catch (_) {
            // Sessizce geç
        }
        return false;
    }

    function tryAutoStartAmbient() {
        if (isIntroSplashVisible()) {
            return;
        }
        if (musicEnabled && !musicPlaying && !autoAmbientSuppressed) {
            startMusicInternal(1.2);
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
