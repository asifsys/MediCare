/*
 * Shared helpers for the examination screens (doctor form, QA review, final report, doctor reports).
 * The business rules live in Examination.Api; this file only presents them and sends the user's actions.
 */
(function (window) {
    'use strict';

    const CURRENCY = '$';   // same symbol the rest of the app uses for fees

    const STATUS = {
        Draft:          { text: 'Draft',            cls: 'secondary' },
        SubmittedForQa: { text: 'Waiting for QA',   cls: 'warning' },
        QaReturned:     { text: 'Returned by QA',   cls: 'danger' },
        PaymentPending: { text: 'Payment pending',  cls: 'info' },
        Finalized:      { text: 'Final',            cls: 'success' }
    };

    function esc(s) {
        return String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }
    function multiline(s) { return esc(s).replace(/\n/g, '<br>'); }
    function money(v) { return CURRENCY + Number(v || 0).toFixed(2); }
    function dt(v) { return v ? new Date(v.endsWith && !/Z$|[+-]\d\d:\d\d$/.test(v) ? v + 'Z' : v).toLocaleString() : '—'; }
    function dateOnly(v) { return v ? new Date(v).toLocaleDateString() : '—'; }

    function statusBadge(status) {
        const s = STATUS[status] || { text: status, cls: 'secondary' };
        return `<span class="badge bg-${s.cls}-subtle text-${s.cls} border border-${s.cls}-subtle">${esc(s.text)}</span>`;
    }
    function modeBadge(mode) {
        return mode === 'Virtual'
            ? '<span class="badge bg-info-subtle text-info"><i class="bi bi-camera-video me-1"></i>Virtual</span>'
            : '<span class="badge bg-secondary-subtle text-secondary"><i class="bi bi-hospital me-1"></i>Physical</span>';
    }

    // ---- API wrappers ------------------------------------------------------------------------------------
    const unwrap = r => (r && r.data !== undefined && r.items === undefined && r.id === undefined) ? r.data : r;
    const get = async id => unwrap(await Api.get('/examinations/' + id));
    const getReport = async id => unwrap(await Api.get('/examinations/' + id + '/report'));
    const start = async appointmentId => unwrap(await Api.post('/examinations', { appointmentId }));
    const save = async (id, data) => unwrap(await Api.put('/examinations/' + id, data));
    const submit = async id => unwrap(await Api.post('/examinations/' + id + '/submit', {}));
    const approve = async (id, body) => unwrap(await Api.post('/examinations/' + id + '/qa/approve', body));
    const sendBack = async (id, comments) => unwrap(await Api.post('/examinations/' + id + '/qa/return', { comments }));
    const pay = async (id, body) => unwrap(await Api.post('/examinations/' + id + '/payment', body));

    // ---- Doctor form ---------------------------------------------------------------------------------------
    const num = v => (v === '' || v == null) ? null : Number(v);

    function field(label, name, value, attrs) {
        return `<div class="col-6 col-md-3"><label class="form-label small mb-1">${label}</label>
                <input class="form-control form-control-sm" name="${name}" value="${esc(value ?? '')}" ${attrs || ''}></div>`;
    }
    function area(label, name, value, rows, hint) {
        return `<div class="mb-3"><label class="form-label fw-semibold">${label}</label>
                <textarea class="form-control" name="${name}" rows="${rows || 3}">${esc(value ?? '')}</textarea>
                ${hint ? `<div class="form-text">${hint}</div>` : ''}</div>`;
    }

    // Builds the editable examination form inside `container`. opts: { compact, onChange(exam) }
    function renderForm(container, exam, opts) {
        opts = opts || {};
        const c = exam.clinical || {};
        const editable = exam.status === 'Draft' || exam.status === 'QaReturned';
        const dis = editable ? '' : 'disabled';

        const html = `
        <form class="exam-form" autocomplete="off">
          <fieldset ${dis}>
            <h6 class="text-uppercase text-muted small fw-bold">1. Complaint and history</h6>
            ${area('Chief complaint <span class="text-danger">*</span>', 'chiefComplaint', c.chiefComplaint, 2, 'Why the patient came, in their own words.')}
            ${area('History of present illness', 'historyOfPresentIllness', c.historyOfPresentIllness, 3)}

            <h6 class="text-uppercase text-muted small fw-bold mt-3">2. Vital signs</h6>
            <div class="row g-2 mb-3">
              ${field('BP systolic (mmHg)', 'bloodPressureSystolic', c.bloodPressureSystolic, 'type="number" min="40" max="300"')}
              ${field('BP diastolic (mmHg)', 'bloodPressureDiastolic', c.bloodPressureDiastolic, 'type="number" min="20" max="200"')}
              ${field('Heart rate (/min)', 'heartRate', c.heartRate, 'type="number" min="20" max="300"')}
              ${field('Resp. rate (/min)', 'respiratoryRate', c.respiratoryRate, 'type="number" min="4" max="80"')}
              ${field('Temperature (°C)', 'temperatureCelsius', c.temperatureCelsius, 'type="number" step="0.1" min="30" max="45"')}
              ${field('SpO₂ (%)', 'oxygenSaturation', c.oxygenSaturation, 'type="number" min="50" max="100"')}
              ${field('Weight (kg)', 'weightKg', c.weightKg, 'type="number" step="0.1" min="0.3" max="500"')}
              ${field('Height (cm)', 'heightCm', c.heightCm, 'type="number" step="0.1" min="20" max="260"')}
            </div>

            <h6 class="text-uppercase text-muted small fw-bold mt-3">3. Examination and diagnosis</h6>
            ${area('Examination findings <span class="text-danger">*</span>', 'physicalFindings', c.physicalFindings, 4,
                   exam.mode === 'Virtual' ? 'Virtual visit: record what was observed on video and what the patient reported.' : 'General and systemic examination.')}
            ${area('Diagnosis <span class="text-danger">*</span>', 'diagnosis', c.diagnosis, 2)}
            ${area('Treatment plan / prescription', 'treatmentPlan', c.treatmentPlan, 3)}

            <h6 class="text-uppercase text-muted small fw-bold mt-3">4. Final suggestion and revisit</h6>
            ${area('Final suggestion for the patient <span class="text-danger">*</span>', 'finalSuggestion', c.finalSuggestion, 3, 'This appears on the final report the patient receives.')}
            <div class="row g-2 align-items-end mb-2">
              <div class="col-auto"><div class="form-check">
                <input class="form-check-input" type="checkbox" name="revisitRequired" id="revisitRequired" ${c.revisitRequired ? 'checked' : ''}>
                <label class="form-check-label" for="revisitRequired">Revisit required</label></div></div>
              <div class="col-auto"><label class="form-label small mb-1">Revisit date</label>
                <input type="date" class="form-control form-control-sm" name="revisitDate" value="${c.revisitDate ? String(c.revisitDate).substring(0, 10) : ''}"></div>
            </div>
            ${area('Follow-up notes', 'followUpNotes', c.followUpNotes, 2)}
          </fieldset>
          ${editable ? `
          <div class="d-flex flex-wrap gap-2 mt-3">
            <button type="button" class="btn btn-outline-primary" data-exam-act="save"><i class="bi bi-save me-1"></i>Save draft</button>
            <button type="button" class="btn btn-primary" data-exam-act="submit"><i class="bi bi-send-check me-1"></i>Submit to QA</button>
            <span class="text-muted small align-self-center" data-exam-saved></span>
          </div>` : `<div class="alert alert-secondary small mt-3 mb-0">This examination is <strong>${esc(STATUS[exam.status]?.text || exam.status)}</strong> and can no longer be edited.</div>`}
        </form>`;
        $(container).html(html);

        const $form = $(container).find('form.exam-form');
        const collect = () => {
            const f = Object.fromEntries(new FormData($form[0]));
            const revisit = $form.find('[name=revisitRequired]').is(':checked');
            return {
                chiefComplaint: f.chiefComplaint, historyOfPresentIllness: f.historyOfPresentIllness,
                bloodPressureSystolic: num(f.bloodPressureSystolic), bloodPressureDiastolic: num(f.bloodPressureDiastolic),
                heartRate: num(f.heartRate), respiratoryRate: num(f.respiratoryRate),
                temperatureCelsius: num(f.temperatureCelsius), oxygenSaturation: num(f.oxygenSaturation),
                weightKg: num(f.weightKg), heightCm: num(f.heightCm),
                physicalFindings: f.physicalFindings, diagnosis: f.diagnosis, treatmentPlan: f.treatmentPlan,
                finalSuggestion: f.finalSuggestion, revisitRequired: revisit,
                revisitDate: revisit && f.revisitDate ? f.revisitDate : null, followUpNotes: f.followUpNotes
            };
        };

        async function doSave(silent) {
            const updated = await save(exam.id, collect());
            exam = updated;
            $form.find('[data-exam-saved]').text('Saved ' + new Date().toLocaleTimeString());
            if (!silent) Toast.success('Draft saved');
            if (opts.onChange) opts.onChange(updated);
            return updated;
        }

        $form.on('click', '[data-exam-act]', async function () {
            const act = $(this).data('exam-act');
            const $btns = $form.find('[data-exam-act]').prop('disabled', true);
            try {
                if (act === 'save') await doSave(false);
                else {
                    if (!confirm('Submit this examination to QA? You will not be able to edit it unless QA returns it.')) return;
                    await doSave(true);
                    const done = await submit(exam.id);
                    Toast.success('Submitted to QA', 'The QA team will review it.');
                    if (opts.onChange) opts.onChange(done);
                    renderForm(container, done, opts);
                }
            } catch { /* Api shows the message */ }
            finally { $btns.prop('disabled', false); }
        });

        // Quiet autosave every 45 s while the form is editable, so a dropped connection loses little work.
        if (editable) {
            const host = $(container)[0];   // `container` may be a selector string
            if (host._autosave) clearInterval(host._autosave);
            host._autosave = setInterval(async () => {
                if (!document.body.contains($form[0])) { clearInterval(host._autosave); return; }
                try { await save(exam.id, collect()); $form.find('[data-exam-saved]').text('Autosaved ' + new Date().toLocaleTimeString()); } catch { }
            }, 45000);
        }
    }

    // ---- Read-only blocks ----------------------------------------------------------------------------------
    function vitalsTable(c) {
        const bp = (c.bloodPressureSystolic && c.bloodPressureDiastolic) ? c.bloodPressureSystolic + '/' + c.bloodPressureDiastolic + ' mmHg' : '—';
        const cell = (label, v, unit) => `<div class="col-6 col-md-3"><div class="text-muted small">${label}</div><div class="fw-semibold">${v ?? v === 0 ? esc(v) + (unit || '') : '—'}</div></div>`;
        return `<div class="row g-3">
            <div class="col-6 col-md-3"><div class="text-muted small">Blood pressure</div><div class="fw-semibold">${bp}</div></div>
            ${cell('Heart rate', c.heartRate, ' /min')}${cell('Resp. rate', c.respiratoryRate, ' /min')}${cell('Temperature', c.temperatureCelsius, ' °C')}
            ${cell('SpO₂', c.oxygenSaturation, ' %')}${cell('Weight', c.weightKg, ' kg')}${cell('Height', c.heightCm, ' cm')}</div>`;
    }

    function section(title, body) {
        return `<div class="mb-3"><div class="text-uppercase text-muted small fw-bold mb-1">${title}</div><div>${body || '<span class="text-muted">—</span>'}</div></div>`;
    }

    function clinicalReadOnly(exam) {
        const c = exam.clinical || {};
        return section('Chief complaint', multiline(c.chiefComplaint)) +
            section('History of present illness', multiline(c.historyOfPresentIllness)) +
            section('Vital signs', vitalsTable(c)) +
            section('Examination findings', multiline(c.physicalFindings)) +
            section('Diagnosis', multiline(c.diagnosis)) +
            section('Treatment plan', multiline(c.treatmentPlan)) +
            section('Final suggestion', multiline(c.finalSuggestion)) +
            section('Revisit', c.revisitRequired ? 'Revisit on <strong>' + dateOnly(c.revisitDate) + '</strong>' + (c.followUpNotes ? '<br>' + multiline(c.followUpNotes) : '') : 'No revisit required' + (c.followUpNotes ? '<br>' + multiline(c.followUpNotes) : ''));
    }

    function history(exam) {
        const rows = (exam.history || []).map(h => `
            <li class="list-group-item small"><div class="d-flex justify-content-between">
              <span><strong>${esc(h.to)}</strong> · ${esc(h.actorName)} (${esc(h.actorRole)})</span><span class="text-muted">${dt(h.atUtc)}</span></div>
              ${h.note ? `<div class="text-muted">${esc(h.note)}</div>` : ''}</li>`).join('');
        return `<ul class="list-group list-group-flush">${rows || '<li class="list-group-item text-muted small">No history.</li>'}</ul>`;
    }

    function header(exam) {
        return `<div class="d-flex flex-wrap justify-content-between align-items-start gap-2 mb-3">
            <div><h4 class="fw-bold mb-1">${esc(exam.patientName)}</h4>
              <div class="text-muted small">Doctor: ${esc(exam.doctorName)} · Started ${dt(exam.startedAtUtc)}${exam.durationMinutes ? ' · ' + exam.durationMinutes + ' min' : ''}</div></div>
            <div class="d-flex gap-2 align-items-center">${modeBadge(exam.mode)}${statusBadge(exam.status)}${exam.reportNumber ? `<span class="badge bg-dark">${esc(exam.reportNumber)}</span>` : ''}</div></div>`;
    }

    window.Exam = {
        esc, multiline, money, dt, dateOnly, statusBadge, modeBadge, STATUS,
        get, getReport, start, save, submit, approve, sendBack, pay,
        renderForm, clinicalReadOnly, history, header, vitalsTable, section
    };
})(window);
