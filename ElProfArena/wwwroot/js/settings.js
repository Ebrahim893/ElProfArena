/*
 * El Prof Arena - Settings module
 * ------------------------------------------------------------
 * Makes the settings page REAL:
 *   - sfx   : UI sounds (WebAudio, no files needed)
 *   - music : background music (/audio/theme.mp3 if it exists, otherwise a soft synthesized loop)
 *   - vib   : haptic feedback (navigator.vibrate)
 *   - notif : browser notifications (asks for permission)
 *   - lang  : Arabic / English (persisted)
 *   - contact / privacy / rate buttons
 *
 * Everything is persisted in localStorage, so it survives reloads and works on every page
 * that includes this file. Other pages (Lobby, CatchPlayer, Games) can use:
 *
 *   ElProfSettings.sfx('click' | 'coin' | 'win' | 'lose')
 *   ElProfSettings.vibrate(20)            // or a pattern [30, 40, 30]
 *   ElProfSettings.notify('title', 'body')
 *   ElProfSettings.get('sfx')             // true / false
 */
(function () {
    'use strict';

    // ====== CONFIG (عدّل هنا) ======
    var CONTACT_EMAIL = 'support@elprofarena.com'; // <-- حط إيميل الدعم بتاعك
    var PRIVACY_URL = '/Privacy';                  // صفحة Privacy.cshtml الموجودة عندك
    var MUSIC_SRC = '/audio/theme.mp3';            // اختياري: ملف موسيقى
    var STORE_KEY = 'elprof_settings_v1';
    var RATE_KEY = 'elprof_rating_v1';

    var DEFAULTS = { sfx: true, music: true, vib: false, notif: true, lang: 'ar' };

    // ====== storage ======
    var settings = load();
    function load() {
        try {
            var raw = JSON.parse(localStorage.getItem(STORE_KEY) || '{}');
            return Object.assign({}, DEFAULTS, raw);
        } catch (e) { return Object.assign({}, DEFAULTS); }
    }
    function save() {
        try { localStorage.setItem(STORE_KEY, JSON.stringify(settings)); } catch (e) { /* private mode */ }
    }
    function get(k) { return settings[k]; }

    // ====== i18n ======
    var AR_EN = {
        'التصنيفات': 'Rankings',
        'الرئيسية': 'Home',
        'الإعدادات': 'Settings',
        'المؤثرات الصوتية': 'Sound effects',
        'الموسيقى': 'Music',
        'الاهتزاز': 'Vibration',
        'الإشعارات': 'Notifications',
        'اللغة': 'Language',
        'العربية': 'English',
        'تعديل الملف الشخصي': 'Edit profile',
        'تواصل معنا': 'Contact us',
        'سياسة الخصوصية': 'Privacy policy',
        'قيّم اللعبة': 'Rate the game',
        'تسجيل الخروج': 'Log out',
        'أفضل 20 لاعب': 'Top 20 players',
        'حصلت مشكلة، جرّب تاني': 'Something went wrong, try again'
    };
    function t(ar) { return settings.lang === 'en' && AR_EN[ar] ? AR_EN[ar] : ar; }

    var originals = new WeakMap();
    function applyLang() {
        document.documentElement.setAttribute('lang', settings.lang);
        var w = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
        var n;
        while ((n = w.nextNode())) {
            var p = n.parentNode;
            if (!p || /^(SCRIPT|STYLE)$/.test(p.nodeName)) continue;
            if (!originals.has(n)) {
                var trimmed = n.nodeValue.trim();
                if (!AR_EN[trimmed]) continue;
                originals.set(n, n.nodeValue);
            }
            var orig = originals.get(n);
            n.nodeValue = settings.lang === 'en'
                ? orig.replace(orig.trim(), AR_EN[orig.trim()])
                : orig;
        }
        var em = document.querySelector('#langBtn em');
        if (em) em.textContent = settings.lang === 'en' ? 'English' : 'العربية';
    }

    // ====== toast helper (uses the page's own toast) ======
    function say(msg) {
        if (typeof window.toast === 'function') window.toast(msg);
    }

    // ====== SFX (WebAudio) ======
    var ctx = null;
    function audioCtx() {
        if (!ctx) {
            var AC = window.AudioContext || window.webkitAudioContext;
            if (!AC) return null;
            ctx = new AC();
        }
        if (ctx.state === 'suspended') ctx.resume();
        return ctx;
    }
    function tone(freq, start, dur, type, vol) {
        var c = audioCtx(); if (!c) return;
        var o = c.createOscillator(), g = c.createGain();
        o.type = type || 'sine';
        o.frequency.value = freq;
        var t0 = c.currentTime + start;
        g.gain.setValueAtTime(0.0001, t0);
        g.gain.exponentialRampToValueAtTime(vol || 0.12, t0 + 0.01);
        g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
        o.connect(g); g.connect(c.destination);
        o.start(t0); o.stop(t0 + dur + 0.02);
    }
    var SFX = {
        click: function () { tone(660, 0, 0.06, 'triangle', 0.08); },
        on: function () { tone(520, 0, 0.07, 'sine', 0.12); tone(780, 0.07, 0.09, 'sine', 0.12); },
        off: function () { tone(520, 0, 0.07, 'sine', 0.1); tone(340, 0.07, 0.09, 'sine', 0.1); },
        coin: function () { tone(988, 0, 0.08, 'square', 0.07); tone(1319, 0.08, 0.18, 'square', 0.07); },
        win: function () { [523, 659, 784, 1047].forEach(function (f, i) { tone(f, i * 0.11, 0.2, 'triangle', 0.13); }); },
        lose: function () { [392, 330, 262].forEach(function (f, i) { tone(f, i * 0.14, 0.24, 'sawtooth', 0.07); }); }
    };
    function sfx(name) {
        if (!settings.sfx) return;
        try { (SFX[name] || SFX.click)(); } catch (e) { /* ignore */ }
    }

    // ====== Vibration ======
    function vibrate(p) {
        if (!settings.vib) return false;
        if (navigator.vibrate) { try { return navigator.vibrate(p || 15); } catch (e) { return false; } }
        return false;
    }

    // ====== Music ======
    var audioEl = null, fallbackTimer = null, musicStarted = false;
    function startFallbackLoop() {
        if (fallbackTimer) return;
        var notes = [261.63, 329.63, 392.0, 523.25, 392.0, 329.63];
        var i = 0;
        fallbackTimer = setInterval(function () {
            if (!settings.music) return;
            tone(notes[i % notes.length], 0, 0.9, 'sine', 0.035);
            i++;
        }, 600);
    }
    function stopFallbackLoop() { clearInterval(fallbackTimer); fallbackTimer = null; }

    function playMusic() {
        if (!settings.music) return;
        if (!audioEl) {
            audioEl = new Audio(MUSIC_SRC);
            audioEl.loop = true;
            audioEl.volume = 0.35;
            audioEl.addEventListener('error', function () {
                audioEl = null;
                if (settings.music) startFallbackLoop();
            });
        }
        var pr = audioEl.play();
        if (pr && pr.catch) pr.catch(function () { /* wait for a user gesture */ });
        musicStarted = true;
    }
    function stopMusic() {
        if (audioEl) audioEl.pause();
        stopFallbackLoop();
    }
    // Browsers block autoplay, so start on the first user gesture.
    function armMusicOnGesture() {
        var go = function () {
            if (settings.music && !musicStarted) playMusic();
            else if (settings.music && audioEl && audioEl.paused) playMusic();
        };
        ['pointerdown', 'keydown', 'touchstart'].forEach(function (ev) {
            document.addEventListener(ev, function once() {
                go();
                if (musicStarted) document.removeEventListener(ev, once);
            }, { passive: true });
        });
    }

    // ====== Notifications ======
    function notify(title, body) {
        if (!settings.notif) return;
        if (!('Notification' in window) || Notification.permission !== 'granted') return;
        try {
            new Notification(title, { body: body || '', icon: '/img/logo.png' });
        } catch (e) {
            if (navigator.serviceWorker && navigator.serviceWorker.ready) {
                navigator.serviceWorker.ready.then(function (r) { r.showNotification(title, { body: body || '' }); });
            }
        }
    }
    function enableNotifications() {
        if (!('Notification' in window)) {
            return Promise.resolve({ ok: false, msg: 'المتصفح ده مش بيدعم الإشعارات' });
        }
        if (Notification.permission === 'granted') return Promise.resolve({ ok: true });
        if (Notification.permission === 'denied') {
            return Promise.resolve({ ok: false, msg: 'الإشعارات محظورة، فعّلها من إعدادات المتصفح' });
        }
        return Notification.requestPermission().then(function (p) {
            return p === 'granted' ? { ok: true } : { ok: false, msg: 'لازم تسمح بالإشعارات الأول' };
        });
    }

    // ====== Switch UI ======
    function paint(sw, on) {
        sw.classList.toggle('on', !!on);
        sw.setAttribute('aria-checked', on ? 'true' : 'false');
    }

    function onToggle(key, sw) {
        var next = !settings[key];

        var commit = function () {
            settings[key] = next;
            save();
            paint(sw, next);

            if (key === 'sfx') { if (next) sfx('on'); }
            else { sfx(next ? 'on' : 'off'); }

            if (key === 'music') { next ? playMusic() : stopMusic(); }
            if (key === 'vib') {
                if (next) { if (navigator.vibrate) navigator.vibrate(40); else say('جهازك مش بيدعم الاهتزاز'); }
            }
            if (key === 'notif' && next) notify('El Prof Arena', 'الإشعارات اتفعلت ✅');
            vibrate(12);
        };

        if (key === 'notif' && next) {
            enableNotifications().then(function (r) {
                if (!r.ok) { say(r.msg); paint(sw, false); return; }
                commit();
            });
        } else {
            commit();
        }
    }

    function bindSwitches() {
        var list = document.querySelectorAll('.sw[data-k]');
        Array.prototype.forEach.call(list, function (sw) {
            var key = sw.getAttribute('data-k');
            if (!(key in DEFAULTS)) return;
            // The browser may have revoked notification permission since last visit.
            if (key === 'notif' && settings.notif && 'Notification' in window && Notification.permission === 'denied') {
                settings.notif = false; save();
            }
            paint(sw, settings[key]);
            sw.addEventListener('click', function () { onToggle(key, sw); });
            sw.addEventListener('keydown', function (e) {
                if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); onToggle(key, sw); }
            });
        });
    }

    // ====== Bottom sheet (language / rating) ======
    function injectCss() {
        var css = '' +
            '.epa-ov{position:fixed;inset:0;background:rgba(0,0,0,.55);z-index:9998;opacity:0;transition:opacity .2s;display:flex;align-items:flex-end;justify-content:center}' +
            '.epa-ov.show{opacity:1}' +
            '.epa-sheet{width:min(100%,430px);background:#171a2b;color:#fff;border-radius:22px 22px 0 0;padding:18px 18px 26px;transform:translateY(100%);transition:transform .28s cubic-bezier(.22,.8,.24,1);font-family:inherit;direction:rtl}' +
            '.epa-ov.show .epa-sheet{transform:none}' +
            '.epa-sheet h3{margin:0 0 14px;font-size:1.1rem;text-align:center}' +
            '.epa-opt{display:flex;justify-content:space-between;align-items:center;width:100%;padding:14px 16px;margin-bottom:8px;border-radius:14px;border:1px solid rgba(255,255,255,.12);background:rgba(255,255,255,.05);color:inherit;font:inherit;cursor:pointer}' +
            '.epa-opt.on{border-color:#f5b82e;background:rgba(245,184,46,.14)}' +
            '.epa-stars{display:flex;gap:8px;justify-content:center;margin:6px 0 16px;direction:ltr}' +
            '.epa-star{font-size:2.2rem;background:none;border:0;color:#555b78;cursor:pointer;line-height:1;transition:transform .12s,color .12s}' +
            '.epa-star.on{color:#f5b82e}.epa-star:active{transform:scale(1.2)}' +
            '.epa-btn{width:100%;padding:13px;border:0;border-radius:14px;background:#f5b82e;color:#1b1500;font:inherit;font-weight:700;cursor:pointer}' +
            '.epa-btn[disabled]{opacity:.45;cursor:default}';
        var s = document.createElement('style');
        s.textContent = css;
        document.head.appendChild(s);
    }

    function sheet(title, build) {
        var ov = document.createElement('div');
        ov.className = 'epa-ov';
        var sh = document.createElement('div');
        sh.className = 'epa-sheet';
        sh.setAttribute('role', 'dialog');
        var h = document.createElement('h3');
        h.textContent = title;
        sh.appendChild(h);
        ov.appendChild(sh);
        document.body.appendChild(ov);
        var close = function () {
            ov.classList.remove('show');
            setTimeout(function () { ov.remove(); }, 260);
        };
        ov.addEventListener('click', function (e) { if (e.target === ov) close(); });
        build(sh, close);
        requestAnimationFrame(function () { ov.classList.add('show'); });
    }

    function openLanguage() {
        sheet(settings.lang === 'en' ? 'Language' : 'اللغة', function (sh, close) {
            [['ar', 'العربية'], ['en', 'English']].forEach(function (l) {
                var b = document.createElement('button');
                b.className = 'epa-opt' + (settings.lang === l[0] ? ' on' : '');
                b.innerHTML = '<span></span><span>' + (settings.lang === l[0] ? '✓' : '') + '</span>';
                b.firstChild.textContent = l[1];
                b.addEventListener('click', function () {
                    settings.lang = l[0]; save();
                    applyLang(); sfx('click'); vibrate(12);
                    say(l[0] === 'en' ? 'Language: English' : 'اللغة: العربية');
                    close();
                });
                sh.appendChild(b);
            });
        });
    }

    function openRate() {
        var saved = 0;
        try { saved = parseInt(localStorage.getItem(RATE_KEY) || '0', 10) || 0; } catch (e) { /* */ }
        sheet('قيّم اللعبة', function (sh, close) {
            var val = saved;
            var wrap = document.createElement('div');
            wrap.className = 'epa-stars';
            var stars = [];
            for (var i = 1; i <= 5; i++) {
                (function (n) {
                    var b = document.createElement('button');
                    b.className = 'epa-star'; b.textContent = '★';
                    b.setAttribute('aria-label', n + ' stars');
                    b.addEventListener('click', function () { val = n; paintStars(); send.disabled = false; sfx('click'); vibrate(10); });
                    stars.push(b); wrap.appendChild(b);
                })(i);
            }
            function paintStars() { stars.forEach(function (s, idx) { s.classList.toggle('on', idx < val); }); }
            var send = document.createElement('button');
            send.className = 'epa-btn'; send.textContent = 'إرسال'; send.disabled = !val;
            send.addEventListener('click', function () {
                try { localStorage.setItem(RATE_KEY, String(val)); } catch (e) { /* */ }
                // اختياري: ابعت التقييم للسيرفر لو عملت handler (شوف README)
                var tok = document.querySelector('#af input[name="__RequestVerificationToken"]');
                if (tok) {
                    fetch('/?handler=Rate', {
                        method: 'POST',
                        headers: { 'RequestVerificationToken': tok.value, 'Content-Type': 'application/json' },
                        body: JSON.stringify({ stars: val })
                    }).catch(function () { /* handler not added yet - ignore */ });
                }
                sfx(val >= 4 ? 'win' : 'click');
                say('شكرًا على تقييمك ' + '★'.repeat(val));
                close();
            });
            paintStars();
            sh.appendChild(wrap); sh.appendChild(send);
        });
    }

    function openContact() {
        var subject = encodeURIComponent('El Prof Arena - دعم');
        var body = encodeURIComponent('\n\n---\n' + navigator.userAgent);
        window.location.href = 'mailto:' + CONTACT_EMAIL + '?subject=' + subject + '&body=' + body;
    }

    function openPrivacy() {
        if (typeof window.leave === 'function') window.leave(PRIVACY_URL, 1);
        else window.location.href = PRIVACY_URL;
    }

    function bindButtons() {
        var map = { langBtn: openLanguage, contactBtn: openContact, privacyBtn: openPrivacy, rateBtn: openRate };
        Object.keys(map).forEach(function (id) {
            var el = document.getElementById(id);
            if (el) el.addEventListener('click', function () { sfx('click'); vibrate(10); map[id](); });
        });
    }

    // ====== Global feedback: click sound + haptic on any button ======
    function bindGlobalFeedback() {
        document.addEventListener('click', function (e) {
            var el = e.target.closest && e.target.closest('button, a.row, a.pod, [data-tab]');
            if (!el) return;
            // switches & sheet buttons play their own sound
            if (el.closest('.sw') || el.closest('.epa-sheet') || el.id === 'langBtn' || el.id === 'rateBtn' || el.id === 'contactBtn' || el.id === 'privacyBtn') return;
            sfx('click'); vibrate(8);
        }, true);
    }

    // ====== init ======
    function init() {
        injectCss();
        bindSwitches();
        bindButtons();
        bindGlobalFeedback();
        armMusicOnGesture();
        if (settings.lang === 'en') applyLang();
        // when the tab is hidden, pause music
        document.addEventListener('visibilitychange', function () {
            if (document.hidden) stopMusic();
            else if (settings.music && musicStarted) playMusic();
        });
    }

    window.ElProfSettings = {
        get: get,
        sfx: sfx,
        vibrate: vibrate,
        notify: notify,
        t: t,
        applyLang: applyLang
    };

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
