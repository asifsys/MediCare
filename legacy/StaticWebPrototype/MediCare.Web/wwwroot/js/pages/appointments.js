(function (window) {
    function render() {
        $('#content').html('<div id="appointmentsGrid"></div>');

        const grid = new DynamicGrid({
            el: '#appointmentsGrid',
            title: 'My Appointments',
            url: '/appointments/mine',
            pageSize: 20,
            defaultSort: { by: 'scheduledAtUtc', dir: 'desc' },
            columns: [
                { key: 'appointmentNo', title: 'Appt #', width: '130px' },
                { key: 'doctorNameSnapshot', title: 'Doctor' },
                {
                    key: 'scheduledAtUtc', title: 'Scheduled', sortable: true,
                    render: v => formatDate(v)
                },
                {
                    key: 'durationMinutes', title: 'Duration', align: 'end',
                    render: v => v + ' min'
                },
                {
                    key: 'type', title: 'Type',
                    render: v => v === 1 || v === 'Video'
                        ? '<span class="badge bg-info-subtle text-info"><i class="bi bi-camera-video me-1"></i>Video</span>'
                        : '<span class="badge bg-secondary-subtle text-secondary">In-person</span>'
                },
                { key: 'status', title: 'Status', sortable: true, render: statusBadge },
                {
                    key: 'consultationFee', title: 'Fee', align: 'end',
                    render: v => '$' + Number(v || 0).toFixed(2)
                }
            ],
            rowActions: row => renderActions(row)
        });

        // Actions
        $('#appointmentsGrid').on('click', 'button[data-act]', async function (e) {
            e.stopPropagation();
            const act = $(this).data('act');
            const id = $(this).data('id');

            if (act === 'join') {
                try {
                    const r = await Api.post('/telemed/sessions', { appointmentId: id });
                    const s = r.data || r;
                    VideoCall.open({
                        sessionId: s.sessionId,
                        roomName: s.roomName,
                        token: s.token,
                        provider: s.provider
                    });
                } catch (xhr) { /* toast shown */ }
            } else if (act === 'cancel') {
                if (!confirm('Cancel this appointment?')) return;
                const reason = prompt('Reason for cancellation:', 'Changed plans');
                if (!reason) return;
                try {
                    await Api.post(`/appointments/${id}/cancel`, { reason });
                    Toast.success('Appointment cancelled');
                    grid.refresh();
                } catch { }
            } else if (act === 'pay') {
                location.hash = '#/billing';
            }
        });
    }

    function renderActions(row) {
        const status = String(row.status);
        const type = row.type;
        const isVideo = type === 1 || type === 'Video';
        const canJoin = (status === 'Confirmed' || status === 'InProgress') && isVideo;
        const canCancel = status === 'Pending' || status === 'Confirmed';

        let html = '';
        if (canJoin) html += `<button class="btn btn-sm btn-primary me-1" data-act="join" data-id="${row.id}">
            <i class="bi bi-camera-video me-1"></i>Join</button>`;
        if (canCancel) html += `<button class="btn btn-sm btn-outline-secondary" data-act="cancel" data-id="${row.id}">
            <i class="bi bi-x me-1"></i>Cancel</button>`;
        return html || '<span class="text-muted small">—</span>';
    }

    function statusBadge(s) {
        const map = {
            Pending: 'warning', Confirmed: 'info', InProgress: 'primary',
            Completed: 'success', Cancelled: 'secondary', NoShow: 'danger'
        };
        const color = map[s] || 'secondary';
        return `<span class="badge bg-${color}-subtle text-${color} border border-${color}-subtle">${s}</span>`;
    }

    function formatDate(v) {
        if (!v) return '';
        const d = new Date(v);
        return d.toLocaleDateString() + ' ' + d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    }

    window.Pages = window.Pages || {};
    window.Pages.appointments = { render };
})(window);