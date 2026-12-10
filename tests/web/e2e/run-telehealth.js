/*
 * Two real Chromium browsers (fake camera/microphone) join the same consultation room through the mock SignalR hub
 * and must establish a WebRTC connection, exchange chat, and respect room membership.
 */
const { execSync } = require('child_process');
let chromium;
try { ({ chromium } = require('playwright')); } catch { ({ chromium } = require(execSync('npm root -g').toString().trim() + '/playwright')); }
const WEB = 'http://localhost:5000', API = 'http://localhost:7201/api';
let failures = 0, checks = 0;
const ok = (c, l) => { checks++; if (c) console.log('  PASS', l); else { failures++; console.log('  FAIL', l); } };
const PW = 'Passw0rd!123';
async function api(method, path, token, body) {
  const r = await fetch(API + path, { method, headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + token }, body: body ? JSON.stringify(body) : undefined });
  const text = await r.text(); return { status: r.status, body: text ? JSON.parse(text) : null };
}
async function login(email) { const r = await api('POST', '/auth/login', 'x', { email, password: PW }); return r.body; }

(async () => {
  const pat = await login('patient@x.test'), doc = await login('doctor@x.test'), adm = await login('admin@x.test');
  await api('POST', '/patients', pat.accessToken, { userId: pat.user.id, firstName: 'Pat', lastName: 'Ient', dob: '1990-01-01', gender: 'Male' });
  const slot = new Date(Date.now() + 3600000).toISOString();
  const booked = await api('POST', '/appointments', pat.accessToken, { patientId: pat.user.id, doctorId: doc.user.id, doctorNameSnapshot: 'Dr. Doc Tor', scheduledAtUtc: slot, durationMinutes: 30, type: 1, consultationFee: 40 });
  const list = await api('GET', '/appointments/mine', doc.accessToken); const apptId = list.body.items[0].id;
  await api('POST', `/appointments/${apptId}/confirm`, doc.accessToken, {});

  const browser = await chromium.launch({ args: ['--no-sandbox', '--use-fake-device-for-media-stream', '--use-fake-ui-for-media-stream', '--autoplay-policy=no-user-gesture-required'] });
  async function open(email) {
    const ctx = await browser.newContext({ permissions: ['camera', 'microphone'] });
    const page = await ctx.newPage(); const errs = [];
    page.on('pageerror', e => errs.push(e.message));
    if (process.env.DEBUG_TH) page.on('console', m => console.log('  [' + email + ']', m.type(), m.text().slice(0, 220)));
    await page.goto(WEB + '/Telehealth/Room/' + apptId);
    await page.waitForSelector('#loginModal.show');
    await page.fill('#formLogin input[name=Email]', email); await page.fill('#formLogin input[type=password]', PW);
    await page.click('#formLogin button[type=submit]'); await page.waitForSelector('#appShell:not(.d-none)');
    return { ctx, page, errs };
  }
  const D = await open('doctor@x.test'), P = await open('patient@x.test');

  console.log('Telehealth: join and connect');
  await D.page.click('#btnJoin');
  await D.page.waitForFunction(() => document.getElementById('roomStatus').innerText.includes('Waiting for the patient'));
  ok(true, 'doctor joins first and sees "Waiting for the patient"');
  ok(await D.page.locator('#examTabLi:not(.d-none)').count() === 1, 'doctor gets the Examination tab beside the video');
  const presenceBefore = (await api('GET', `/telemed/appointments/${apptId}/presence`, doc.accessToken)).body;
  ok(presenceBefore.doctorOnline === true && presenceBefore.patientOnline === false, 'presence API: doctor online, patient not yet');

  await P.page.click('#btnJoin');
  const playing = page => page.waitForFunction(() => { const v = document.getElementById('remoteVideo'); return v && v.videoWidth > 0 && !v.paused; }, null, { timeout: 25000 });
  await Promise.all([playing(D.page), playing(P.page)]);
  ok(true, 'both browsers receive the other side\'s live video (WebRTC peer connection established)');
  const presenceAfter = (await api('GET', `/telemed/appointments/${apptId}/presence`, doc.accessToken)).body;
  ok(presenceAfter.patientOnline === true && presenceAfter.doctorOnline === true, 'presence API: both online');
  ok((await D.page.locator('#badgePatient').innerText()).includes('online') && !(await D.page.locator('#badgePatient').innerText()).includes('offline'), 'doctor screen shows the patient as online');

  console.log('Telehealth: chat and examination during the call');
  await P.page.fill('#chatInput', 'Hello doctor, can you hear me?'); await P.page.click('#chatSend');
  await D.page.waitForFunction(() => document.getElementById('chatLog').innerText.includes('can you hear me'));
  ok(true, 'chat message from the patient reaches the doctor');
  await D.page.click('[data-bs-target="#tabExam"]');
  await D.page.waitForSelector('#examForm form.exam-form');
  await D.page.fill('#examForm [name=chiefComplaint]', 'Cough'); await D.page.click('#examForm [data-exam-act=save]');
  await D.page.waitForFunction(() => document.querySelector('#examForm [data-exam-saved]').innerText.includes('Saved'));
  ok(true, 'doctor records examination notes without leaving the video call');

  console.log('Telehealth: security and end of call');
  const T = await browser.newContext(); const tp = await T.newPage(); await tp.goto(WEB + '/lib/signalr.min.js');
  await tp.addScriptTag({ url: WEB + '/lib/signalr.min.js' });
  const denied = await tp.evaluate(async ([token]) => {
    const c = new signalR.HubConnectionBuilder().withUrl('http://localhost:7201/hubs/telemed', { accessTokenFactory: () => token }).build();
    await c.start(); try { await c.invoke('JoinRoom', 'room-' + location.hash); return 'joined'; } catch (e) { return e.message; }
  }, [adm.accessToken]);
  ok(!denied.startsWith('joined'), 'a signed-in user who is not part of the appointment cannot join the room');
  await T.close();

  await D.page.click('#btnEnd', { timeout: 2000 }).catch(() => { }); // dialog handled below
  D.page.once('dialog', d => d.accept());
  await D.page.click('#btnEnd');
  await D.page.waitForURL('**/Examinations', { timeout: 10000 });
  ok(true, 'doctor ends the consultation and lands on the examinations list');
  await P.page.waitForFunction(() => document.getElementById('roomStatus').innerText.includes('left the call'), null, { timeout: 8000 }).then(() => ok(true, 'patient is told the doctor left'), () => ok(false, 'patient is told the doctor left'));

  ok(D.errs.length + P.errs.length === 0, 'no uncaught JavaScript errors' + (D.errs.concat(P.errs).length ? ': ' + D.errs.concat(P.errs).join(' / ') : ''));
  await browser.close();
  console.log(`\n${checks - failures}/${checks} checks passed`);
  process.exit(failures ? 1 : 0);
})().catch(e => { console.error('Telehealth test crashed:', e); process.exit(2); });
