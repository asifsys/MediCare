(function (window) {
    const ROUTES = {
        'dashboard': { page: 'dashboard', title: 'Dashboard' },
        'appointments': { page: 'appointments', title: 'Appointments' },
        'doctors': { page: 'doctors', title: 'Find a Doctor' },
        'reports': { page: 'reports', title: 'Medical Reports' },
        'billing': { page: 'billing', title: 'Billing' },
        'notifications': { page: 'notifications', title: 'Notifications' },
        'profile': { page: 'profile', title: 'Profile' }
    };

    function currentRoute() {
        const hash = location.hash || '#/dashboard';
        const clean = hash.replace(/^#\/?/, '').split('/')[0];
        return clean || 'dashboard';
    }

    function render() {
        if (!Auth.hasValidToken()) {
            LoginModal.show();
            return;
        }

        // Ensure app shell is visible
        $('#appShell').removeClass('d-none');

        const route = currentRoute();
        const config = ROUTES[route];

        Sidebar.setActive(route);

        if (!config) {
            Sidebar.setTitle('Not Found');
            $('#content').html(`
                <div class="empty-state">
                    <i class="bi bi-exclamation-circle"></i>
                    <h5>Page not found</h5>
                    <p>The page you're looking for doesn't exist.</p>
                    <a href="#/dashboard" class="btn btn-primary">Go to Dashboard</a>
                </div>`);
            return;
        }

        Sidebar.setTitle(config.title);
        const page = window.Pages?.[config.page];

        if (!page || typeof page.render !== 'function') {
            $('#content').html(`<div class="empty-state"><i class="bi bi-tools"></i>
                <p>This section is not yet implemented.</p></div>`);
            return;
        }

        try {
            page.render();
        } catch (e) {
            console.error(e);
            $('#content').html(`<div class="alert alert-danger">Failed to load page.</div>`);
        }
    }

    function start() {
        if (!Auth.hasValidToken()) return;

        $('#appShell').removeClass('d-none');
        $('#loginModal').modal?.('hide'); // safe if already gone

        Sidebar.render();
        Notifications.connect();

        if (!location.hash) {
            location.hash = '#/dashboard';
        } else {
            render();
        }
    }

    $(function () {
        window.addEventListener('hashchange', render);

        $('#btnLogout').on('click', () => Auth.logout(false));
        $('#btnToggleSidebar').on('click', () => Sidebar.toggleMobile());

        // Close sidebar on mobile after nav click
        $('#sidebarNav').on('click', 'a', () => {
            if (window.innerWidth < 992) Sidebar.toggleMobile();
        });

        // Periodic notification refresh every 60 seconds
        setInterval(() => {
            if (Auth.hasValidToken()) Notifications.loadRecent();
        }, 60000);
    });

    window.App = { start, render };
})(window);