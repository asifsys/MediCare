/*
 * Mock API gateway for the browser end-to-end test (no .NET, SQL Server or RabbitMQ needed).
 * It imitates the REAL service contracts (routes, JSON shapes, role rules and the examination state machine) so the
 * web UI can be exercised in a real browser. It does NOT test the C# services themselves.
 * Run: node mock-gateway.js   (listens on :7201, allows the web origin http://localhost:5000)
 */
const http = require('http');
const crypto = require('crypto');

const ORIGIN = 'http://localhost:5000';
const uid = () => crypto.randomUUID();
const users = {
  'patient@x.test': { id: uid(), role: 'Patient', fullName: 'Pat Ient' },
  'doctor@x.test':  { id: uid(), role: 'Doctor',  fullName: 'Doc Tor' },
  'qa@x.test':      { id: uid(), role: 'QA',      fullName: 'Qa Reviewer' },
  'admin@x.test':   { id: uid(), role: 'Admin',   fullName: 'Ad Min' }
};
const doctorProfile = { id: uid(), userId: users['doctor@x.test'].id, firstName: 'Doc', lastName: 'Tor', consultationFee: 40, yearsExperience: 9, isVerified: true };
const state = { patients: {}, appts: [], exams: [], contractErrors: [], calls: [], notifications: [], config: {} };
function notify(userId, title, body, category) { state.notifications.unshift({ id: uid(), userId, title, body, category, isRead: false, createdAt: new Date().toISOString() }); }

function jwt(email) {
  const u = users[email];
  const b64 = o => Buffer.from(JSON.stringify(o)).toString('base64url');
  return b64({ alg: 'none' }) + '.' + b64({ sub: u.id, name: u.fullName, role: u.role, exp: Math.floor(Date.now() / 1000) + 3600 }) + '.sig';
}
function who(req) {
  const t = (req.headers.authorization || '').replace('Bearer ', '');
  try { const p = JSON.parse(Buffer.from(t.split('.')[1], 'base64url').toString()); return { id: p.sub, role: p.role, name: p.name }; } catch { return null; }
}

// ---- examination state machine (mirrors Examination.Api/Domain/ExaminationRecord.cs) -------------------------
const ALLOWED = { Draft: ['SubmittedForQa'], SubmittedForQa: ['PaymentPending', 'QaReturned'], QaReturned: ['SubmittedForQa'], PaymentPending: ['Finalized'], Finalized: [] };
class Rule extends Error { constructor(m, status) { super(m); this.status = status || 409; } }
function move(x, to, actor, note) {
  if (!ALLOWED[x.status].includes(to)) throw new Rule('This action is not allowed while the examination is ' + x.status + '.');
  x.history.push({ from: x.status, to, actorName: actor.name, actorRole: actor.role, note, atUtc: new Date().toISOString() });
  x.status = to;
}
function dto(x, role) {
  const hide = role === 'Patient' && x.status !== 'Finalized';
  return Object.assign({}, x, { clinicalHidden: hide, clinical: hide ? null : x.clinical, history: hide ? [] : x.history });
}

function send(res, code, body, extra) {
  res.writeHead(code, Object.assign({
    'Access-Control-Allow-Origin': ORIGIN, 'Access-Control-Allow-Credentials': 'true',
    'Access-Control-Allow-Headers': 'authorization,content-type,x-correlation-id,x-requested-with,x-signalr-user-agent,idempotency-key,cache-control,pragma,accept', 'Access-Control-Allow-Methods': '*', 'Access-Control-Expose-Headers': 'Content-Disposition, X-Correlation-Id',
    'Content-Type': 'application/json'
  }, extra || {}));
  res.end(body === undefined ? '' : (Buffer.isBuffer(body) ? body : JSON.stringify(body)));
}

