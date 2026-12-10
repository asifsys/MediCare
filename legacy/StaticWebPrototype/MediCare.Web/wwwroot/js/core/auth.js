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
        if (!p?.exp) return false;
        return p.exp * 1000 > Date.now() + 5000;
    }

    function currentUserId() {
        const p = decode(Api.tokens.access || '');
        return p?.sub || null;
    }

    function currentRole() {
        return Api.tokens.user?.role || 'Patient';
    }

    function currentUserName() {
        const u = Api.tokens.user;
        return u?.fullName || u?.email || 'User';
    }

    function logout(silent) {
        const rt = Api.tokens.refresh;
        if (rt && !silent) {
            Api.post('/auth/logout', { refreshToken: rt }, { silent: true }).catch(() => { });
        }
        Api.tokens.access = null;
        Api.tokens.refresh = null;
        Api.tokens.user = null;
        if (window.Notifications) Notifications.disconnect();
        location.reload();
    }

    window.Auth = {
        hasValidToken,
        currentUserId,
        currentRole,
        currentUserName,
        logout,
        decode
    };
})(window);