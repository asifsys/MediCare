#!/usr/bin/env python3
"""
MediCare sanity checks (no database, no .NET build, no network needed).  Run from the repo root:
    python3 tests/medicare_sanity.py
It verifies the wiring that, when wrong, produced the original "services not connected" / "network error" problems:
ports, per-service databases, JWT settings, gateway routes, role names, script/menus, and JavaScript syntax.
"""
import json, re, subprocess, sys, pathlib

ROOT = pathlib.Path(__file__).resolve().parents[1]
SVC = ROOT / "src" / "Services"
failures = []

def check(cond, label):
    print(("  PASS " if cond else "  FAIL ") + label)
    if not cond: failures.append(label)

def load_json(p):
    text = pathlib.Path(p).read_text(encoding="utf-8-sig")
    text = re.sub(r'^\s*//.*$', '', text, flags=re.M)             # appsettings may contain // comments
    return json.loads(text)

services = {
    "Identity": 7101, "Patient": 7102, "Doctor": 7103, "Appointment": 7104, "Payment": 7105,
    "Report": 7106, "Notification": 7107, "Telemedicine": 7108, "Examination": 7109,
}

print("Services: ports, databases, JWT")
dbs, keys = {}, set()
for name, port in services.items():
    d = SVC / f"{name}.Api"
    check(d.is_dir(), f"{name}.Api exists")
    urls = (d / "Properties" / "launchSettings.json").read_text(encoding="utf-8-sig")
    check(f"localhost:{port}" in urls, f"{name} launches on port {port}")
    cfg = load_json(d / "appsettings.json")
    conns = cfg.get("ConnectionStrings", {})
    sql = [v for v in conns.values() if "Database=" in v]
    check(len(sql) >= 1, f"{name} has a SQL Server connection string")
    for v in sql:
        db = re.search(r"Database=([^;]+)", v).group(1)
        dbs.setdefault(db, []).append(name)
    jwt = cfg.get("Jwt", {})
    if jwt: keys.add(jwt.get("SigningKey"))
    prog = (d / "Program.cs").read_text(encoding="utf-8-sig")
    check("MapInboundClaims = false" in prog, f"{name} keeps JWT claim names ('sub') as issued")
check(all(len(v) == 1 for v in dbs.values()), "every service uses its OWN database: " + ", ".join(sorted(dbs)))
check(len(keys) == 1, "all services share one JWT signing key (otherwise tokens are rejected between services)")

print("Gateway")
gw = load_json(ROOT / "src/Gateway/MediCare.Gateway/appsettings.json")
routes = {k: v["Match"]["Path"] for k, v in gw["ReverseProxy"]["Routes"].items()}
clusters = gw["ReverseProxy"]["Clusters"]
check("/api/examinations/{**catch-all}" in routes.values(), "route for /api/examinations")
check(any("7109" in d["Address"] for c in clusters.values() for d in c["Destinations"].values()), "examination cluster points to port 7109")
for r in gw["ReverseProxy"]["Routes"].values():
    check(r["ClusterId"] in clusters, f"route {r['Match']['Path']} has a cluster")
origins = json.dumps(gw)
check("http://localhost:5000" in origins and "127.0.0.1:5000" in origins, "CORS allows localhost and 127.0.0.1 on the web port")

print("Roles and security")
seed = (SVC / "Identity.Api/Infrastructure/DbSeeder.cs").read_text(encoding="utf-8-sig")
check(all(f'"{r}"' in seed for r in ["Patient", "Doctor", "QA", "Admin"]), "four roles are seeded: Patient, Doctor, QA, Admin")
doc = (SVC / "Doctor.Api/Controllers/DoctorsController.cs").read_text(encoding="utf-8-sig")
m = re.search(r'\[HttpPost\]\s*(//.*\n)?\s*(\[Authorize\(Roles = "Admin"\)\])?', doc)
check(bool(m and m.group(2)), "creating a doctor profile requires the Admin role")
auth = (SVC / "Identity.Api/Controllers/AuthController.cs").read_text(encoding="utf-8-sig")
check('HttpPost("refresh")' in auth and 'HttpPost("logout")' in auth, "Identity serves /auth/refresh and /auth/logout (the web client calls them)")
exa = (SVC / "Examination.Api/Controllers/ExaminationsController.cs").read_text(encoding="utf-8-sig")
check('[Authorize(Roles = "QA,Admin")]' in exa and '[Authorize(Roles = "Admin,QA")]' in exa and '[Authorize(Roles = "Doctor")]' in exa,
      "examination actions are restricted: Doctor writes, QA/Admin review, Admin/QA record payment")
