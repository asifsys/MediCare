(function (window) {
    async function render() {
        $('#content').html(`
            <div class="card">
                <div class="card-header d-flex justify-content-between align-items-center">
                    <span>All Notifications</span>
                    <button class="btn btn-sm btn-outline-secondary" id="btnMarkAllReadPage">
                        <i class="bi bi-check2-all me-1"></i>Mark all read
                    </button>
                </div>
                <div id="notificationsPageList" class="list-group list-group-flush">
                    <div class="text-center py-5">
                        <div class="spinner-border text-primary"></div>
                    </div>
                </div>
            </div>
        `);

        $('#btnMarkAllReadPage').on('click', async () => {
            await Notifications.markAllRead();
            load();
        });

        load();
    }

    async function load() {
        try {
            const r = await Api.get('/notifications?page=1&size=50', { silent: true });
            const d = r.data || r;
            const list = d.items || [];

            if (!list.length) {
                $('#notificationsPageList').html(
                    `<div class="empty-state">
                        <i class="bi bi-inbox"></i>
                        <p>You have no notifications.</p>
                    </div>`);
                return;
            }

            const html = list.map(n => `
                <div class="list-group-item notif-row ${n.isRead ? '' : 'bg-light'}" data-id="${n.id}">
                    <div class="d-flex gap-3">
                        <div class="flex-shrink-0 pt-1">
                            <i class="bi ${iconFor(n.category)} fs-4 text-primary"></i>
                        </div>
                        <div class="flex-grow-1">
                            <div class="fw-semibold">${esc(n.title)}</div>
                            <div class="text-muted">${esc(n.body)}</div>
                            <div class="text-muted small mt-1">
                                <i class="bi bi-clock me-1"></i>
                                ${new Date(n.createdAt).toLocaleString()}
                            </div>
                        </div>
                        ${n.isRead ? '' : '<span class="badge bg-primary align-self-start">New</span>'}
                    </div>
                </div>
            `).join('');

            $('#notificationsPageList').html(html);

            $('#notificationsPageList').off('click', '.notif-row').on('click', '.notif-row', async function () {
                const id = $(this).data('id');
                await Api.post(`/notifications/${id}/read`, {}, { silent: true });
                Notifications.loadRecent();
                load();
            });
        } catch {
            $('#notificationsPageList').html(
                `<div class="text-center text-danger py-5">Failed to load notifications.</div>`);
        }
    }

    function iconFor(cat) {
        switch ((cat || '').toLowerCase()) {
            case 'appointment': return 'bi-calendar2-check';
            case 'payment': return 'bi-credit-card';
            case 'report': return 'bi-file-medical';
            default: return 'bi-bell';
        }
    }

    function esc(s) {
        return String(s ?? '').replace(/[&<>"']/g, c =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    window.Pages = window.Pages || {};
    window.Pages.notifications = { render };
})(window);