(function (window) {
    // Pages register work with App.onReady(fn). It runs as soon as the user is signed in: immediately when they
    // already are, or right after they sign in (the page is not reloaded after login).
    let started = false;
    const queue = [];
    function onReady(fn) {
        if (started) fn();
        else queue.push(fn);
    }

    function start() {
        if (!Auth.hasValidToken()) return;

        $('#appShell').removeClass('d-none');

        Sidebar.render();
        Notifications.connect();

        started = true;
        queue.splice(0).forEach(fn => { try { fn(); } catch (e) { console.error(e); } });
        // A patient must have a profile before booking; ask for it right after login.
        if (window.Profile) Profile.ensure();

        // Periodic notification refresh every 60 seconds
        setInterval(() => {
            if (Auth.hasValidToken()) Notifications.loadRecent();
        }, 60000);
    }

    $(function () {
        $('#btnLogout').on('click', () => Auth.logout(false));
        $('#btnToggleSidebar').on('click', () => Sidebar.toggleMobile());

        // Close sidebar on mobile after a nav click
        $('#sidebarNav').on('click', 'a', () => {
            if (window.innerWidth < 992) Sidebar.toggleMobile();
        });
    });

    window.App = { start, onReady };
})(window);

