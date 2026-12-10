(function (window) {
    const API_BASE = (window.__MEDICARE__ && window.__MEDICARE__.apiBase) || 'http://localhost:7201/api';

    // const store = {
    //     get access()  { return localStorage.getItem('mc.access'); },
    //     set access(v) { v ? localStorage.setItem('mc.access', v) : localStorage.removeItem('mc.access'); },
    //     get refresh() { return localStorage.getItem('mc.refresh'); },
    //     set refresh(v){ v ? localStorage.setItem('mc.refresh', v) : localStorage.removeItem('mc.refresh'); },
    //     get user()    { try { return JSON.parse(localStorage.getItem('mc.user') || 'null'); } catch { return null; } },
    //     set user(v)   { v ? localStorage.setItem('mc.user', JSON.stringify(v)) : localStorage.removeItem('mc.user'); }
    // };


    const store = {
        get access() {
            return sessionStorage.getItem('mc.access');
        },
        set access(v) {
            if (v) sessionStorage.setItem('mc.access', v);
            else sessionStorage.removeItem('mc.access');
        },

        get refresh() {
            return sessionStorage.getItem('mc.refresh');
        },
        set refresh(v) {
            if (v) sessionStorage.setItem('mc.refresh', v);
            else sessionStorage.removeItem('mc.refresh');
        },

        get user() {
            try {
                return JSON.parse(sessionStorage.getItem('mc.user') || 'null');
            } catch {
                return null;
            }
        },
        set user(v) {
            if (v) sessionStorage.setItem('mc.user', JSON.stringify(v));
            else sessionStorage.removeItem('mc.user');
        }
    };


    function uuid() {
        if (crypto.randomUUID) return crypto.randomUUID().replace(/-/g, '');
        return 'xxxxxxxxxxxx4xxxyxxxxxxxxxxxxxxx'.replace(/[xy]/g, c => {
            const r = Math.random() * 16 | 0;
            return (c === 'x' ? r : (r & 0x3 | 0x8)).toString(16);
        });
    }

    let refreshing = null;

    // The last requests (method, URL, status, correlation id) are kept for this browser tab so the Admin > Correlation
    // page can show the id of a failed call without opening DevTools.
    function remember(method, url, status, id) {
        try {
            const list = JSON.parse(sessionStorage.getItem('mc.recent') || '[]');
            list.unshift({ t: new Date().toISOString(), method, url: url.split('?')[0], status, id });
            sessionStorage.setItem('mc.recent', JSON.stringify(list.slice(0, 40)));
        } catch { }
    }
    const recent = () => { try { return JSON.parse(sessionStorage.getItem('mc.recent') || '[]'); } catch { return []; } };

    async function request(method, url, data, opts = {}) {
        const headers = { 'X-Correlation-Id': uuid(), ...(opts.headers || {}) };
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
            const jq = $.ajax(settings);
            const result = await jq;
            remember(method, url, jq.status, jq.getResponseHeader('X-Correlation-Id') || headers['X-Correlation-Id']);
            return result;
        } catch (xhr) {
            if (xhr.status === 401 && store.refresh && !opts._retried) {
                refreshing = refreshing || doRefresh();
                const ok = await refreshing.finally(() => { refreshing = null; });
                if (ok) return request(method, url, data, { ...opts, _retried: true });
            }
            const correlationId = xhr.getResponseHeader?.('X-Correlation-Id')
                || xhr.responseJSON?.traceId || headers['X-Correlation-Id'];
            remember(method, url, xhr.status, correlationId);
            if (xhr.status >= 500) {
                console.error('[MediCare API error]', {
                    method, url, status: xhr.status, correlationId,
                    response: xhr.responseJSON || xhr.responseText
                });
            }
            if (!opts.silent) {
                const msg = errorMessage(xhr);
                const reference = correlationId ? ` Reference ID: ${correlationId}` : '';
                if (xhr.status === 0) {
                    // Status 0 means the browser never got an HTTP answer at all: this is the "network error".
                    Toast.error('Cannot reach the server',
                        `The request to ${API_BASE}${url} did not get a response. Check that the gateway (port 7201) and the service are running, ` +
                        `and that this site is opened at http://localhost:5000 (the gateway only accepts configured origins).`);
                }
                else if (xhr.status === 403)      Toast.warn('Access denied', msg + reference);
                else if (xhr.status === 404) Toast.warn('Not found', msg + reference);
                else if (xhr.status === 409) Toast.warn('Conflict', msg + reference);
                else if (xhr.status === 429) Toast.warn('Too many requests', 'Please wait and try again.' + reference);
                else if (xhr.status === 502 || xhr.status === 503 || xhr.status === 504)
                    Toast.error('Service not available', 'The service behind ' + url.split('?')[0].split('/').slice(0, 2).join('/') + ' is not running or not reachable (HTTP ' + xhr.status + '). Start it and try again.' + reference);
                else if (xhr.status >= 500)  Toast.error('Server error', msg + reference);
                else if (xhr.status !== 401) Toast.error('Request failed', msg + reference);
            }
            throw xhr;
        }
    }

    // Services answer errors in two shapes: {error:{message}} and {error:"text"}; ASP.NET validation uses {title, errors}.
    function errorMessage(xhr) {
        const j = xhr.responseJSON;
        const e = j && j.error;
        const fromErrors = j && j.errors ? Object.values(j.errors).flat().join(' ') : '';
        return (typeof e === 'string' ? e : (e && e.message))
            || (j && (j.message || fromErrors || j.title))
            || (xhr.status === 0 ? 'No response from the server.' : (xhr.statusText || 'Unexpected error.'));
    }

    // Downloads a file (for example the Excel report). A plain <a href> cannot send the Authorization header,
    // so the file is fetched with the token and handed to the browser as a blob.
    async function download(url, fallbackName) {
        const send = () => fetch(API_BASE + url, {
            headers: { 'Authorization': 'Bearer ' + (store.access || ''), 'X-Correlation-Id': uuid() }
        });
        let res;
        try { res = await send(); }
        catch {
            Toast.error('Cannot reach the server', 'The download request did not get a response. Is the gateway running?');
            throw new Error('network');
        }
        if (res.status === 401 && store.refresh) {
            refreshing = refreshing || doRefresh();
            const ok = await refreshing.finally(() => { refreshing = null; });
            if (ok) res = await send();
        }
        if (!res.ok) {
            let msg = 'Download failed (' + res.status + ').';
            try { const j = await res.json(); msg = (j.error && (j.error.message || j.error)) || msg; } catch {}
            Toast.error('Download failed', msg);
            throw new Error(msg);
        }
        const blob = await res.blob();
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = fallbackName || 'download';
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(a.href), 2000);
    }

    async function doRefresh() {
        try {
            const r = await $.ajax({
                url: API_BASE + '/auth/refresh',
                method: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({ refreshToken: store.refresh })
            });
            const d = r.data || r;
            store.access = d.accessToken;
            store.refresh = d.refreshToken;
            return true;
        } catch { window.Auth?.logout(true); return false; }
    }

    window.Api = {
        base: API_BASE,
        get:  (u, o) => request('GET', u, null, o),
        post: (u, d, o) => request('POST', u, d, o),
        put:  (u, d, o) => request('PUT', u, d, o),
        del:  (u, o) => request('DELETE', u, null, o),
        download,
        errorMessage,
        recent,
        tokens: store,
        uuid
    };
})(window);
