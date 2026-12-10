# How bills, reports and request tracing work

Written for the second delivery. Everything here describes what the code does now.

---

## 1. How a bill is generated

A **bill** is created automatically at one moment: when **QA approves the doctor's examination** ("final submission").
There is no separate bills table; a bill is a view of the examination record, so amount, payment and report cannot disagree.

| Step | Who | What happens | Bill |
|---|---|---|---|
| 1 | Patient | books an appointment (the doctor's fee is copied onto it) | none yet |
| 2 | Doctor | confirms, examines (physical or telehealth), fills the form, **Submit to QA** | none yet |
| 3 | QA | ticks the four checks, confirms the **amount to charge** (defaults to the appointment fee), **Approve** | **Issued**, number `BILL-yyyyMM-XXXXXX`, amount due set. The patient gets a "Bill issued" notification |
| 4 | Admin or QA (billing desk) | patient pays; staff records **amount, method (Cash/Card/UPI/Online/Insurance) and reference** on the Review screen | bill becomes **Paid** |
| 5 | system | examination becomes Final, **report number** `EXM-yyyyMM-XXXXXX` is issued, appointment is marked Completed, patient and doctor are notified | Paid, linked to the report |

Rules enforced in code (`ExaminationRecord.cs`, unit-tested): the amount paid must be at least the amount due; card/UPI/online payments need a
reference; a bill cannot be paid twice; a returned examination has no bill until QA approves it again.

Where to see bills: **Billing** page (patient: own bills; doctor: bills of own examinations; QA/Admin: all). API: `GET /api/examinations/bills`.

*What was wrong before:* the Billing page listed invoices of the Payment service. That service creates an invoice only when it receives an
"appointment booked" message from RabbitMQ, and **no service in the solution ever published that message**, so the page was always empty.
That online-invoice list is still on the Billing page but appears only if such invoices exist. Taking card payments online (Stripe) is not
connected to the examination bill; see "Next steps" in IMPLEMENTATION-NOTES.

---

## 2. How a report is generated

There are two kinds, both on the **Reports** page.

**A. Examination report (generated, nothing to upload).** Created at step 5 above, the moment payment is recorded.
Content: report number, patient, doctor, appointment time, **physical or virtual**, start and end time, **minutes taken**, vitals, findings,
diagnosis, treatment plan, the doctor's **final suggestion**, **revisit date**, QA verifier and payment summary. The patient opens it from
Reports, Billing or Examinations; anyone can print it or save it as PDF (browser print dialog). It is not visible to the patient before payment.
API: `GET /api/examinations/{id}/report` (409 until the examination is final).

**B. Uploaded documents** (lab results, prescriptions, radiology, discharge summaries). A doctor or admin chooses **Upload Report**; the
Report service stores the file and metadata; the patient downloads it. These are not created automatically.

**Doctor monthly report (management):** Doctor Report page -> pick month -> counts per doctor (total, final, in QA, draft, awaiting payment,
physical, virtual, average minutes, revenue) -> **Download Excel** (sheets *Doctor Summary* and *Examinations*).

---

## 3. Notifications

Notifications are created by direct calls to the Notification service (secret `Internal:ApiKey`, identical in the Notification, Appointment and
Examination `appsettings.json`; change it for any real deployment). They are sent when: an appointment is requested (doctor and patient), confirmed
(patient), cancelled (the other person), an examination is returned by QA (doctor), a bill is issued (patient), a report is ready (patient and
doctor). A notification failure never blocks the action.
*Why not events:* the solution contains consumers for RabbitMQ events but nothing that publishes them, so notifications were never created.

---

## 4. Correlation IDs and log tracing: what works when

**Goal:** take one failed click and see everything every service did for it.

| Layer | What it does | Starts working when |
|---|---|---|
| Browser (`api.js`) | adds `X-Correlation-Id: <new guid>` to every API call; keeps the last 40 in the tab | the web app is open |
| Gateway | keeps the ID (or creates one for Swagger/curl), logs `METHOD path -> status in N ms [CorrelationId ...]`, returns the ID in the response, and lists the header in CORS *exposed headers* so JavaScript can read it | the gateway is running (restart it after this update) |
| Each service | `UseCorrelationId` reads the header, puts it on every log line of that request and forwards it when it calls another service | that service is running |
| Seq | collects the structured logs of all services (Identity and Examination now included) so you can search by ID | **Seq is installed and running on http://localhost:5341**; otherwise logs stay in each service's console |

**Steps**
1. Reproduce the problem. If a toast appears it shows a *Reference ID*.
2. Sign in as Admin -> Administration -> **Correlation / Logs**. First look at **System status**: a service marked *down* explains 502/503
   errors; *not ready* means it cannot reach SQL Server.
3. Click **Run check** under *Tracing check*. PASS = the browser, CORS and gateway trace correctly. FAIL = the gateway is an old build or not running.
4. In *Find a request*, click the failed request in the list (red rows are errors). The ID is filled in.
5. Click **Open in Seq** (searches `CorrelationId = '<id>'`). You see the gateway line and the lines of every service the request passed, in order.
   Narrow with `Service = 'Examination.Api'`. No Seq? Search the same ID in each service console window.
6. Read the error line (exception and stack trace) in the service that failed. No lines from a service at all = the request never reached it
   (service down, wrong port, or a gateway route problem).

Limits: IDs from before this update were not exposed to the browser; the gateway's own log is console only (not in Seq); Seq must be installed
separately (https://datalust.co/seq).
