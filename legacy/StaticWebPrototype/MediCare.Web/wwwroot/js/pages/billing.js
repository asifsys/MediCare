(function (window) {
    function render() {
        $('#content').html('<div id="invoicesGrid"></div>');

        const grid = new DynamicGrid({
            el: '#invoicesGrid',
            title: 'Invoices & Payments',
            url: '/payments/invoices',
            pageSize: 20,
            defaultSort: { by: 'issuedAt', dir: 'desc' },
            columns: [
                { key: 'invoiceNo', title: 'Invoice #', sortable: true },
                {
                    key: 'total', title: 'Total', align: 'end', sortable: true,
                    render: v => '$' + Number(v || 0).toFixed(2)
                },
                { key: 'currency', title: 'Currency', render: v => String(v || '').toUpperCase() },
                {
                    key: 'status', title: 'Status', sortable: true,
                    render: v => statusBadge(v)
                },
                {
                    key: 'issuedAt', title: 'Issued', sortable: true,
                    render: v => new Date(v).toLocaleDateString()
                },
                {
                    key: 'dueAt', title: 'Due',
                    render: v => v ? new Date(v).toLocaleDateString() : '—'
                }
            ],
            rowActions: row => {
                const isIssued = row.status === 'Issued' || row.status === 1;
                return isIssued
                    ? `<button class="btn btn-sm btn-success" data-act="pay" data-id="${row.id}">
                        <i class="bi bi-credit-card me-1"></i>Pay
                       </button>`
                    : '<span class="text-muted small">—</span>';
            },
            onRowClick: row => showInvoice(row)
        });

        $('#invoicesGrid').on('click', 'button[data-act="pay"]', async function (e) {
            e.stopPropagation();
            const invoiceId = $(this).data('id');
            try {
                const r = await Api.post('/payments/intents',
                    { invoiceId },
                    { idempotencyKey: Api.uuid() });
                const intent = r.data || r;
                showPaymentModal(intent, grid);
            } catch { }
        });
    }

    function showInvoice(row) {
        // Could open a detail modal; for now just show a toast
        Toast.info('Invoice ' + row.invoiceNo, 'Total: $' + Number(row.total).toFixed(2));
    }

    function showPaymentModal(intent, grid) {
        const modal = `
            <div class="modal fade" id="paymentModal" tabindex="-1">
                <div class="modal-dialog modal-dialog-centered">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h5 class="modal-title">Complete Payment</h5>
                            <button class="btn-close" data-bs-dismiss="modal"></button>
                        </div>
                        <div class="modal-body">
                            <div class="alert alert-info small">
                                <i class="bi bi-info-circle me-1"></i>
                                In production this launches the Stripe payment form with the client secret below.
                            </div>
                            <div class="small text-muted">Payment ID</div>
                            <div class="fw-semibold mb-2">${intent.paymentId}</div>
                            <div class="small text-muted">Status</div>
                            <div class="fw-semibold mb-2">${intent.status}</div>
                            <div class="small text-muted">Client Secret</div>
                            <div class="fw-semibold text-break small">${intent.clientSecret || '—'}</div>
                        </div>
                        <div class="modal-footer">
                            <button class="btn btn-secondary" data-bs-dismiss="modal">Close</button>
                            <button class="btn btn-success" id="btnSimulatePay">
                                <i class="bi bi-check-circle me-1"></i>Simulate Paid
                            </button>
                        </div>
                    </div>
                </div>
            </div>`;

        $('#paymentModal').remove();
        $('body').append(modal);
        const m = new bootstrap.Modal('#paymentModal');
        m.show();

        $('#btnSimulatePay').on('click', async () => {
            // In production, the Stripe webhook would mark the invoice paid.
            // Here we just close the modal and refresh.
            Toast.success('Payment initiated', 'Awaiting gateway confirmation.');
            m.hide();
            setTimeout(() => grid.refresh(), 2000);
        });

        $('#paymentModal').one('hidden.bs.modal', () => $('#paymentModal').remove());
    }

    function statusBadge(s) {
        const name = typeof s === 'number'
            ? ['Draft', 'Issued', 'Paid', 'Refunded', 'Void'][s] : s;
        const colors = {
            Draft: 'secondary', Issued: 'warning', Paid: 'success',
            Refunded: 'info', Void: 'dark'
        };
        const color = colors[name] || 'secondary';
        return `<span class="badge bg-${color}-subtle text-${color} border border-${color}-subtle">${name}</span>`;
    }

    window.Pages = window.Pages || {};
    window.Pages.billing = { render };
})(window);