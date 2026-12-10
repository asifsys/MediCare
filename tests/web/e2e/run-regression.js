/*
 * Regression test for the problems reported after the first delivery:
 *  1 booking slots/date-time   2 empty Appointments/Reports/Billing/Notifications   3 empty dashboard
 *  4 correlation + logs page   5 bills   6 reports
 * Run with the mock gateway + web app (see run-e2e.js header).
 */
const { execSync } = require('child_process');
let chromium;
try { ({ chromium } = require('playwright')); } catch { ({ chromium } = require(execSync('npm root -g').toString().trim() + '/playwright')); }
const WEB = 'http://localhost:5000', API = 'http://localhost:7201/api';
const PW = 'Passw0rd!123';
let failures = 0, checks = 0;
const ok = (c, l) => { checks++; if (c) console.log('  PASS', l); else { failures++; console.log('  FAIL', l); } };
async function api(method, path, token, body) {
  const r = await fetch(API + path, { method, headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + (token || 'x') }, body: body ? JSON.stringify(body) : undefined });
  const text = await r.text(); return { status: r.status, body: text ? JSON.parse(text) : null, headers: r.headers };
}
const login = async email => (await api('POST', '/auth/login', 'x', { email, password: PW })).body;

(async () => {
  const pat = await login('patient@x.test'), doc = await login('doctor@x.test'), qa = await login('qa@x.test'), adm = await login('admin@x.test');
  const browser = await chromium.launch({ args: ['--no-sandbox'] });
  async function loginOn(page, email) {
    await page.waitForSelector('#loginModal.show');
    await page.fill('#formLogin input[name=Email]', email); await page.fill('#formLogin input[type=password]', PW);
    await page.click('#formLogin button[type=submit]'); await page.waitForSelector('#appShell:not(.d-none)');
  }

  // ---- seed a complete care journey through the API (as a real client would)
  await api('POST', '/patients', pat.accessToken, { userId: pat.user.id, firstName: 'Pat', lastName: 'Ient', dob: '1990-01-01', gender: 'Male' });
  await api('POST', '/appointments', pat.accessToken, { patientId: pat.user.id, doctorId: doc.user.id, doctorNameSnapshot: 'Dr. Doc Tor', scheduledAtUtc: new Date(Date.now() + 7200000).toISOString(), durationMinutes: 30, type: 0, consultationFee: 40 });
  const appt = (await api('GET', '/appointments/mine', doc.accessToken)).body.items[0];
  await api('POST', `/appointments/${appt.id}/confirm`, doc.accessToken, {});

  console.log('Issue 3: dashboard is filled right after signing in (no manual refresh)');
  let ctx = await browser.newContext(); let page = await ctx.newPage();
  await page.goto(WEB + '/');                                   // NOT signed in: the page loads first, then the user logs in
  await loginOn(page, 'patient@x.test');
  await page.waitForFunction(() => document.querySelector('[data-stat="Appointments"]').innerText.trim() === '1');
  ok(true, 'Appointments tile shows 1 immediately after login');
  await page.waitForFunction(() => document.querySelector('[data-stat="Notifications"]').innerText.trim() !== '—');
  ok(Number(await page.locator('[data-stat="Notifications"]').innerText()) >= 2, 'Notifications tile counts the booking/confirmation notifications');
  await ctx.close();

  console.log('Issue 2: lists are filled when the login happens on that page');
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Appointments'); await loginOn(page, 'patient@x.test');
  await page.waitForSelector('#appointmentsGrid tbody tr td:has-text("Dr. Doc Tor")');
  ok(true, 'Appointments grid fills after login on the Appointments page');
  await page.goto(WEB + '/Notifications');
  await page.waitForSelector('.notif-row');
  ok((await page.locator('.notif-row').count()) >= 2, 'Notifications page lists the notifications');
  await ctx.close();

  console.log('Issue 2: a stopped service is explained, not shown as an empty list');
  await api('POST', '/__config', 'x', { apptDown: true });
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Appointments'); await loginOn(page, 'patient@x.test');
  await page.waitForSelector('[data-grid-retry]');
  ok((await page.locator('#appointmentsGrid').innerText()).includes('not running or not reachable'), 'grid says the service is not running (HTTP 503) instead of staying blank');
  await api('POST', '/__config', 'x', { apptDown: false });
  await page.click('[data-grid-retry]');
  await page.waitForSelector('#appointmentsGrid tbody tr td:has-text("Dr. Doc Tor")');
  ok(true, 'Retry loads the list once the service is back');
  await ctx.close();

  // ---- exam workflow via API so Billing / Reports have data
  const exam = (await api('POST', '/examinations', doc.accessToken, { appointmentId: appt.id })).body;
  await api('PUT', '/examinations/' + exam.id, doc.accessToken, { chiefComplaint: 'Fever', physicalFindings: 'Febrile', diagnosis: 'Viral fever', finalSuggestion: 'Rest', revisitRequired: false });
  await api('POST', `/examinations/${exam.id}/submit`, doc.accessToken, {});
  await api('POST', `/examinations/${exam.id}/qa/approve`, qa.accessToken, { complaintVerified: true, vitalsVerified: true, diagnosisVerified: true, planVerified: true, amountDue: 40 });

  console.log('Issue 5: bills');
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Billing'); await loginOn(page, 'patient@x.test');
  await page.waitForSelector('#billsGrid tbody tr td:has-text("BILL-")');
  const billRow = await page.locator('#billsGrid tbody tr').first().innerText();
  ok(billRow.includes('Issued') && billRow.includes('$40.00'), 'patient sees the bill as Issued with the amount due right after QA approval');
  ok((await page.locator('#billHelp').innerText()).includes('QA approves'), 'page explains how a bill is generated');
  await ctx.close();

  console.log('Issue 5/6: payment turns the bill Paid and releases the report');
  await api('POST', `/examinations/${exam.id}/payment`, adm.accessToken, { amount: 40, method: 'Cash' });
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Billing'); await loginOn(page, 'patient@x.test');
  await page.waitForSelector('#billsGrid tbody tr td:has-text("Paid")');
  ok(true, 'bill is Paid after payment is recorded');
  await page.goto(WEB + '/Reports');
  await page.waitForSelector('#examReportsGrid tbody tr td:has-text("EXM-")');
  ok(true, 'Reports page lists the generated examination report');
  await page.goto(WEB + '/');
  await page.waitForFunction(() => document.querySelector('[data-stat="Reports"]').innerText.trim() === '1');
  ok(true, 'dashboard Reports tile counts it');
  await ctx.close();

  console.log('Issue 1: booking without published availability still works');
  await api('POST', '/__config', 'x', { noAvail: true });
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Appointments/Book'); await loginOn(page, 'patient@x.test');
  await page.waitForSelector('[data-doc]'); await page.click('[data-doc]');
  await page.waitForSelector('#manualWhen');
  ok((await page.locator('#slotArea').innerText()).includes('has not published weekly availability'), 'page explains that the doctor has no published slots');
  const when = new Date(Date.now() + 3 * 86400000); when.setMinutes(0, 0, 0);
  const local = new Date(when.getTime() - when.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  await page.fill('#manualWhen', local); await page.click('#btnManual');
  await page.waitForFunction(() => !document.getElementById('btnBook').disabled);
  await page.click('#btnBook'); await page.waitForURL('**/Appointments');
  ok((await (await api('GET', '/__state', 'x')).body.appts.length) === 2, 'manual date/time booking is stored');
  await api('POST', '/__config', 'x', { noAvail: false });
  await ctx.close();

  console.log('Issue 4: correlation and status page');
  ctx = await browser.newContext(); page = await ctx.newPage();
  await page.goto(WEB + '/Admin/Logs'); await loginOn(page, 'admin@x.test');
  await page.waitForSelector('#statusBody tr td:has-text("running")');
  ok((await page.locator('#statusBody tr').count()) === 9, 'system status lists all 9 services');
  await page.click('#btnTraceCheck');
  await page.waitForFunction(() => document.getElementById('traceResult').innerText.includes('PASS') || document.getElementById('traceResult').innerText.includes('FAIL'));
  ok((await page.locator('#traceResult').innerText()).includes('PASS'), 'tracing check passes: the browser can read the correlation ID the gateway returns');
  ok((await page.locator('#recentBody tr[data-id]').count()) >= 1 && (await page.locator('#openSeq').getAttribute('href')).includes('CorrelationId'), 'recent request IDs are listed and the Seq link is prepared');
  await ctx.close();

  await browser.close();
  console.log(`\n${checks - failures}/${checks} checks passed`);
  process.exit(failures ? 1 : 0);
})().catch(e => { console.error('Regression test crashed:', e); process.exit(2); });
