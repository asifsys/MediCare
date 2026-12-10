// (function (window) {
//     function render() {
//         const role = Auth.currentRole();

//         // Filter nav items by role using the data-roles attribute rendered by Razor
//         $('#sidebarNav a.nav-item-role').each(function () {
//             const roles = ($(this).data('roles') || '').split(',').map(s => s.trim());
//             $(this).toggle(roles.includes(role));
//         });

//         // Mark the active page
//         const path = location.pathname.replace(/\/$/, '') || '/';
//         $('#sidebarNav a').each(function () {
//             const href = ($(this).data('href') || '').replace(/\/$/, '') || '/';
//             $(this).toggleClass('active', href === path);
//         });

//         // User identity
//         const name = Auth.currentUserName();
//         $('#sidebarUserName').text(name);
//         $('#topbarUserName').text(name.split(' ')[0]);
//         $('#sidebarUserRole').text(role);
//         $('#sidebarAvatar').text(name.charAt(0).toUpperCase());
//     }

//     function toggleMobile() {
//         $('#sidebar').toggleClass('show');
//     }



//     window.Sidebar = { render, toggleMobile };
// }


// )(window);


(function (window) {
    'use strict';

    function render() {
        const role = Auth.currentRole() || '';
        const name = Auth.currentUserName() || 'User';

        // Filter navigation items based on the user's role.
        $('#sidebarNav a.nav-item-role').each(function () {
            const roles = String($(this).data('roles') || '')
                .split(',')
                .map(s => s.trim())
                .filter(Boolean);

            $(this).toggle(
                roles.length === 0 || roles.includes(role)
            );
        });

        // Mark the active page.
        setActive();

        // Display user identity.
        $('#sidebarUserName').text(name);
        $('#topbarUserName').text(name.split(/\s+/)[0]);
        $('#sidebarUserRole').text(role);
        $('#sidebarAvatar').text(name.charAt(0).toUpperCase());
    }

    // Mark the matching navigation link as active.
    function setActive(path) {
        const currentPath = normalizePath(path || window.location.pathname);

        $('#sidebarNav a').each(function () {
            const href = $(this).data('href') || $(this).attr('href') || '';
            const normalizedHref = normalizePath(href);

            $(this).toggleClass(
                'active',
                normalizedHref === currentPath
            );

            if (normalizedHref === currentPath) {
                $(this).attr('aria-current', 'page');
            } else {
                $(this).removeAttr('aria-current');
            }
        });
    }

    // Normalize paths by removing trailing slashes.
    function normalizePath(path) {
        if (!path) return '/';

        try {
            path = new URL(path, window.location.origin).pathname;
        } catch {
            // Keep the original path if URL parsing fails.
        }

        path = path.replace(/\/+$/, '');
        return path || '/';
    }

    // Update the page title if the matching element exists.
    function setTitle(title) {
        if (!title) return;

        document.title = title;

        $('#pageTitle, #topbarTitle, [data-page-title]')
            .first()
            .text(title);
    }

    function toggleMobile() {
        $('#sidebar').toggleClass('show');
    }

    // Export all methods expected by app.js.
    window.Sidebar = {
        render: render,
        setActive: setActive,
        setTitle: setTitle,
        toggleMobile: toggleMobile
    };

})(window);

