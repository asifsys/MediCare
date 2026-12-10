from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]

def read(path):
    return (ROOT / path).read_text(encoding="utf-8")

class DoctorManagementContractTests(unittest.TestCase):
    def test_create_view_uses_html_helpers_and_requires_schedule(self):
        view = read("src/Web/MediCare.Web/Views/Doctors/Create.cshtml")
        for helper in ("Html.BeginForm", "Html.TextBoxFor", "Html.DropDownListFor",
                       "Html.ValidationMessageFor", "Html.ValidationSummary"):
            self.assertIn(helper, view)
        for field in ("AvailableDate", "StartTime", "EndTime", "SlotMinutes", "SpecialtyId"):
            self.assertIn(field, view)
        self.assertIn('required = "required"', view)

    def test_create_workflow_assigns_doctor_role_and_doctor_user_id(self):
        identity = read("src/Services/Identity.Api/Controllers/AdminUsersController.cs")
        view = read("src/Web/MediCare.Web/Views/Doctors/Create.cshtml")
        self.assertIn('[HttpPost("doctors")]', identity)
        self.assertIn('CreateAccountAsync(request, "Doctor"', identity)
        self.assertIn("userId: accountId", view)
        self.assertIn("role is fixed to Doctor", identity)

    def test_profile_mutations_are_admin_only(self):
        controller = read("src/Services/Doctor.Api/Controllers/DoctorsController.cs")
        self.assertIn('[Authorize(Roles = "Admin")]\n    public async Task<IActionResult> Create', controller)
        self.assertIn('[Authorize(Roles = "Admin")]\n    public async Task<IActionResult> Update', controller)
        self.assertIn('[Authorize(Roles = "Admin")]\n    public async Task<IActionResult> Delete', controller)

    def test_specialty_dropdown_has_api_endpoint(self):
        controller = read("src/Services/Doctor.Api/Controllers/DoctorsController.cs")
        view = read("src/Web/MediCare.Web/Views/Doctors/Create.cshtml")
        self.assertIn('[HttpGet("specialties")]', controller)
        self.assertIn("Api.get('/doctors/specialties')", view)

    def test_availability_uses_domain_weekday_contract(self):
        view = read("src/Web/MediCare.Web/Views/Doctors/Create.cshtml")
        controller = read("src/Services/Doctor.Api/Controllers/DoctorsController.cs")
        self.assertIn("dayOfWeek: selected.getDay()", view)
        self.assertIn("new AddAvailabilityCommand(id, body.DayOfWeek", controller)
        self.assertIn("weekly weekday/time window", view)

    def test_create_normalizes_license_before_duplicate_check(self):
        handler = read("src/Services/Doctor.Api/Features/CreateDoctor/CreateDoctorHandler.cs")
        self.assertIn("var licenseNumber = cmd.LicenseNumber.Trim();", handler)
        self.assertIn("LicenseExistsAsync(licenseNumber, ct)", handler)

    def test_edit_updates_professional_details_and_rejects_duplicate_license(self):
        handler = read("src/Services/Doctor.Api/Features/UpdateDoctor/UpdateDoctorHandler.cs")
        domain = read("src/Services/Doctor.Api/Domain/DoctorProfile.cs")
        self.assertIn("LicenseExistsAsync(licenseNumber, ct, doctor.Id)", handler)
        self.assertIn("UpdateProfessionalDetails(", domain)

    def test_delete_removes_profile_but_keeps_identity_account(self):
        handler = read("src/Services/Doctor.Api/Features/DeleteDoctor/DeleteDoctorHandler.cs")
        view = read("src/Web/MediCare.Web/wwwroot/js/pages/admin.js")
        self.assertIn("_repository.Remove(doctor)", handler)
        self.assertIn("The login account will remain", view)

    def test_create_workflow_has_compensating_cleanup(self):
        view = read("src/Web/MediCare.Web/Views/Doctors/Create.cshtml")
        identity = read("src/Services/Identity.Api/Controllers/AdminUsersController.cs")
        self.assertIn("Api.del('/doctors/' + profileId", view)
        self.assertIn("Api.del('/admin/users/doctors/' + accountId", view)
        self.assertIn('[HttpDelete("doctors/{id:guid}")]', identity)

if __name__ == "__main__":
    unittest.main(verbosity=2)
