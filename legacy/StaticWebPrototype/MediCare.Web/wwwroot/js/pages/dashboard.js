(function (window) {
    async function render() {
        const role = Auth.currentRole();
        const userId = Auth.currentUserId();
        const name = Auth.currentUserName().split(' ')[0];

        $('#content').html(`
            <div class="mb-4">
                <h4 class="fw-bold mb-1">Welcome back, ${esc(name)}</h4>
                <p class="text-muted mb-0">Here's what's happening with your account today.</p>
            </div>

            <div class="row g-3 mb-4" id="dashboardStats">
                ${statCard('calendar2-check', 'primary', 'Appointments', '—', 'loading...')}
                ${statCard('file-medical', 'success', 'Reports', '—', 'loading...')}
                ${statCard('credit-card', 'warning', 'Unpaid Invoices', '—', 'loading...')}
                ${statCard('bell', 'info', 'Notifications', '—', 'loading...')}
            </div>

            <div class="row g-3">
                <div class="col-lg-8">
                    <div id="recentAppointments"></div>
                </div>
                <div class="col-lg-4">
                    <div class="card">
                        <div class="card-header">
                            <i class="bi bi-lightning-charge-fill text-warning me-2"></i>Quick Actions
                        </div>
                        <div class="card-body d-grid gap-2">
                            ${quickActions(role)}
                        </div>
                    </div>
                </div>
            </div>
        `);

        // Load stats in parallel
        Promise.allSettled([
            loadAppointmentCount(),
            loadReportCount(),
            loadUnpaidCount(),
            loadNotificationCount()
        ]);

        // Recent appointments grid
        new DynamicGrid({
            el: '#recentAppointments',
            title: 'Recent Appointments',
            url: '/appointments/mine',
            pageSize: 5,
            columns: [
                { key: 'appointmentNo', title: 'Appt #', width: '130px' },
                { key: 'doctorNameSnapshot', title: 'Doctor' },
                { key: 'scheduledAtUtc', title: 'Date', render: v => formatDate(v) },
                { key: 'status', title: 'Status', render: v => statusBadge(v) }
            ],
            onRowClick: row => location.hash = `#/appointments/${row.id}`
        });
    }

    function statCard(icon, color, label, value, hint) {
        return `
            <div class="col-sm-6 col-xl-3">
                <div class="stat-card">
                    <div class="stat-icon bg-${color}-subtle text-${color}">
                        <i class="bi bi-${icon}"></i>
                    </div>
                    <div>
                        <div class="stat-value" data-stat="${label}">${value}</div>
                        <div class="stat-label">${label}</div>
                        <div class="text-muted" style="font-size:.72rem;">${hint}</div>
                    </div>
                </div>
            </div>`;
    }

    function quickActions(role) {
        if (role === 'Doctor') {
            return `
                <a href="#/appointments" class="btn btn-outline-primary"><i class="bi bi-calendar-plus me-2"></i>View Schedule</a>
                <a href="#/reports" class="btn btn-outline-success"><i class="bi bi-file-earmark-plus me-2"></i>Upload Report</a>
                <a href="#/availability" class="btn btn-outline-secondary"><i class="bi bi-clock me-2"></i>Manage Availability</a>`;
        }
        if (role === 'Admin') {
            return `
                <a href="#/users" class="btn btn-outline-primary"><i class="bi bi-people me-2"></i>Manage Users</a>
                <a href="#/billing" class="btn btn-outline-success"><i class="bi bi-credit-card me-2"></i>Invoices</a>
                <a href="#/doctors" class="btn btn-outline-secondary"><i class="bi bi-person-badge me-2"></i>Verify Doctors</a>`;
        }
        return `
            <a href="#/doctors" class="btn btn-primary"><i class="bi bi-search me-2"></i>Book Appointment</a>
            <a href="#/appointments" class="btn btn-outline-primary"><i class="bi bi-calendar-check me-2"></i>My Appointments</a>
            <a href="#/reports" class="btn btn-outline-success"><i class="bi bi-file-medical me-2"></i>My Reports</a>`;
    }

    async function loadAppointmentCount() {
        try {
            const r = await Api.get('/appointments/mine?page=1&size=1', { silent: true });
            const d = r.data || r;
            setStat('Appointments', d.total ?? 0, `${d.total ?? 0} total`);
        } catch { }
    }
    async function loadReportCount() {
        try {
            const r = await Api.get('/reports?page=1&size=1', { silent: true });
            const d = r.data || r;
            setStat('Reports', d.total ?? 0, `${d.total ?? 0} available`);
        } catch { }
    }
    async function loadUnpaidCount() {
        try {
            const r = await Api.get('/payments/invoices?status=Issued&page=1&size=1', { silent: true });
            const d = r.data || r;
            setStat('Unpaid Invoices', d.total ?? 0, 'payment pending');
        } catch { }
    }
    async function loadNotificationCount() {
        try {
            const r = await Api.get('/notifications?unreadOnly=true&page=1&size=1', { silent: true });
            const d = r.data || r;
            setStat('Notifications', d.unreadCount ?? 0, 'unread');
        } catch { }
    }

    function setStat(label, value, hint) {
        const $card = $(`[data-stat="${label}"]`).closest('.stat-card');
        $card.find('.stat-value').text(value);
        $card.find('.text-muted').text(hint);
    }

    function formatDate(v) {
        if (!v) return '';
        const d = new Date(v);
        return d.toLocaleDateString() + ' ' + d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    }

    function statusBadge(status) {
        const map = {
            Pending: 'warning', Confirmed: 'info', InProgress: 'primary',
            Completed: 'success', Cancelled: 'secondary', NoShow: 'danger'
        };
        const color = map[status] || 'secondary';
        return `<span class="badge bg-${color}-subtle text-${color} border border-${color}-subtle">${status}</span>`;
    }

    function esc(s) {
        return String(s ?? '').replace(/[&<>"']/g, c =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    window.Pages = window.Pages || {};
    window.Pages.dashboard = { render };
})(window);