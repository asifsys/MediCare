(function (window) {
    function decode(token) {
        try {
            const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
            return JSON.parse(decodeURIComponent(escape(atob(payload))));
        } catch { return null; }
    }

    function hasValidToken() {
        const t = Api.tokens.access;
        if (!t) return false;
        const p = decode(t);
        return p?.exp && p.exp * 1000 > Date.now() + 5000;
    }

    function currentUserId() { return decode(Api.tokens.access || '')?.sub || null; }
    // The role comes from the signed JWT first (what the API itself trusts); the stored user object is only a
    // fallback. Returns null when nobody is signed in. NOTE: this is for showing/hiding screens only - the APIs
    // enforce the real permissions on every request.
    function currentRole() {
        const claim = decode(Api.tokens.access || '')?.role;
        return (Array.isArray(claim) ? claim[0] : claim) || Api.tokens.user?.role || null;
    }

    // Page guard: renders an "access restricted" panel and returns false when the signed-in role is not allowed.
    function requireRole(allowed, selector) {
        const role = currentRole();
        if (role && allowed.includes(role)) return true;
        $(selector || '#content').html(
            '<div class="alert alert-warning m-4"><i class="bi bi-shield-lock me-2"></i>' +
            '<strong>Access restricted.</strong> This page is for ' + allowed.join(' / ') + ' accounts. ' +
            'You are signed in as <strong>' + (role || 'nobody') + '</strong>. <a href="/" class="alert-link">Back to dashboard</a></div>');
        return false;
    }
    function currentUserName() {
        const u = Api.tokens.user;
        return u?.fullName || u?.email || 'User';
    }

    function logout(silent) {
        const rt = Api.tokens.refresh;
        if (rt && !silent) {
            Api.post('/auth/logout', { refreshToken: rt }, { silent: true }).catch(() => {});
        }
        Api.tokens.access = null;
        Api.tokens.refresh = null;
        Api.tokens.user = null;
        if (window.Notifications) Notifications.disconnect();
        location.reload();
    }

    window.Auth = { hasValidToken, currentUserId, currentRole, requireRole, currentUserName, logout, decode };
})(window);