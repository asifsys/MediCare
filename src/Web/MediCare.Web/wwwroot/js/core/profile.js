/*
 * Patient profile gate.
 * Registering creates a LOGIN only; the medical profile (name, date of birth, gender...) lives in the Patient
 * service and did not exist for new patients, so booking and the doctor's examination screen had no patient to
 * show. Right after sign-in a patient without a profile gets a small mandatory form.
 */


(function (window) {
    'use strict';

    let currentProfile = null;

    function okKey() {
        return 'mc.profile.ok.' + Auth.currentUserId();
    }

    function profileKey() {
        return 'mc.profile.data.' + Auth.currentUserId();
    }

    // Cache only the name fields needed by the UI.
    // Do not persist DOB, gender or other medical/personal details.
    function cacheProfile(profile) {
        if (!profile) return;

        const firstName = profile.firstName || '';
        const lastName = profile.lastName || '';

        currentProfile = {
            ...profile,
            firstName,
            lastName,
            fullName: profile.fullName ||
                profile.patientFullName ||
                `${firstName} ${lastName}`.trim()
        };

        try {
            sessionStorage.setItem(profileKey(), JSON.stringify({
                firstName: currentProfile.firstName,
                lastName: currentProfile.lastName,
                fullName: currentProfile.fullName
            }));

            sessionStorage.setItem(okKey(), '1');
        } catch (e) {
            // Storage unavailable: retain the in-memory profile.
        }
    }

    function restoreProfile() {
        try {
            const saved = sessionStorage.getItem(profileKey());

            if (saved) {
                const profile = JSON.parse(saved);
                if (profile && typeof profile === 'object') {
                    currentProfile = profile;
                    return true;
                }
            }
        } catch (e) {
            currentProfile = null;
        }

        return false;
    }

    async function ensure() {
        if (Auth.currentRole() !== 'Patient') return true;

        // Already loaded during this page session.
        if (currentProfile) return true;

        // Reuse cached profile after page navigation/reload.
        if (restoreProfile()) return true;

        try {
            // Existing API call: no additional API endpoint.
            const r = await Api.get('/patients/me', { silent: true });

            const profile = r.data || r;

            if (!profile || typeof profile !== 'object') {
                return false;
            }

            cacheProfile(profile);
            return true;

        } catch (xhr) {
            if (xhr && xhr.status === 404) {
                open();
                return false;
            }

            // Preserve existing behavior when Patient API is unavailable.
            return true;
        }
    }

    function getCurrent() {
        return currentProfile;
    }

    function getFullName() {
        const p = currentProfile;

        if (!p) return '';

        return p.fullName ||
            `${p.firstName || ''} ${p.lastName || ''}`.trim();
    }

    function open() {
        if ($('#profileModal').length) return;

        const full = (Auth.currentUserName() || '').split(/\s+/);
        const first = full[0] || '';
        const last = full.slice(1).join(' ');

        const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        }[c]));

        $('body').append(`
            <div class="modal fade" id="profileModal"
                 data-bs-backdrop="static"
                 data-bs-keyboard="false" tabindex="-1">

              <div class="modal-dialog modal-dialog-centered">
                <div class="modal-content">

                  <div class="modal-header">
                    <h5 class="modal-title">
                      <i class="bi bi-person-vcard me-2"></i>
                      Complete your patient profile
                    </h5>
                  </div>

                  <form id="profileForm">
                    <div class="modal-body">

                      <p class="text-muted small">
                        We need a few details before you can book
                        appointments and receive reports.
                      </p>

                      <div class="row g-2">

                        <div class="col-6">
                          <label class="form-label">First name</label>
                          <input class="form-control" name="firstName"
                                 value="${esc(first)}" required maxlength="100">
                        </div>

                        <div class="col-6">
                          <label class="form-label">Last name</label>
                          <input class="form-control" name="lastName"
                                 value="${esc(last)}" required maxlength="100">
                        </div>

                        <div class="col-6">
                          <label class="form-label">Date of birth</label>
                          <input type="date" class="form-control"
                                 name="dob" required>
                        </div>

                        <div class="col-6">
                          <label class="form-label">Gender</label>
                          <select class="form-select" name="gender">
                            <option>Male</option>
                            <option>Female</option>
                            <option>Other</option>
                            <option value="PreferNotToSay">
                              Prefer not to say
                            </option>
                          </select>
                        </div>

                        <div class="col-6">
                          <label class="form-label">Phone (optional)</label>
                          <input class="form-control" name="phone"
                                 maxlength="30">
                        </div>

                        <div class="col-6">
                          <label class="form-label">
                            Blood group (optional)
                          </label>
                          <input class="form-control" name="bloodGroup"
                                 maxlength="5" placeholder="O+">
                        </div>

                      </div>

                      <div class="text-danger small mt-2"
                           id="profileError"></div>
                    </div>

                    <div class="modal-footer">
                      <button type="submit" class="btn btn-primary">
                        Save profile
                      </button>
                    </div>

                  </form>
                </div>
              </div>
            </div>
        `);

        const m = new bootstrap.Modal('#profileModal');
        m.show();

        $('#profileForm').on('submit', async function (e) {
            e.preventDefault();

            const f = Object.fromEntries(new FormData(this));
            $('#profileError').text('');

            try {
                const payload = {
                    userId: Auth.currentUserId(),
                    firstName: f.firstName.trim(),
                    lastName: f.lastName.trim(),
                    dob: f.dob,
                    gender: f.gender,
                    phone: f.phone || null,
                    bloodGroup: f.bloodGroup || null
                };

                const r = await Api.post('/patients', payload, {
                    silent: true
                });

                const saved = r.data || r;

                cacheProfile({
                    ...(saved && typeof saved === 'object' ? saved : {}),
                    ...payload
                });

                $('#profileModal').one('hidden.bs.modal', function () {
                    $(this).remove();
                });

                m.hide();

                Toast.success('Profile saved',
                    'You can now book appointments.');

            } catch (xhr) {
                $('#profileError').text(Api.errorMessage(xhr));
            }
        });
    }

    window.Profile = {ensure, open, getCurrent, getFullName };

})(window);

