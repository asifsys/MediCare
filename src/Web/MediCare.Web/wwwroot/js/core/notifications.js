(function (window) {
    let connection = null;
    let items = [];

    async function connect() {
        if (!Auth.hasValidToken()) return;

        if (!window.signalR ||
            typeof window.signalR.HubConnectionBuilder !== 'function') {
            console.error('[SignalR] Library failed to load.');
            return;
        }

        if (connection && connection.state !== 'Disconnected') return;

        const signalR = window.signalR;

    // Keep the existing HubConnectionBuilder code below this point.

        if (connection && connection.state !== 'Disconnected') return;

        connection = new signalR.HubConnectionBuilder()
            .withUrl(((window.__MEDICARE__ && window.__MEDICARE__.notifHub) || 'http://localhost:7201/hubs/notifications') + '?access_token=' + Api.tokens.access)
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        connection.on('notification', payload => {
            Toast.info(payload.title, payload.body);
            loadRecent();
        });

        connection.onreconnected(() => console.log('[SignalR] reconnected'));
        connection.onclose(() => console.log('[SignalR] closed'));

        try {
            await connection.start();
            console.log('[SignalR] connected');
            loadRecent();
        } catch (e) {
            console.warn('[SignalR] failed to connect', e);
            setTimeout(connect, 5000);
        }
    }

    function disconnect() {
        if (connection) {
            connection.stop().catch(() => { });
            connection = null;
        }
    }

    async function loadRecent() {
        try {
            const r = await Api.get('/notifications?page=1&size=10', { silent: true });
            const data = r.data || r;
            items = data.items || [];
            renderBadge(data.unreadCount ?? items.filter(i => !i.isRead).length);
            renderList(items);
        } catch (e) {
            console.warn('Failed to load notifications', e);
        }
    }

    function renderBadge(count) {
        const $b = $('#notifBadge');
        if (count > 0) {
            $b.text(count > 99 ? '99+' : count).removeClass('d-none');
        } else {
            $b.addClass('d-none');
        }
    }

    function renderList(list) {
        const $c = $('#notifList');
        if (!list || list.length === 0) {
            $c.html('<div class="text-center text-muted py-5 small">No notifications</div>');
            return;
        }

        const html = list.map(n => `
            <div class="p-3 border-bottom notif-item ${n.isRead ? 'opacity-75' : ''}" data-id="${n.id}">
              <div class="d-flex gap-2">
                <div class="flex-shrink-0">
                  <i class="bi ${iconFor(n.category)} fs-5 text-primary"></i>
                </div>
                <div class="flex-grow-1">
                  <div class="fw-semibold small">${esc(n.title)}</div>
                  <div class="text-muted small">${esc(n.body)}</div>
                  <div class="text-muted" style="font-size:.72rem;">
                    ${new Date(n.createdAt).toLocaleString()}
                  </div>
                </div>
                ${n.isRead ? '' : '<span class="badge bg-primary rounded-pill align-self-start">New</span>'}
              </div>
            </div>
        `).join('');

        $c.html(html);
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

    async function markRead(id) {
        try {
            await Api.post(`/notifications/${id}/read`, {}, { silent: true });
            loadRecent();
        } catch { }
    }

    async function markAllRead() {
        try {
            await Api.post('/notifications/read-all', {}, { silent: true });
            Toast.success('Notifications', 'All marked as read.');
            loadRecent();
        } catch { }
    }

    $(function () {
        $('#btnMarkAllRead').on('click', markAllRead);

        $('#notifList').on('click', '.notif-item', function () {
            const id = $(this).data('id');
            if (id) markRead(id);
        });
    });

    window.Notifications = { connect, disconnect, loadRecent, markAllRead };
})(window);