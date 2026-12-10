(function () {
    // 共通ネットワーク状態監視スクリプト
    'use strict';

    const netIcon = document.getElementById('netIcon');
    const netStatusText = document.getElementById('netStatusText');
    if (!netIcon || !netStatusText) return;

    let consecutiveNetworkFailures = 0;

    // テキストは DOM の data-* 属性から取得して設定（文字化け回避）
    const networkStates = [
        { css: 'state-good', text: netStatusText.getAttribute('data-net-good') || '良好' },
        { css: 'state-unstable', text: netStatusText.getAttribute('data-net-unstable') || '不安定' },
        { css: 'state-disconnected', text: netStatusText.getAttribute('data-net-disconnected') || '切断' }
    ];

    function renderNetworkStatusByClass(cssClass) {
        const state = networkStates.find(s => s.css === cssClass) || networkStates[0];
        netIcon.classList.remove('state-good', 'state-unstable', 'state-disconnected');
        netIcon.classList.add(state.css);
        try {
            // 直接 textContent を設定するが、属性に日本語がある場合はそちらを優先して使う
            netStatusText.textContent = state.text || netStatusText.getAttribute('data-net-good') || '良好';
        } catch (ex) {
            // フォールバック
            netStatusText.innerText = netStatusText.getAttribute('data-net-good') || '良好';
        }
    }

    async function checkNetworkStatus() {
        if (!navigator.onLine) {
            consecutiveNetworkFailures = Math.max(consecutiveNetworkFailures, 2);
            renderNetworkStatusByClass('state-disconnected');
            return;
        }

        const timeoutMs = 5000;
        const slowMs = 1200;
        const controller = new AbortController();
        const timerId = setTimeout(() => controller.abort(), timeoutMs);
        const started = performance.now();

        try {
            const pingUrl = `/css/site.css?t=${Date.now()}`;
            const res = await fetch(pingUrl, {
                method: 'GET',
                cache: 'no-store',
                signal: controller.signal,
                headers: { 'Cache-Control': 'no-cache' }
            });

            const elapsed = performance.now() - started;
            if (!res.ok) throw new Error(`HTTP ${res.status}`);

            consecutiveNetworkFailures = 0;
            if (elapsed >= slowMs) renderNetworkStatusByClass('state-unstable');
            else renderNetworkStatusByClass('state-good');
        } catch (e) {
            consecutiveNetworkFailures += 1;
            if (consecutiveNetworkFailures >= 2) renderNetworkStatusByClass('state-disconnected');
            else renderNetworkStatusByClass('state-unstable');
        } finally {
            clearTimeout(timerId);
        }
    }

    // 初回チェック & ポーリング
    checkNetworkStatus();
    setInterval(checkNetworkStatus, 10000);
})();
