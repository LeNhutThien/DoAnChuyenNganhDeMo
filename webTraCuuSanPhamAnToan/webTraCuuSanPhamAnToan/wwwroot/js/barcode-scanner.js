(function () {
    const startBtn = document.getElementById('startScanBtn');
    const stopBtn = document.getElementById('stopScanBtn');
    const switchBtn = document.getElementById('switchCamBtn');
    const modal = document.getElementById('scannerPanel');
    const viewport = document.getElementById('scannerViewport');
    const video = document.getElementById('scannerVideo');
    const reticle = document.getElementById('scannerReticle');
    const fallbackBox = document.getElementById('scannerFallback');
    const statusEl = document.getElementById('scannerStatus');
    const barcodeInput = document.getElementById('barcodeInput');
    const barcodeForm = document.getElementById('barcodeForm');
    const autoSubmitCb = document.getElementById('autoSubmitScan');

    if (!startBtn || !modal || !video || !barcodeInput || !barcodeForm) return;

    let stream = null;
    let scanning = false;
    let rafId = null;
    let lastDetectTime = 0;
    let facingMode = 'environment';
    let cameraIndex = 0;
    let availableCameras = [];
    let html5Scanner = null;
    let usingFallback = false;
    let isSubmitting = false;

    function setStatus(message, isError) {
        if (!statusEl) return;
        statusEl.textContent = message;
        statusEl.className = isError ? 'scanner-status error' : 'scanner-status';
    }

    function playBeep() {
        try {
            const AudioCtx = window.AudioContext || window.webkitAudioContext;
            if (!AudioCtx) return;
            const ctx = new AudioCtx();
            const osc = ctx.createOscillator();
            const gain = ctx.createGain();
            osc.type = 'sine';
            osc.frequency.value = 1046;
            gain.gain.value = 0.08;
            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start();
            osc.stop(ctx.currentTime + 0.1);
        } catch { /* ignore audio restrictions */ }
    }

    // Fast checksum check to reject partial/noisy EAN-13, EAN-8, and UPC-A misreads
    function isPlausibleBarcode(code) {
        if (!/^[0-9]+$/.test(code)) return code.length >= 4;
        if (code.length === 13 || code.length === 8 || code.length === 12) {
            const digits = code.split('').map(Number);
            const check = digits.pop();
            let sum = 0;
            const reversed = digits.reverse();
            for (let i = 0; i < reversed.length; i++) {
                sum += reversed[i] * (i % 2 === 0 ? 3 : 1);
            }
            return ((10 - (sum % 10)) % 10) === check;
        }
        return code.length >= 4;
    }

    function setModeUI(mode) {
        if (mode === 'native') {
            video.hidden = false;
            if (reticle) reticle.hidden = false;
            if (fallbackBox) fallbackBox.hidden = true;
            if (viewport) viewport.classList.remove('fallback-mode');
        } else if (mode === 'fallback') {
            video.hidden = true;
            if (reticle) reticle.hidden = true;
            if (fallbackBox) fallbackBox.hidden = false;
            if (viewport) viewport.classList.add('fallback-mode');
        } else {
            video.hidden = true;
            if (reticle) reticle.hidden = true;
            if (fallbackBox) fallbackBox.hidden = true;
            if (viewport) viewport.classList.remove('fallback-mode');
        }
    }

    async function stopScanner() {
        scanning = false;
        if (rafId !== null) {
            cancelAnimationFrame(rafId);
            rafId = null;
        }
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            stream = null;
        }
        video.srcObject = null;
        if (html5Scanner) {
            try {
                if (html5Scanner.isScanning) await html5Scanner.stop();
                await html5Scanner.clear();
            } catch { /* ignore */ }
            html5Scanner = null;
        }
        usingFallback = false;
        setModeUI('idle');
        modal.hidden = true;
        startBtn.disabled = false;
    }

    async function onDetected(rawCode) {
        const code = (rawCode || '').trim();
        if (!code || !scanning || isSubmitting) return;
        if (!isPlausibleBarcode(code)) return;

        isSubmitting = true;
        playBeep();
        if (navigator.vibrate) navigator.vibrate(90);
        barcodeInput.value = code;
        setStatus(`Đã quét được mã: ${code}`, false);
        await stopScanner();

        if (!autoSubmitCb || autoSubmitCb.checked) {
            barcodeForm.submit();
        } else {
            isSubmitting = false;
            barcodeInput.focus();
        }
    }

    async function startNativeScanner() {
        const preferredFormats = ['ean_13', 'ean_8', 'upc_a', 'upc_e', 'code_128', 'code_39'];
        let formats = preferredFormats;
        if (typeof window.BarcodeDetector.getSupportedFormats === 'function') {
            const supported = await window.BarcodeDetector.getSupportedFormats();
            const filtered = preferredFormats.filter(f => supported.includes(f));
            if (filtered.length > 0) formats = filtered;
        }
        const detector = new window.BarcodeDetector({ formats });

        stream = await navigator.mediaDevices.getUserMedia({
            video: {
                facingMode: { ideal: facingMode },
                width: { ideal: 1280 },
                height: { ideal: 720 }
            },
            audio: false
        });

        setModeUI('native');
        video.srcObject = stream;
        await video.play();
        scanning = true;
        setStatus('Đưa mã vạch vào giữa khung xanh (giữ cách 10–20 cm, đủ sáng)...', false);

        const tick = async (timestamp) => {
            if (!scanning) return;
            // ~15 fps native scanning for instant detection
            if (timestamp - lastDetectTime >= 65 && video.readyState >= 2) {
                lastDetectTime = timestamp;
                try {
                    const barcodes = await detector.detect(video);
                    if (barcodes && barcodes.length > 0 && barcodes[0].rawValue) {
                        await onDetected(barcodes[0].rawValue);
                        return;
                    }
                } catch { /* ignore transient decode errors */ }
            }
            rafId = requestAnimationFrame(tick);
        };
        rafId = requestAnimationFrame(tick);
    }

    function loadScript(src) {
        return new Promise((resolve, reject) => {
            if (window.Html5Qrcode) { resolve(); return; }
            const script = document.createElement('script');
            script.src = src;
            script.async = true;
            script.onload = () => resolve();
            script.onerror = () => reject(new Error('Không tải được thư viện quét dự phòng.'));
            document.head.appendChild(script);
        });
    }

    async function startFallbackScanner() {
        usingFallback = true;
        setModeUI('fallback');
        setStatus('Đang tải bộ quét mã vạch tốc độ cao...', false);
        await loadScript('https://unpkg.com/html5-qrcode@2.3.8/html5-qrcode.min.js');

        // Restrict decoders strictly to 1D product barcodes for much faster scanning
        const F = window.Html5QrcodeSupportedFormats;
        const barcodeFormats = F ? [F.EAN_13, F.EAN_8, F.UPC_A, F.UPC_E, F.CODE_128, F.CODE_39] : undefined;

        html5Scanner = new window.Html5Qrcode('scannerFallback', {
            formatsToSupport: barcodeFormats,
            useBarCodeDetectorIfSupported: true,
            verbose: false
        });

        try {
            availableCameras = await window.Html5Qrcode.getCameras();
        } catch {
            availableCameras = [];
        }

        let cameraConfig;
        if (availableCameras.length > 1) {
            cameraConfig = availableCameras[cameraIndex % availableCameras.length].id;
        } else {
            cameraConfig = { facingMode };
        }

        const scanConfig = {
            fps: 20,
            disableFlip: true,
            qrbox: (viewfinderWidth, viewfinderHeight) => ({
                width: Math.max(220, Math.min(440, Math.floor(viewfinderWidth * 0.86))),
                height: Math.max(120, Math.min(220, Math.floor(viewfinderHeight * 0.56)))
            }),
            videoConstraints: {
                facingMode: { ideal: facingMode },
                width: { ideal: 1280 },
                height: { ideal: 720 }
            }
        };

        scanning = true;
        await html5Scanner.start(
            cameraConfig,
            scanConfig,
            (decodedText) => { onDetected(decodedText); },
            () => { /* ignore non-match frames */ }
        );
        setStatus('Đưa mã vạch ngang vào giữa khung trắng (giữ thẳng, đủ ánh sáng)...', false);
    }

    async function startScanner() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            modal.hidden = false;
            setModeUI('idle');
            setStatus('Trình duyệt không hỗ trợ truy cập camera hoặc trang chưa chạy qua HTTPS / localhost.', true);
            return;
        }

        isSubmitting = false;
        modal.hidden = false;
        startBtn.disabled = true;
        setModeUI('idle');
        setStatus('Đang mở camera...', false);

        try {
            if ('BarcodeDetector' in window) {
                await startNativeScanner();
            } else {
                await startFallbackScanner();
            }
        } catch (err) {
            const msg = err && err.name === 'NotAllowedError'
                ? 'Bạn đã từ chối quyền truy cập camera. Hãy cấp quyền camera cho trình duyệt rồi thử lại.'
                : err && err.name === 'NotFoundError'
                    ? 'Không tìm thấy webcam/camera trên thiết bị này.'
                    : `Không mở được camera: ${err && err.message ? err.message : 'lỗi không xác định'}.`;
            await stopScanner();
            modal.hidden = false;
            setModeUI('idle');
            setStatus(msg, true);
        }
    }

    startBtn.addEventListener('click', startScanner);
    if (stopBtn) stopBtn.addEventListener('click', stopScanner);
    if (switchBtn) {
        switchBtn.addEventListener('click', async () => {
            facingMode = facingMode === 'environment' ? 'user' : 'environment';
            if (availableCameras.length > 1) cameraIndex = (cameraIndex + 1) % availableCameras.length;
            if (scanning || usingFallback) {
                await stopScanner();
                await startScanner();
            }
        });
    }

    window.addEventListener('pagehide', stopScanner);
    window.addEventListener('beforeunload', stopScanner);

    if (modal.dataset.autoScan === 'true') {
        startScanner();
    }
})();
