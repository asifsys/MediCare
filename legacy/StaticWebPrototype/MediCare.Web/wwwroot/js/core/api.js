(function (window) {
    const API_BASE = window.__MEDICARE_API__ || 'https://localhost:7201/api';

    const store = {
        get access() { return localStorage.getItem('mc.access'); },
        set access(v) { v ? localStorage.setItem('mc.access', v) : localStorage.removeItem('mc.access'); },
        get refresh() { return localStorage.getItem('mc.refresh'); },
        set refresh(v) { v ? localStorage.setItem('mc.refresh', v) : localStorage.removeItem('mc.refresh'); },
        get user() { try { return JSON.parse(localStorage.getItem('mc.user') || 'null'); } catch { return null; } },
        set user(v) { v ? localStorage.setItem('mc.user', JSON.stringify(v)) : localStorage.removeItem('mc.user'); }
    };

    function uuid() {
        if (crypto.randomUUID) return crypto.randomUUID().replace(/-/g, '');
        return 'xxxxxxxxxxxx4xxxyxxxxxxxxxxxxxxx'.replace(/[xy]/g, c => {
            const r = Math.random() * 16 | 0;
            return (c === 'x' ? r : (r & 0x3 | 0x8)).toString(16);
        });
    }

    let refreshing = null;

    async function request(method, url, data, opts = {}) {
        const headers = {
            'X-Correlation-Id': uuid(),
            ...(opts.headers || {})
        };
        if (!(data instanceof FormData)) headers['Content-Type'] = 'application/json';
        if (store.access) headers['Authorization'] = 'Bearer ' + store.access;
        if (opts.idempotencyKey) headers['Idempotency-Key'] = opts.idempotencyKey;

        const settings = {
            url: API_BASE + url,
            method,
            headers,
            data: data ? (data instanceof FormData ? data : JSON.stringify(data)) : undefined,
            processData: false,
            contentType: false,
            dataType: 'json'
        };

        try {
            return await $.ajax(settings);
        } catch (xhr) {
            if (xhr.status === 401 && store.refresh && !opts._retried) {
                refreshing = refreshing || doRefresh();
                const ok = await refreshing.finally(() => { refreshing = null; });
                if (ok) return request(method, url, data, { ...opts, _retried: true });
            }

            if (!opts.silent) {
                const msg = xhr.responseJSON?.error?.message
                    || xhr.responseJSON?.message
                    || xhr.statusText
                    || 'Unexpected error.';
                if (xhr.status === 403) Toast.warn('Access denied', msg);
                else if (xhr.status === 404) Toast.warn('Not found', msg);
                else if (xhr.status === 409) Toast.warn('Conflict', msg);
                else if (xhr.status === 429) Toast.warn('Too many requests', 'Please wait a moment and try again.');
                else if (xhr.status >= 500) Toast.error('Server error', 'The service is temporarily unavailable.');
                else if (xhr.status !== 401) Toast.error('Request failed', msg);
            }
            throw xhr;
        }
    }

    async function doRefresh() {
        try {
            const r = await $.ajax({
                url: API_BASE + '/auth/refresh',
                method: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({ refreshToken: store.refresh })
            });
            const data = r.data || r;
            store.access = data.accessToken;
            store.refresh = data.refreshToken;
            return true;
        } catch {
            window.Auth?.logout(true);
            return false;
        }
    }

    window.Api = {
        base: API_BASE,
        get: (u, o) => request('GET', u, null, o),
        post: (u, d, o) => request('POST', u, d, o),
        put: (u, d, o) => request('PUT', u, d, o),
        del: (u, o) => request('DELETE', u, null, o),
        tokens: store,
        uuid
    };
})(window);