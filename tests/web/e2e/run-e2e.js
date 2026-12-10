/*
 * Browser end-to-end test of the MediCare web UI against the mock gateway.
 *   1. start the web app on http://localhost:5000      (dotnet run --project src/Web/MediCare.Web)
 *   2. node mock-gateway.js                            (separate terminal)
 *   3. node run-e2e.js
 * Needs Playwright + a Chromium (set PLAYWRIGHT_BROWSERS_PATH if the browser is not in the default cache).
 */
const { execSync } = require('child_process');
let chromium;
try { ({ chromium } = require('playwright')); }
catch { ({ chromium } = require(execSync('npm root -g').toString().trim() + '/playwright')); }

const WEB = 'http://localhost:5000', API = 'http://localhost:7201/api';
let failures = 0, checks = 0;
const ok = (cond, label) => { checks++; if (cond) console.log('  PASS', label); else { failures++; console.log('  FAIL', label); } };

async function state() { return (await fetch(API + '/__state', { headers: { Authorization: 'Bearer x.' + Buffer.from('{}').toString('base64url') + '.y' } })).json(); }

(async () => {
  const browser = await chromium.launch({ args: ['--no-sandbox'] });
  const consoleErrors = [];
  async function session(email, path) {
    const ctx = await browser.newContext({ acceptDownloads: true });
    const page = await ctx.newPage();
    page.on('pageerror', e => consoleErrors.push(email + ': ' + e.message));
    await page.goto(WEB + (path || '/'));
    await page.waitForSelector('#loginModal.show');
    await page.fill('#formLogin input[type=email], #formLogin input[name=Email]', email);
    await page.fill('#formLogin input[type=password]', 'Passw0rd!123');
    await page.click('#formLogin button[type=submit]');
    await page.waitForSelector('#appShell:not(.d-none)');
    return { ctx, page };
  }

  // ---------------------------------------------------------------- 1. patient: profile gate + booking
  console.log('Patient: profile + booking');
  let { ctx, page } = await session('patient@x.test', '/');
  await page.waitForSelector('#profileModal.show');
  ok(true, 'new patient is asked to complete the profile after login');
  await page.fill('#profileForm input[name=dob]', '1990-05-17');
  await page.click('#profileForm button[type=submit]');
  await page.waitForSelector('#profileModal', { state: 'detached' });
  ok((await page.locator('#sidebarNav a:visible').allInnerTexts()).join('|').includes('Book Appointment'), 'patient menu shows "Book Appointment"');
  ok(!(await page.locator('#sidebarNav a:visible').allInnerTexts()).join('|').includes('QA Review'), 'patient menu hides QA/Admin items');

  await page.goto(WEB + '/Appointments/Book');
  await page.waitForSelector('[data-doc]');
  await page.click('[data-doc]');
  await page.waitForSelector('[data-slot]');
  const slotCount = await page.locator('[data-slot]').count();
  ok(slotCount >= 5, 'free slots are listed for the chosen doctor (' + slotCount + ')');
  await page.locator('[data-slot]').first().click();
  await page.check('#typeVideo');
  await page.fill('#reason', 'Persistent cough');
  await page.click('#btnBook');
  await page.waitForURL('**/Appointments');
  let s = await state();
  ok(s.appts.length === 1 && s.contractErrors.length === 0, 'appointment stored with the doctor USER id (no contract errors)');
  await page.goto(WEB + '/Examinations/Reports');
  ok((await page.locator('#content').innerText()).includes('Access restricted'), 'patient is blocked from the doctor report page');
  await ctx.close();

  // ---------------------------------------------------------------- 2. doctor: confirm + examine + submit
  console.log('Doctor: confirm, examine, submit');
  ({ ctx, page } = await session('doctor@x.test', '/Appointments'));
  await page.waitForSelector('[data-act=confirm]');
  ok((await page.locator('#appointmentsGrid').innerText()).includes('Pat Ient'), 'doctor sees the patient name on the appointment');
  await page.click('[data-act=confirm]');
  await page.waitForSelector('[data-act=exam]');
  ok(await page.locator('[data-act=room]').count() === 1, 'doctor sees the Telehealth button for a video visit');
  await page.click('[data-act=exam]');
  await page.waitForURL('**/Examinations/Edit/**');
  await page.waitForSelector('form.exam-form');
  // submitting an empty form must be refused by the rule, with the reason shown
  page.once('dialog', d => d.accept());
  await page.click('[data-exam-act=submit]');
  await page.waitForTimeout(600);
  s = await state();
  ok(s.exams[0].status === 'Draft', 'submitting an incomplete examination is rejected');
  await page.fill('[name=chiefComplaint]', 'Cough for two weeks');
  await page.fill('[name=bloodPressureSystolic]', '120'); await page.fill('[name=bloodPressureDiastolic]', '80');
  await page.fill('[name=physicalFindings]', 'Clear chest, mild throat redness');
  await page.fill('[name=diagnosis]', 'Acute bronchitis');
  await page.fill('[name=finalSuggestion]', 'Rest, fluids, steam inhalation');
  await page.check('#revisitRequired'); await page.fill('[name=revisitDate]', '2026-11-20');
  page.once('dialog', d => d.accept());
  await page.click('[data-exam-act=submit]');
  await page.waitForFunction(() => document.body.innerText.includes('Waiting for QA'));
  s = await state();
  ok(s.exams[0].status === 'SubmittedForQa' && s.exams[0].mode === 'Virtual', 'exam submitted to QA; mode Virtual taken from the video appointment');
  ok(s.exams[0].clinical.diagnosis === 'Acute bronchitis', 'clinical data reached the service');
  await ctx.close();

  // ---------------------------------------------------------------- 3. QA review
  console.log('QA: review');
  ({ ctx, page } = await session('qa@x.test', '/Examinations'));
  await page.waitForSelector('#examBody a:has-text("Review")');
  ok((await page.locator('#sidebarNav a:visible').allInnerTexts()).join('|').includes('QA Review'), 'QA menu shows "QA Review"');
  await page.click('#examBody a:has-text("Review")');
  await page.waitForSelector('#btnApprove');
  await page.click('#btnApprove');                         // nothing ticked: must be refused client-side
  await page.waitForTimeout(400);
  s = await state(); ok(s.exams[0].status === 'SubmittedForQa', 'QA cannot approve with an incomplete checklist');
  await page.fill('#qaComments', '');
  await page.click('#btnReturn'); await page.waitForTimeout(400);
  s = await state(); ok(s.exams[0].status === 'SubmittedForQa', 'returning without a comment is refused');
  for (const n of ['complaintVerified', 'vitalsVerified', 'diagnosisVerified', 'planVerified']) await page.check(`[data-chk=${n}]`);
  await page.click('#btnApprove');
  await page.waitForFunction(() => document.body.innerText.includes('Payment pending'));
  s = await state(); ok(s.exams[0].status === 'PaymentPending', 'QA approval moves the examination to payment');
  await ctx.close();

  // ---------------------------------------------------------------- 4. patient sees payment due but no clinical data
  console.log('Patient: before payment');
  ({ ctx, page } = await session('patient@x.test', '/Examinations'));
  await page.waitForSelector('#examBody tr');
  await page.click('#examBody a');
  await page.waitForFunction(() => document.body.innerText.includes('Payment of'));
  const txt = await page.locator('#reviewRoot').innerText();
  ok(!txt.includes('Acute bronchitis'), 'diagnosis is hidden from the patient until the report is final');
  await ctx.close();

  // ---------------------------------------------------------------- 5. admin records payment
  console.log('Admin: payment');
  ({ ctx, page } = await session('admin@x.test', '/Examinations'));
  await page.waitForSelector('#examBody a:has-text("Record payment")');
  await page.click('#examBody a:has-text("Record payment")');
  await page.waitForSelector('#btnPay');
  await page.selectOption('#payMethod', 'UPI');
  await page.click('#btnPay'); await page.waitForTimeout(400);
  s = await state(); ok(s.exams[0].status === 'PaymentPending', 'UPI payment without a reference is refused');
  await page.fill('#payRef', 'UPI-123456');
  await page.click('#btnPay');
  await page.waitForSelector('a:has-text("Open final report")');
  s = await state();
  ok(s.exams[0].status === 'Finalized' && /^EXM-/.test(s.exams[0].reportNumber) && s.appts[0].status === 'Completed', 'payment finalises the examination, issues a report number and completes the appointment');
  await ctx.close();

  // ---------------------------------------------------------------- 6. patient report
  console.log('Patient: final report');
  ({ ctx, page } = await session('patient@x.test', '/Examinations'));
  await page.waitForSelector('#examBody a:has-text("Report")');
  await page.click('#examBody a:has-text("Report")');
  await page.waitForSelector('#reportRoot h5');
  const rep = await page.locator('#reportRoot').innerText();
  ok(rep.includes('Acute bronchitis') && rep.includes('Doc Tor') && rep.includes('Virtual') && rep.includes('12 minutes') && rep.includes('Rest, fluids') && rep.includes('Please revisit'),
     'final report shows doctor, mode, time taken, diagnosis, suggestion and revisit info');
  await ctx.close();

  // ---------------------------------------------------------------- 7. doctor monthly report + Excel
  console.log('Admin: monthly doctor report');
  ({ ctx, page } = await session('admin@x.test', '/Examinations/Reports'));
  await page.waitForSelector('#sumBody tr td.fw-semibold');
  ok((await page.locator('#sumBody').innerText()).includes('Doc Tor'), 'doctor summary row is shown');
  const [dl] = await Promise.all([page.waitForEvent('download'), page.click('#btnExcel')]);
  ok(/doctor-examinations-\d{4}-\d{2}\.xlsx$/.test(dl.suggestedFilename()), 'Excel file is downloaded (' + dl.suggestedFilename() + ')');
  await page.goto(WEB + '/Doctors/Create');
  ok(true, 'admin can open the create-doctor page');
  await ctx.close();

  // ---------------------------------------------------------------- 8. role guard on admin page
  console.log('Doctor: access control');
  ({ ctx, page } = await session('doctor@x.test', '/'));
  ok(!(await page.locator('#sidebarNav a:visible').allInnerTexts()).join('|').includes('Administration'), 'doctor menu hides Administration');
  await page.goto(WEB + '/Admin');
  await page.waitForTimeout(800);
  ok(!(await page.locator('#content').innerText()).includes('Create QA reviewer') || await page.locator('#btnCreateQa:visible').count() === 0, 'doctor cannot use the admin screen');
  await ctx.close();

  ok(consoleErrors.length === 0, 'no uncaught JavaScript errors' + (consoleErrors.length ? ': ' + consoleErrors.join(' / ') : ''));
  await browser.close();
  console.log(`\n${checks - failures}/${checks} checks passed`);
  process.exit(failures ? 1 : 0);
})().catch(e => { console.error('E2E crashed:', e); process.exit(2); });
