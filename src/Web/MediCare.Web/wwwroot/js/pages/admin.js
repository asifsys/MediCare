(function () {
    const modal = () => bootstrap.Modal.getOrCreateInstance(document.getElementById('adminEditModal'));
    let editor = null;

    function esc(value) {
        return String(value ?? '').replace(/[&<>"']/g, c => ({
            '&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;', "'":'&#39;'
        }[c]));
    }
    function errorMessage(xhr) {
        return xhr.responseJSON?.error?.message || xhr.responseJSON?.error ||
            xhr.responseJSON?.title || xhr.statusText || 'Request failed.';
    }
    function roleGuard() {
        if (!Auth.hasValidToken() || Auth.currentRole() !== 'Admin') {
            $('#adminAccessWarning').removeClass('d-none');
            $('.tab-content, .nav-tabs').addClass('d-none');
            $('#btnCreateQa, a[href="/Doctors/Create"]').addClass('d-none');
            return false;
        }
        return true;
    }
    async function loadUsers() {
        const q = encodeURIComponent($('#userSearch').val().trim());
        try {
            const r = await Api.get('/admin/users' + (q ? '?q=' + q : ''));
            const d = r.data || r;
            $('#usersRows').html((d.items || []).map(u => `<tr>
                <td>${esc(u.fullName)}</td><td>${esc(u.email)}</td><td><span class="badge text-bg-secondary">${esc(u.role)}</span></td>
                <td>${u.createdAt ? new Date(u.createdAt).toLocaleDateString() : '—'}</td>
                <td class="text-end"><button class="btn btn-sm btn-outline-primary" data-edit-user="${esc(u.id)}">View / Edit</button></td>
            </tr>`).join('') || '<tr><td colspan="5" class="text-muted">No accounts found.</td></tr>');
        } catch (e) { $('#usersRows').html(`<tr><td colspan="5" class="text-danger">${esc(errorMessage(e))}</td></tr>`); }
    }
    async function loadPatients() {
        const q = encodeURIComponent($('#patientSearch').val().trim());
        try {
            const r = await Api.get('/patients?page=1&size=100' + (q ? '&q=' + q : ''));
            const d = r.data || r;
            $('#patientsRows').html((d.items || []).map(p => `<tr>
                <td>${esc(p.firstName)} ${esc(p.lastName)}</td><td>${esc(p.gender)}</td>
                <td>${esc(p.dob)}</td><td>${esc(p.phone || '')}</td>
                <td class="text-end"><button class="btn btn-sm btn-outline-primary" data-edit-patient="${esc(p.id)}">View / Edit</button></td>
            </tr>`).join('') || '<tr><td colspan="5" class="text-muted">No patient profiles found.</td></tr>');
        } catch (e) { $('#patientsRows').html(`<tr><td colspan="5" class="text-danger">${esc(errorMessage(e))}</td></tr>`); }
    }
    async function loadDoctors() {
        const q = encodeURIComponent($('#doctorSearch').val().trim());
        try {
            const r = await Api.get('/doctors?page=1&size=100' + (q ? '&q=' + q : ''));
            const d = r.data || r;
            $('#doctorsRows').html((d.items || []).map(p => `<tr>
                <td>Dr. ${esc(p.firstName)} ${esc(p.lastName)}</td><td>${esc(p.licenseNumber)}</td>
                <td>${Number(p.consultationFee || 0).toFixed(2)}</td><td>${p.isVerified ? 'Yes' : 'No'}</td>
                <td class="text-end text-nowrap">
                    <a class="btn btn-sm btn-outline-primary me-1" href="/Doctors/Edit/${encodeURIComponent(p.id)}">View / Edit</a>
                    <button class="btn btn-sm btn-outline-danger" data-delete-doctor="${esc(p.id)}" data-doctor-name="${esc(p.firstName + ' ' + p.lastName)}">Delete profile</button>
                </td>
            </tr>`).join('') || '<tr><td colspan="5" class="text-muted">No doctors found.</td></tr>');
        } catch (e) { $('#doctorsRows').html(`<tr><td colspan="5" class="text-danger">${esc(errorMessage(e))}</td></tr>`); }
    }
    function showEditor(title, body, save) {
        editor = save;
        $('#adminEditTitle').text(title);
        $('#adminEditBody').html(body);
        $('#adminEditError').text('');
        modal().show();
    }
    async function editUser(id) {
        try {
            const r = await Api.get('/admin/users/' + id);
            const u = r.data || r;
            showEditor('Edit user account', `
                <input type="hidden" name="id" value="${esc(u.id)}">
                <div class="mb-3"><label class="form-label">Full name</label><input class="form-control" name="fullName" maxlength="200" required value="${esc(u.fullName)}"></div>
                <div class="mb-3"><label class="form-label">Email</label><input type="email" class="form-control" name="email" maxlength="320" required value="${esc(u.email)}"></div>
                <div class="mb-3"><label class="form-label">Role</label><select class="form-select" name="role">${['Patient','Doctor','QA','Admin'].map(x => `<option ${u.role === x ? 'selected' : ''}>${x}</option>`).join('')}</select></div>
                <div class="alert alert-info small mb-0">Password hashes are never shown or editable on this screen.</div>`,
                async f => {
                    await Api.put('/admin/users/' + id, { email: f.email, fullName: f.fullName, role: f.role });
                    Toast.success('User updated');
                    await loadUsers();
                });
        } catch (e) { Toast.error('Unable to load user', errorMessage(e)); }
    }
    async function editPatient(id) {
        try {
            const r = await Api.get('/patients/' + id);
            const p = r.data || r;
            showEditor('Patient profile', `
                <div class="row g-3 mb-3"><div class="col-md-6"><label class="form-label">Name</label><input class="form-control" disabled value="${esc(p.firstName)} ${esc(p.lastName)}"></div>
                <div class="col-md-6"><label class="form-label">Date of birth</label><input class="form-control" disabled value="${esc(p.dob)}"></div></div>
                <div class="mb-3"><label class="form-label">Phone</label><input class="form-control" name="phone" maxlength="30" value="${esc(p.phone || '')}"></div>
                <div class="mb-3"><label class="form-label">Address</label><textarea class="form-control" name="address" maxlength="500">${esc(p.address || '')}</textarea></div>
                <div class="row g-3"><div class="col-md-6"><label class="form-label">Emergency contact</label><input class="form-control" name="emergencyContactName" maxlength="200" value="${esc(p.emergencyContactName || '')}"></div>
                <div class="col-md-6"><label class="form-label">Emergency phone</label><input class="form-control" name="emergencyContactPhone" maxlength="30" value="${esc(p.emergencyContactPhone || '')}"></div>
                <div class="col-md-6"><label class="form-label">Insurance provider</label><input class="form-control" name="insuranceProvider" maxlength="200" value="${esc(p.insuranceProvider || '')}"></div>
                <div class="col-md-6"><label class="form-label">Insurance number</label><input class="form-control" name="insuranceNumber" maxlength="100" value="${esc(p.insuranceNumber || '')}"></div></div>
                <hr><h6>Medical history</h6><div class="small">${(p.medicalHistory || []).map(x => esc(x.condition) + (x.diagnosedOn ? ' — ' + esc(x.diagnosedOn) : '')).join('<br>') || 'No history recorded.'}</div>
                <h6 class="mt-3">Allergies</h6><div class="small">${(p.allergies || []).map(x => esc(x.allergen) + ' (' + esc(x.severity) + ')').join('<br>') || 'No allergies recorded.'}</div>`,
                async f => {
                    await Api.put('/patients/' + id, { id, phone: f.phone || null, address: f.address || null,
                        emergencyContactName: f.emergencyContactName || null, emergencyContactPhone: f.emergencyContactPhone || null,
                        insuranceProvider: f.insuranceProvider || null, insuranceNumber: f.insuranceNumber || null });
                    Toast.success('Patient profile updated');
                    await loadPatients();
                });
        } catch (e) { Toast.error('Unable to load patient', errorMessage(e)); }
    }
    async function editDoctor(id) {
        try {
            const r = await Api.get('/doctors/' + id);
            const d = r.data || r;
            showEditor('Doctor profile', `
                <div class="row g-3 mb-3"><div class="col-md-6"><label class="form-label">Doctor</label><input class="form-control" disabled value="Dr. ${esc(d.firstName)} ${esc(d.lastName)}"></div>
                <div class="col-md-6"><label class="form-label">Licence number</label><input class="form-control" disabled value="${esc(d.licenseNumber)}"></div></div>
                <div class="mb-3"><label class="form-label">Biography</label><textarea class="form-control" name="bio" maxlength="2000">${esc(d.bio || '')}</textarea></div>
                <div class="mb-3"><label class="form-label">Consultation fee</label><input class="form-control" name="consultationFee" type="number" min="0" max="100000" step=".01" required value="${Number(d.consultationFee || 0)}"></div>
                <div class="form-check"><input class="form-check-input" type="checkbox" name="verify" id="doctorVerify" ${d.isVerified ? 'checked' : ''}><label class="form-check-label" for="doctorVerify">Verified</label></div>
                <div class="mt-3 small text-muted">Specialties: ${(d.specialties || []).map(x => esc(x.name)).join(', ') || 'None'}<br>Experience: ${esc(d.yearsExperience)} years</div>`,
                async f => {
                    await Api.put('/doctors/' + id, { id, bio: f.bio || null, consultationFee: Number(f.consultationFee), verify: f.verify === 'on' });
                    Toast.success('Doctor profile updated');
                    await loadDoctors();
                });
        } catch (e) { Toast.error('Unable to load doctor', errorMessage(e)); }
    }

    // Creates a QA reviewer login. QA users cross-check doctors' examinations before payment and final submission.
    function createQa() {
        if (!roleGuard()) return;
        showEditor('Create QA reviewer', `
            <div class="mb-3"><label class="form-label">Full name</label><input class="form-control" name="fullName" required maxlength="200"></div>
            <div class="mb-3"><label class="form-label">Email</label><input class="form-control" type="email" name="email" required></div>
            <div class="mb-3"><label class="form-label">Temporary password</label><input class="form-control" type="password" name="password" required minlength="8">
                <div class="form-text">At least 8 characters. Ask the reviewer to keep it private.</div></div>`,
            async f => {
                await Api.post('/admin/users/qa', { email: f.email, password: f.password, fullName: f.fullName });
                Toast.success('QA reviewer created', f.email);
                await loadUsers();
            });
    }

    // Runs once the user is signed in (also right after login, without a page reload).
    App.onReady(function () {
        if (!roleGuard()) return;
        $('#btnCreateQa').on('click', createQa);
        loadUsers(); loadPatients(); loadDoctors();
        $('#btnUsersSearch').on('click', loadUsers);
        $('#btnPatientsSearch').on('click', loadPatients);
        $('#btnDoctorsSearch').on('click', loadDoctors);
        $('#usersRows').on('click', '[data-edit-user]', function () { editUser($(this).attr('data-edit-user')); });
        $('#patientsRows').on('click', '[data-edit-patient]', function () { editPatient($(this).attr('data-edit-patient')); });
        $('#doctorsRows').on('click', '[data-delete-doctor]', async function () {
            if (!roleGuard()) return;
            const id = $(this).attr('data-delete-doctor');
            const name = $(this).attr('data-doctor-name') || 'this doctor';
            if (!confirm(`Delete the doctor profile for ${name}? The login account will remain, but the profile and its availability/specialty links will be removed.`)) return;
            try {
                await Api.del('/doctors/' + id);
                Toast.success('Doctor profile deleted');
                await loadDoctors();
            } catch (e) {
                Toast.error('Unable to delete doctor profile', errorMessage(e));
            }
        });
        $('#adminEditForm').on('submit', async function (e) {
            e.preventDefault();
            if (!editor) return;
            const f = Object.fromEntries(new FormData(this));
            const $btn = $(this).find('button[type=submit]').prop('disabled', true);
            $('#adminEditError').text('');
            try { await editor(f); modal().hide(); }
            catch (err) { $('#adminEditError').text(errorMessage(err)); }
            finally { $btn.prop('disabled', false); }
        });
    });
})();