let hub;
const server = http.createServer((req, res) => {
  if (req.method === 'OPTIONS') return send(res, 204);
  res.setHeader('X-Correlation-Id', req.headers['x-correlation-id'] || ('gw-' + uid().slice(0, 8)));
  let raw = '';
  req.on('data', c => raw += c);
  req.on('end', () => {
    const url = new URL(req.url, 'http://x');
    const p = url.pathname.replace(/^\/api/, '');
    const body = raw ? JSON.parse(raw) : {};
    const me = who(req);
    state.calls.push(req.method + ' ' + p);
    if (url.pathname.startsWith('/hubs/telemed/negotiate')) return hub.negotiate(req, res, (c, b) => send(res, c, b));
    const m = (method, re) => req.method === method && (re instanceof RegExp ? re.exec(p) : p === re);
    try {
      if (p === '/__state') return send(res, 200, state);
      if (p === '/__config') { Object.assign(state.config, body); return send(res, 200, state.config); }
      if (p === '/system/status') return send(res, 200, ['identity','patient','doctor','appointment','payment','report','notification','telemedicine','examination'].map((s, i) => ({ service: s, address: 'http://localhost:710' + (i + 1) + '/', up: !(state.config.down || []).includes(s), ready: !(state.config.down || []).includes(s), liveStatus: 200, readyStatus: 200, ms: 3 + i, error: null })));
      let g;
      if (m('POST', '/auth/login')) {
        const u = users[(body.email || '').toLowerCase()];
        if (!u || body.password !== 'Passw0rd!123') return send(res, 401, { error: { message: 'Invalid email or password.' } });
        return send(res, 200, { accessToken: jwt(body.email.toLowerCase()), refreshToken: 'r-' + u.id, user: { id: u.id, email: body.email, fullName: u.fullName, role: u.role } });
      }
      if (!me) return send(res, 401, { error: { message: 'Not signed in.' } });

      // ---- patients
      if (m('GET', '/patients/me')) return state.patients[me.id] ? send(res, 200, state.patients[me.id]) : send(res, 404, { error: { message: 'Patient profile not found.' } });
      if (m('POST', '/patients')) { if (body.userId !== me.id) return send(res, 403, {}); state.patients[me.id] = Object.assign({ id: uid() }, body); return send(res, 201, { id: state.patients[me.id].id }); }
      if ((g = m('GET', /^\/patients\/by-user\/([^/]+)$/))) {
        if (!['Doctor', 'Admin', 'QA'].includes(me.role)) return send(res, 403, {});
        const pt = state.patients[g[1]]; return pt ? send(res, 200, pt) : send(res, 404, {});
      }

      // ---- doctors
      if (m('GET', '/doctors')) return send(res, 200, { items: [doctorProfile], total: 1 });
      if ((g = m('GET', /^\/doctors\/([^/]+)$/))) {
        const dow = new Date(Date.now() + 86400000).getDay();   // tomorrow's weekday so a free slot always exists
        return send(res, 200, Object.assign({}, doctorProfile, { availability: state.config.noAvail ? [] : [{ id: uid(), dayOfWeek: dow, startTime: '09:00:00', endTime: '12:00:00', slotMinutes: 30, isActive: true }], specialties: [] }));
      }

      // ---- appointments
      if (m('GET', '/appointments/taken')) return send(res, 200, state.appts.filter(a => a.doctorId === url.searchParams.get('doctorId') && a.status !== 'Cancelled').map(a => a.scheduledAtUtc));
      if (m('POST', '/appointments')) {
        if (me.role !== 'Patient') return send(res, 403, {});
        // The contract the UI must honour: the appointment stores the doctor's USER id, never the profile id.
        if (body.doctorId !== doctorProfile.userId) { state.contractErrors.push('booking sent doctorId=' + body.doctorId + ' (expected the doctor user id)'); return send(res, 400, { error: { message: 'Unknown doctor.' } }); }
        const a = { id: uid(), appointmentNo: 'APT-' + (state.appts.length + 1), patientId: me.id, doctorId: body.doctorId, doctorNameSnapshot: body.doctorNameSnapshot,
          scheduledAtUtc: body.scheduledAtUtc, durationMinutes: body.durationMinutes, type: body.type === 1 ? 'Video' : 'InPerson', status: 'Pending', consultationFee: body.consultationFee, createdAt: new Date().toISOString() };
        state.appts.push(a); notify(a.doctorId, 'New appointment request', 'A patient requested an appointment.', 'Appointment'); notify(a.patientId, 'Appointment requested', 'Your request was sent.', 'Appointment'); return send(res, 201, { id: a.id });
      }
      if (m('GET', '/appointments/mine') && state.config.apptDown) return send(res, 503, { error: { message: 'down' } });
      if (m('GET', '/appointments/mine')) {
        const mine = state.appts.filter(a => me.role === 'Patient' ? a.patientId === me.id : me.role === 'Doctor' ? a.doctorId === me.id : true);
        return send(res, 200, { items: mine, total: mine.length, page: 1, size: 20 });
      }
      if ((g = m('POST', /^\/appointments\/([^/]+)\/confirm$/))) { const a = state.appts.find(x => x.id === g[1]); if (!a) return send(res, 404, {}); if (a.status === 'Pending') a.status = 'Confirmed'; notify(a.patientId, 'Appointment confirmed', 'Your appointment is confirmed.', 'Appointment'); return send(res, 204); }

      // ---- examinations
      if (m('POST', '/examinations')) {
        if (me.role !== 'Doctor') return send(res, 403, {});
        let x = state.exams.find(e => e.appointmentId === body.appointmentId);
        if (x) return send(res, 200, dto(x, me.role));
        const a = state.appts.find(e => e.id === body.appointmentId);
        if (!a || a.doctorId !== me.id) return send(res, 404, { error: { message: 'Appointment not found.' } });
        if (a.status === 'Pending') a.status = 'Confirmed'; a.status = 'InProgress';
        const pt = state.patients[a.patientId];
        x = { id: uid(), reportNumber: null, appointmentId: a.id, patientId: a.patientId, patientName: pt ? pt.firstName + ' ' + pt.lastName : 'Patient', doctorId: me.id, doctorName: me.name,
          mode: a.type === 'Video' ? 'Virtual' : 'Physical', status: 'Draft', appointmentScheduledAtUtc: a.scheduledAtUtc, startedAtUtc: new Date(Date.now() - 12 * 60000).toISOString(),
          endedAtUtc: null, durationMinutes: null, clinical: { revisitRequired: false }, amountDue: a.consultationFee, amountPaid: null, history: [{ from: null, to: 'Draft', actorName: me.name, actorRole: 'Doctor', note: 'Examination started', atUtc: new Date().toISOString() }] };
        state.exams.push(x); return send(res, 201, dto(x, me.role));
      }
      if (m('GET', '/examinations/bills')) {
        const l = state.exams.filter(e => ['PaymentPending', 'Finalized'].includes(e.status) && (me.role === 'Doctor' ? e.doctorId === me.id : me.role === 'Patient' ? e.patientId === me.id : true));
        return send(res, 200, { items: l.map(e => ({ examinationId: e.id, billNumber: 'BILL-202611-' + e.id.slice(0, 6).toUpperCase(), reportNumber: e.reportNumber, patientName: e.patientName, doctorName: e.doctorName, mode: e.mode, status: e.status === 'Finalized' ? 'Paid' : 'Issued', amountDue: e.amountDue, amountPaid: e.amountPaid, issuedAtUtc: e.qaReviewedAtUtc || e.startedAtUtc, paidAtUtc: e.paidAtUtc || null, paymentMethod: e.paymentMethod || null })), total: l.length, page: 1, size: 20 });
      }
      if (m('GET', '/examinations')) {
        let l = state.exams.filter(e => me.role === 'Doctor' ? e.doctorId === me.id : me.role === 'Patient' ? e.patientId === me.id && ['PaymentPending', 'Finalized'].includes(e.status) : true);
        const st = url.searchParams.get('status'); if (st) l = l.filter(e => e.status === st);
        return send(res, 200, { items: l.map(e => dto(e, me.role)), total: l.length, page: 1, size: 25 });
      }
      if (m('GET', '/examinations/reports/doctors/monthly')) {
        if (!['Doctor', 'Admin', 'QA'].includes(me.role)) return send(res, 403, {});
        const l = state.exams.filter(e => me.role !== 'Doctor' || e.doctorId === me.id);
        return send(res, 200, { year: +url.searchParams.get('year'), month: +url.searchParams.get('month'),
          doctors: l.length ? [{ doctorId: l[0].doctorId, doctorName: l[0].doctorName, total: l.length, finalized: l.filter(e => e.status === 'Finalized').length, inReview: 0, draft: 0, awaitingPayment: 0, physical: l.filter(e => e.mode === 'Physical').length, virtual: l.filter(e => e.mode === 'Virtual').length, averageMinutes: 12, revenue: l.reduce((s, e) => s + (e.amountPaid || 0), 0) }] : [],
          lines: l.map(e => ({ reportNumber: e.reportNumber, doctorName: e.doctorName, patientName: e.patientName, mode: e.mode, status: e.status, startedLocal: e.startedAtUtc, durationMinutes: e.durationMinutes, diagnosis: e.clinical.diagnosis })) });
      }
      if (m('GET', '/examinations/reports/doctors/monthly/export')) return send(res, 200, Buffer.from('PK-fake-xlsx'), { 'Content-Type': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', 'Content-Disposition': 'attachment; filename="doctor-examinations.xlsx"' });
      if ((g = m('GET', /^\/examinations\/([^/]+)(\/report)?$/))) {
        const x = state.exams.find(e => e.id === g[1]); if (!x) return send(res, 404, {});
        if (me.role === 'Patient' && x.patientId !== me.id) return send(res, 403, {});
        if (me.role === 'Doctor' && x.doctorId !== me.id) return send(res, 403, {});
        if (g[2] && x.status !== 'Finalized') return send(res, 409, { error: { message: 'The final report is available after QA approval and payment.' } });
        return send(res, 200, dto(x, me.role));
      }
      if ((g = m('PUT', /^\/examinations\/([^/]+)$/))) {
        const x = state.exams.find(e => e.id === g[1]); if (!x || x.doctorId !== me.id) return send(res, 403, {});
        if (!['Draft', 'QaReturned'].includes(x.status)) throw new Rule('The examination can no longer be edited because it is ' + x.status + '.');
        x.clinical = body; return send(res, 200, dto(x, me.role));
      }
      if ((g = m('POST', /^\/examinations\/([^/]+)\/(submit|qa\/approve|qa\/return|payment)$/))) {
        const x = state.exams.find(e => e.id === g[1]); if (!x) return send(res, 404, {});
        const act = g[2], actor = { name: me.name, role: me.role };
        if (act === 'submit') {
          if (me.role !== 'Doctor' || x.doctorId !== me.id) return send(res, 403, {});
          const c = x.clinical; if (!c.chiefComplaint || !c.physicalFindings || !c.diagnosis || !c.finalSuggestion) throw new Rule('Please complete: chief complaint, examination findings, diagnosis, final suggestion.', 400);
          x.endedAtUtc = new Date().toISOString(); x.durationMinutes = 12; move(x, 'SubmittedForQa', actor, 'Submitted for QA review');
        } else if (act === 'qa/approve') {
          if (!['QA', 'Admin'].includes(me.role)) return send(res, 403, {});
          if (!(body.complaintVerified && body.vitalsVerified && body.diagnosisVerified && body.planVerified)) throw new Rule('Every QA checklist item must be confirmed before approval.');
          move(x, 'PaymentPending', actor, 'QA approved - awaiting payment'); notify(x.patientId, 'Bill issued', 'Amount due ' + (body.amountDue ?? x.amountDue), 'Billing'); x.qaReviewerName = me.name; x.qaReviewedAtUtc = new Date().toISOString(); if (body.amountDue != null) x.amountDue = body.amountDue;
        } else if (act === 'qa/return') {
          if (!['QA', 'Admin'].includes(me.role)) return send(res, 403, {});
          if (!body.comments) throw new Rule('Tell the doctor what needs to be corrected.', 400);
          move(x, 'QaReturned', actor, 'Returned to doctor: ' + body.comments); x.qaComments = body.comments; x.qaReviewerName = me.name;
        } else {
          if (!['QA', 'Admin'].includes(me.role)) return send(res, 403, {});
          if (body.amount < x.amountDue) throw new Rule('The amount paid is less than the amount due.', 400);
          if (body.method !== 'Cash' && !body.reference) throw new Rule('A payment reference is required for ' + body.method + ' payments.', 400);
          move(x, 'Finalized', actor, 'Payment received (' + body.method + ') - final report generated');
          Object.assign(x, { amountPaid: body.amount, paymentMethod: body.method, paymentReference: body.reference, paidAtUtc: new Date().toISOString(), finalizedAtUtc: new Date().toISOString(), reportNumber: 'EXM-202611-' + x.id.slice(0, 6).toUpperCase() });
          const a = state.appts.find(e => e.id === x.appointmentId); if (a) a.status = 'Completed'; notify(x.patientId, 'Your examination report is ready', 'Report ' + x.reportNumber, 'Report');
        }
        return send(res, 200, dto(x, me.role));
      }

      if (hub.handle(req, p, body, me, (c, b) => send(res, c, b))) return;

      // ---- everything else the shell calls (dashboard stats, notifications)
      if (p.startsWith('/notifications')) {
        const mine = state.notifications.filter(n => n.userId === me.id && (url.searchParams.get('unreadOnly') !== 'true' || !n.isRead));
        return send(res, 200, { items: mine, total: mine.length, page: 1, size: 50, unreadCount: state.notifications.filter(n => n.userId === me.id && !n.isRead).length });
      }
      if (p.startsWith('/reports') || p.startsWith('/payments')) return send(res, 200, { items: [], total: 0 });
      return send(res, 404, { error: { message: 'mock: no route ' + req.method + ' ' + p } });
    } catch (e) {
      if (e instanceof Rule) return send(res, e.status, { error: { message: e.message } });
      console.error(e); return send(res, 500, { error: { message: 'mock failure ' + e.message } });
    }
  });
});
hub = require('./mock-hub').attach(server, { state, userFromToken: t => { try { const q = JSON.parse(Buffer.from(String(t).split('.')[1], 'base64url').toString()); return { id: q.sub, role: q.role, name: q.name }; } catch { return null; } } });
server.listen(7201, () => console.log('mock gateway on :7201'));
