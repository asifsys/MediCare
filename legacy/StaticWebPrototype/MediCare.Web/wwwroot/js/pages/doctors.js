(function (window) {
    function render() {
        $('#content').html('<div id="doctorsGrid"></div>');

        new DynamicGrid({
            el: '#doctorsGrid',
            title: 'Find a Doctor',
            url: '/doctors',
            pageSize: 20,
            defaultSort: { by: 'rating', dir: 'desc' },
            columns: [
                { key: 'firstName', title: 'First Name', sortable: true },
                { key: 'lastName', title: 'Last Name', sortable: true },
                { key: 'licenseNumber', title: 'License' },
                {
                    key: 'consultationFee', title: 'Fee', sortable: true,
                    render: v => '$' + Number(v || 0).toFixed(2)
                },
                { key: 'yearsExperience', title: 'Exp.', align: 'end', sortable: true },
                {
                    key: 'rating', title: 'Rating', align: 'end', sortable: true,
                    render: v => renderStars(v)
                },
                {
                    key: 'isVerified', title: 'Verified',
                    render: v => v ? '<i class="bi bi-check-circle-fill text-success"></i>' : '<i class="bi bi-dash text-muted"></i>'
                }
            ],
            rowActions: row => `
                <button class="btn btn-sm btn-primary" data-act="book" data-id="${row.id}">
                    <i class="bi bi-calendar-plus me-1"></i>Book
                </button>`,
            onRowClick: row => showDoctorDetails(row)
        });

        // Handle Book button
        $('#doctorsGrid').on('click', 'button[data-act="book"]', function (e) {
            e.stopPropagation();
            const doctorId = $(this).data('id');
            bookAppointment(doctorId);
        });
    }

    function renderStars(v) {
        const r = Math.round(Number(v) || 0);
        return Array.from({ length: 5 }, (_, i) =>
            `<i class="bi bi-star${i < r ? '-fill' : ''} text-warning small"></i>`
        ).join('');
    }

    async function showDoctorDetails(row) {
        try {
            const r = await Api.get(`/doctors/${row.id}`);
            const d = r.data || r;
            const modal = `
                <div class="modal fade" id="doctorDetailsModal" tabindex="-1">
                    <div class="modal-dialog modal-lg modal-dialog-centered">
                        <div class="modal-content">
                            <div class="modal-header">
                                <h5 class="modal-title">Dr. ${esc(d.firstName)} ${esc(d.lastName)}</h5>
                                <button class="btn-close" data-bs-dismiss="modal"></button>
                            </div>
                            <div class="modal-body">
                                <div class="row g-3">
                                    <div class="col-md-6">
                                        <div class="small text-muted">License</div>
                                        <div class="fw-semibold">${esc(d.licenseNumber)}</div>
                                    </div>
                                    <div class="col-md-6">
                                        <div class="small text-muted">Consultation Fee</div>
                                        <div class="fw-semibold">$${Number(d.consultationFee).toFixed(2)}</div>
                                    </div>
                                    <div class="col-md-6">
                                        <div class="small text-muted">Experience</div>
                                        <div class="fw-semibold">${d.yearsExperience} years</div>
                                    </div>
                                    <div class="col-md-6">
                                        <div class="small text-muted">Rating</div>
                                        <div class="fw-semibold">${renderStars(d.rating)}</div>
                                    </div>
                                    <div class="col-12">
                                        <div class="small text-muted">Bio</div>
                                        <div>${esc(d.bio) || '<em class="text-muted">No bio provided.</em>'}</div>
                                    </div>
                                    <div class="col-12">
                                        <div class="small text-muted mb-2">Availability</div>
                                        ${(d.availability || []).length
                    ? d.availability.map(a => `
                                                <span class="badge bg-light text-dark border me-1 mb-1">
                                                    ${dayName(a.dayOfWeek)} ${a.startTime}–${a.endTime}
                                                </span>`).join('')
                    : '<em class="text-muted small">No availability configured.</em>'}
                                    </div>
                                </div>
                            </div>
                            <div class="modal-footer">
                                <button class="btn btn-secondary" data-bs-dismiss="modal">Close</button>
                                <button class="btn btn-primary" data-book="${d.id}">
                                    <i class="bi bi-calendar-plus me-1"></i>Book Appointment
                                </button>
                            </div>
                        </div>
                    </div>
                </div>`;

            $('#doctorDetailsModal').remove();
            $('body').append(modal);
            const m = new bootstrap.Modal('#doctorDetailsModal');
            m.show();
            $('#doctorDetailsModal').one('click', '[data-book]', function () {
                m.hide();
                bookAppointment($(this).data('book'));
            });
            $('#doctorDetailsModal').one('hidden.bs.modal', () => $('#doctorDetailsModal').remove());
        } catch (e) {
            Toast.error('Failed to load doctor details');
        }
    }

    async function bookAppointment(doctorId) {
        try {
            const r = await Api.get(`/doctors/${doctorId}`);
            const doctor = r.data || r;

            const modal = `
                <div class="modal fade" id="bookApptModal" tabindex="-1">
                    <div class="modal-dialog modal-dialog-centered">
                        <div class="modal-content">
                            <div class="modal-header">
                                <h5 class="modal-title">Book with Dr. ${esc(doctor.lastName)}</h5>
                                <button class="btn-close" data-bs-dismiss="modal"></button>
                            </div>
                            <form id="bookApptForm">
                                <div class="modal-body">
                                    <div class="mb-3">
                                        <label class="form-label">Date & time</label>
                                        <input type="datetime-local" class="form-control" name="scheduledAt" required min="${minDateTime()}">
                                    </div>
                                    <div class="mb-3">
                                        <label class="form-label">Type</label>
                                        <select class="form-select" name="type">
                                            <option value="1">Video consultation</option>
                                            <option value="0">In-person visit</option>
                                        </select>
                                    </div>
                                    <div class="mb-3">
                                        <label class="form-label">Reason (optional)</label>
                                        <textarea class="form-control" name="reason" rows="2" maxlength="500"></textarea>
                                    </div>
                                    <div class="alert alert-info small mb-0">
                                        Consultation fee: <strong>$${Number(doctor.consultationFee).toFixed(2)}</strong>
                                    </div>
                                </div>
                                <div class="modal-footer">
                                    <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                                    <button type="submit" class="btn btn-primary">
                                        <span class="spinner-border spinner-border-sm d-none me-2"></span>
                                        Confirm Booking
                                    </button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>`;

            $('#bookApptModal').remove();
            $('body').append(modal);
            const m = new bootstrap.Modal('#bookApptModal');
            m.show();

            $('#bookApptForm').on('submit', async function (e) {
                e.preventDefault();
                const $btn = $(this).find('button[type=submit]');
                $btn.find('.spinner-border').removeClass('d-none');
                $btn.prop('disabled', true);

                const f = Object.fromEntries(new FormData(this));
                const payload = {
                    patientId: Auth.currentUserId(),
                    doctorId: doctor.id,
                    doctorNameSnapshot: `Dr. ${doctor.firstName} ${doctor.lastName}`,
                    scheduledAtUtc: new Date(f.scheduledAt).toISOString(),
                    durationMinutes: 30,
                    type: parseInt(f.type, 10),
                    reason: f.reason || null,
                    consultationFee: doctor.consultationFee
                };

                try {
                    await Api.post('/appointments', payload, { idempotencyKey: Api.uuid() });
                    Toast.success('Appointment booked', 'A confirmation has been sent.');
                    m.hide();
                    if (location.hash === '#/appointments') {
                        location.reload();
                    } else {
                        location.hash = '#/appointments';
                    }
                } catch (xhr) {
                    // Error toast already shown by api.js
                } finally {
                    $btn.find('.spinner-border').addClass('d-none');
                    $btn.prop('disabled', false);
                }
            });

            $('#bookApptModal').one('hidden.bs.modal', () => $('#bookApptModal').remove());
        } catch (e) {
            Toast.error('Failed to load doctor');
        }
    }

    function dayName(d) {
        return ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'][d] || d;
    }

    function minDateTime() {
        const now = new Date(Date.now() + 60 * 60 * 1000); // 1 hour from now
        now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
        return now.toISOString().slice(0, 16);
    }

    function esc(s) {
        return String(s ?? '').replace(/[&<>"']/g, c =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    window.Pages = window.Pages || {};
    window.Pages.doctors = { render };
})(window);