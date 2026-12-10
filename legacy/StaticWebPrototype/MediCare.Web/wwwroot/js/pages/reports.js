(function (window) {
    function render() {
        const role = Auth.currentRole();
        const canUpload = role === 'Doctor' || role === 'Admin';

        $('#content').html(`
            <div id="reportsGrid"></div>
            ${canUpload ? `
            <div class="mt-3">
                <button class="btn btn-primary" id="btnUploadReport">
                    <i class="bi bi-cloud-upload me-1"></i>Upload Report
                </button>
            </div>` : ''}
        `);

        const grid = new DynamicGrid({
            el: '#reportsGrid',
            title: 'Medical Reports',
            url: '/reports',
            pageSize: 20,
            defaultSort: { by: 'issuedAt', dir: 'desc' },
            columns: [
                { key: 'title', title: 'Title', sortable: true },
                {
                    key: 'type', title: 'Type',
                    render: v => `<span class="badge bg-light text-dark border">${typeName(v)}</span>`
                },
                { key: 'fileName', title: 'File' },
                {
                    key: 'sizeBytes', title: 'Size', align: 'end',
                    render: v => formatSize(v)
                },
                {
                    key: 'issuedAt', title: 'Issued', sortable: true,
                    render: v => new Date(v).toLocaleDateString()
                },
                {
                    key: 'isConfidential', title: 'Confidential',
                    render: v => v ? '<i class="bi bi-lock-fill text-warning"></i>' : '<i class="bi bi-dash text-muted"></i>'
                }
            ],
            rowActions: row => `
                <a class="btn btn-sm btn-outline-primary me-1" href="https://localhost:7201/api/reports/${row.id}/download"
                   target="_blank">
                   <i class="bi bi-download me-1"></i>Download
                </a>
                <button class="btn btn-sm btn-outline-danger" data-act="delete" data-id="${row.id}">
                    <i class="bi bi-trash"></i>
                </button>`
        });

        $('#content').on('click', 'button[data-act="delete"]', async function (e) {
            e.stopPropagation();
            if (!confirm('Delete this report permanently?')) return;
            try {
                await Api.del(`/reports/${$(this).data('id')}`);
                Toast.success('Report deleted');
                grid.refresh();
            } catch { }
        });

        $('#content').on('click', '#btnUploadReport', () => showUploadModal(grid));
    }

    function showUploadModal(grid) {
        const modal = `
            <div class="modal fade" id="uploadReportModal" tabindex="-1">
                <div class="modal-dialog modal-lg modal-dialog-centered">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h5 class="modal-title">Upload Medical Report</h5>
                            <button class="btn-close" data-bs-dismiss="modal"></button>
                        </div>
                        <form id="uploadReportForm">
                            <div class="modal-body">
                                <div class="row g-3">
                                    <div class="col-md-6">
                                        <label class="form-label">Patient ID</label>
                                        <input class="form-control" name="patientId" required
                                               placeholder="GUID of the patient">
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label">Appointment ID (optional)</label>
                                        <input class="form-control" name="appointmentId"
                                               placeholder="GUID of the related appointment">
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label">Type</label>
                                        <select class="form-select" name="type">
                                            <option value="0">Lab</option>
                                            <option value="1">Prescription</option>
                                            <option value="2">Radiology</option>
                                            <option value="3">Discharge</option>
                                        </select>
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label">Confidential</label>
                                        <select class="form-select" name="isConfidential">
                                            <option value="false">No</option>
                                            <option value="true">Yes</option>
                                        </select>
                                    </div>
                                    <div class="col-12">
                                        <label class="form-label">Title</label>
                                        <input class="form-control" name="title" required maxlength="300">
                                    </div>
                                    <div class="col-12">
                                        <label class="form-label">Summary (optional)</label>
                                        <textarea class="form-control" name="summary" rows="2" maxlength="2000"></textarea>
                                    </div>
                                    <div class="col-12">
                                        <label class="form-label">File</label>
                                        <input type="file" class="form-control" name="file" required
                                               accept="application/pdf,image/*,.doc,.docx,.txt">
                                    </div>
                                </div>
                            </div>
                            <div class="modal-footer">
                                <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                                <button type="submit" class="btn btn-primary">
                                    <span class="spinner-border spinner-border-sm d-none me-2"></span>
                                    Upload
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            </div>`;

        $('#uploadReportModal').remove();
        $('body').append(modal);
        const m = new bootstrap.Modal('#uploadReportModal');
        m.show();

        $('#uploadReportForm').on('submit', async function (e) {
            e.preventDefault();
            const $btn = $(this).find('button[type=submit]');
            $btn.find('.spinner-border').removeClass('d-none');
            $btn.prop('disabled', true);

            const fd = new FormData(this);
            // Multi-part upload — api.js handles it via FormData detection
            try {
                await Api.post('/reports', fd);
                Toast.success('Report uploaded', 'The patient will be notified.');
                m.hide();
                grid.refresh();
            } catch { } finally {
                $btn.find('.spinner-border').addClass('d-none');
                $btn.prop('disabled', false);
            }
        });

        $('#uploadReportModal').one('hidden.bs.modal', () => $('#uploadReportModal').remove());
    }

    function typeName(t) {
        return ['Lab', 'Prescription', 'Radiology', 'Discharge'][t] || t;
    }

    function formatSize(bytes) {
        if (!bytes) return '—';
        if (bytes < 1024) return bytes + ' B';
        if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
        return (bytes / 1024 / 1024).toFixed(2) + ' MB';
    }

    window.Pages = window.Pages || {};
    window.Pages.reports = { render };
})(window);