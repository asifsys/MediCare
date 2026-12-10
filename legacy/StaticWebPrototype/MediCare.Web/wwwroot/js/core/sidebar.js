(function (window) {
    const NAV_BY_ROLE = {
        Patient: [
            { section: 'Main' },
            { icon: 'bi-speedometer2', label: 'Dashboard', href: '#/dashboard' },
            { icon: 'bi-calendar2-check', label: 'Appointments', href: '#/appointments' },
            { icon: 'bi-person-badge', label: 'Find Doctor', href: '#/doctors' },
            { icon: 'bi-file-medical', label: 'My Reports', href: '#/reports' },
            { icon: 'bi-credit-card', label: 'Billing', href: '#/billing' },
            { section: 'Account' },
            { icon: 'bi-bell', label: 'Notifications', href: '#/notifications' },
            { icon: 'bi-person', label: 'Profile', href: '#/profile' }
        ],
        Doctor: [
            { section: 'Main' },
            { icon: 'bi-speedometer2', label: 'Dashboard', href: '#/dashboard' },
            { icon: 'bi-calendar2-check', label: 'Appointments', href: '#/appointments' },
            { icon: 'bi-people', label: 'My Patients', href: '#/patients' },
            { icon: 'bi-file-medical', label: 'Reports', href: '#/reports' },
            { icon: 'bi-clock-history', label: 'Availability', href: '#/availability' },
            { section: 'Account' },
            { icon: 'bi-bell', label: 'Notifications', href: '#/notifications' },
            { icon: 'bi-person', label: 'Profile', href: '#/profile' }
        ],
        Admin: [
            { section: 'Overview' },
            { icon: 'bi-speedometer2', label: 'Dashboard', href: '#/dashboard' },
            { icon: 'bi-people', label: 'Users', href: '#/users' },
            { icon: 'bi-calendar2-check', label: 'Appointments', href: '#/appointments' },
            { section: 'Finance' },
            { icon: 'bi-credit-card', label: 'Invoices', href: '#/billing' },
            { section: 'Operations' },
            { icon: 'bi-file-medical', label: 'Reports', href: '#/reports' },
            { icon: 'bi-person-badge', label: 'Doctors', href: '#/doctors' },
            { icon: 'bi-bell', label: 'Notifications', href: '#/notifications' }
        ]
    };

    function render() {
        const role = Auth.currentRole();
        const items = NAV_BY_ROLE[role] || NAV_BY_ROLE.Patient;
        const $nav = $('#sidebarNav');
        $nav.empty();

        items.forEach(item => {
            if (item.section) {
                $nav.append(`<div class="nav-section">${item.section}</div>`);
            } else {
                $nav.append(`
                    <a href="${item.href}" data-route="${item.href.replace('#/', '')}">
                        <i class="bi ${item.icon}"></i>
                        <span>${item.label}</span>
                    </a>
                `);
            }
        });

        // Apply user identity
        const name = Auth.currentUserName();
        $('#sidebarUserName').text(name);
        $('#topbarUserName').text(name.split(' ')[0]);
        $('#sidebarUserRole').text(role);
        $('#sidebarAvatar').text(name.charAt(0).toUpperCase());
    }

    function setActive(route) {
        $('#sidebarNav a').removeClass('active');
        $(`#sidebarNav a[data-route="${route}"]`).addClass('active');
    }

    function setTitle(title) {
        $('#pageTitle').text(title);
    }

    function toggleMobile() {
        $('#sidebar').toggleClass('show');
    }

    window.Sidebar = { render, setActive, setTitle, toggleMobile };
})(window);