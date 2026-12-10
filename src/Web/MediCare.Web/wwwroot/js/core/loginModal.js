(function (window) {
    let modalInstance = null;
    const modal = () => {
        if (!modalInstance) modalInstance = new bootstrap.Modal('#loginModal');
        return modalInstance;
    };

    function show() { modal().show(); }
    function hide() { modal().hide(); }

    function setLoading(btn, loading) {
        $(btn).find('.spinner-border').toggleClass('d-none', !loading);
        $(btn).prop('disabled', loading);
    }

    async function login(email, password) {
        const r = await Api.post('/auth/login', { email, password }, { silent: true });
        console.log("record", r.data);
        const d = r.data || r;
        Api.tokens.access  = d.accessToken;
        Api.tokens.refresh = d.refreshToken;
        Api.tokens.user    = d.user;
        return d.user;
    }

    async function register(payload) {
        const r = await Api.post('/auth/register', payload, { silent: true });
        const d = r.data || r;
        Api.tokens.access  = d.accessToken;
        Api.tokens.refresh = d.refreshToken;
        Api.tokens.user    = d.user;
        return d.user;
    }

    $(function () {
        // jQuery Validation — binds to DataAnnotations rendered on the form
        if ($.validator && $.validator.unobtrusive) {
            $.validator.unobtrusive.parse('#formLogin');
        }

        if (!Auth.hasValidToken()) {
            show();
        } else {
            App.start();
        }

        $('#formLogin').on('submit', async function (e) {
            e.preventDefault();
            if ($(this).valid && !$(this).valid()) return;

            const $btn = $(this).find('button[type=submit]');
            const f = Object.fromEntries(new FormData(this));
            $('#loginError').text('');
            setLoading($btn, true);
            try {
                const user = await login(f.Email || f.email, f.Password || f.password);
                hide();
                Toast.success('Welcome back', user.fullName || user.email);
                App.start();
            } catch (xhr) {
                $('#loginError').text(xhr.responseJSON?.error?.message || xhr.responseJSON?.title || Object.values(xhr.responseJSON?.errors || {}).flat().join(' ') || (xhr.status === 0 ? 'Cannot reach the API gateway. Confirm it is running at http://localhost:7201.' : 'Invalid email or password.'));
            } finally {
                setLoading($btn, false);
            }
        });

        $('#formRegister').on('submit', async function (e) {
            e.preventDefault();
            const $btn = $(this).find('button[type=submit]');
            const f = Object.fromEntries(new FormData(this));
            $('#registerError').text('');

            if (!f.firstName || !f.lastName || !f.email || !f.password) {
                $('#registerError').text('All fields are required.');
                return;
            }
            if (f.password.length < 8) {
                $('#registerError').text('Password must be at least 8 characters.');
                return;
            }

            setLoading($btn, true);
            try {
                const payload = {
                    email: f.email,
                    password: f.password,
                    fullName: `${f.firstName} ${f.lastName}`.trim(),
                    role: f.role
                };
                const user = await register(payload);
                hide();
                Toast.success('Welcome to MediCare');
                App.start();
            } catch (xhr) {
                $('#registerError').text(xhr.responseJSON?.error?.message || xhr.responseJSON?.title || Object.values(xhr.responseJSON?.errors || {}).flat().join(' ') || 'Registration failed.');
            } finally {
                setLoading($btn, false);
            }
        });
    });

    window.LoginModal = { show, hide };
})(window);