appt = (SVC / "Appointment.Api/Program.cs").read_text(encoding="utf-8-sig")
check("JsonStringEnumConverter" in appt, "Appointment API returns enums as text (UI compares 'Confirmed', 'Video')")
for s in ["Doctor", "Patient", "Appointment", "Report"]:
    check((SVC / f"{s}.Api/Infrastructure/GuidKeyConvention.cs").exists(), f"{s}: app-assigned Guid keys inserted, not updated (fixes the HTTP 500 when adding children)")

print("Logging, correlation and notifications")
gwp = (ROOT / "src/Gateway/MediCare.Gateway/Program.cs").read_text(encoding="utf-8-sig")
check('WithExposedHeaders("X-Correlation-Id")' in gwp, "gateway exposes X-Correlation-Id to the browser (CORS)")
check("api/system/status" in gwp, "gateway serves /api/system/status")
for name in services:
    d = SVC / f"{name}.Api"
    p = (d / "Program.cs").read_text(encoding="utf-8-sig")
    cfg = load_json(d / "appsettings.json")
    check("UseSerilog(" in p and "Seq" in cfg and "UseCorrelationId" in p, f"{name} logs to Seq with the correlation ID")
keys2 = {load_json(SVC / f"{n}.Api/appsettings.json").get("Internal", {}).get("ApiKey") for n in ["Notification", "Appointment", "Examination"]}
check(len(keys2) == 1 and None not in keys2, "Notification, Appointment and Examination share the internal notification key")
check('HttpPost("internal")' in (SVC / "Notification.Api/Controllers/NotificationsController.cs").read_text(encoding="utf-8-sig"), "Notification API accepts internal notifications")
check('HttpGet("bills")' in exa, "examination bills endpoint exists (Billing page)")
check("App.onReady(() => this.load())" in (ROOT / "src/Web/MediCare.Web/wwwroot/js/components/dynamicGrid.js").read_text(encoding="utf-8-sig"),
      "grids load only after sign-in (no empty lists after login)")
bad_pages = [p.name for p in (ROOT / "src/Web/MediCare.Web/Views").rglob("*.cshtml")
             if "Api." in p.read_text(encoding="utf-8-sig") and "$(function" in p.read_text(encoding="utf-8-sig")
             and p.parent.name not in ("Shared",)]
check(not bad_pages, "no page requests data at DOM-ready before sign-in" + ("" if not bad_pages else ": " + ", ".join(bad_pages)))

print("Scripts and docs")
start = (ROOT / "scripts/start-all.ps1").read_text(encoding="utf-8-sig")
check("Examination.Api" in start and "7109" in start, "start-all.ps1 starts the Examination service")
check("Examination.Api" in (ROOT / "MediCare.slnx").read_text(encoding="utf-8-sig"), "solution includes Examination.Api")

print("JavaScript syntax (node --check)")
js = [p for p in (ROOT / "src/Web/MediCare.Web/wwwroot/js").rglob("*.js")]
bad = []
for p in js:
    r = subprocess.run(["node", "--check", str(p)], capture_output=True, text=True)
    if r.returncode: bad.append(f"{p.name}: {r.stderr.strip().splitlines()[0] if r.stderr else ''}")
check(not bad, f"{len(js)} JavaScript files parse" + ("" if not bad else " - " + "; ".join(bad)))

print("Web unit tests (node --test)")
r = subprocess.run(["node", "--test", str(ROOT / "tests/web/slots.test.js")], capture_output=True, text=True)
check(r.returncode == 0, "slot generator tests pass")

print(f"\n{'ALL CHECKS PASSED' if not failures else str(len(failures)) + ' CHECK(S) FAILED'}")
sys.exit(1 if failures else 0)
