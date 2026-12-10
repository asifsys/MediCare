(function (window) {
    let modalInstance = null;

    function modal() {
        if (!modalInstance) modalInstance = new bootstrap.Modal('#loginModal');
        return modalInstance;
    }

    function show() { modal().show(); }
    function hide() { modal().hide(); }

    function setLoading(btn, loading) {
        const spinner = $(btn).find('.spinner-border');
        loading ? spinner.removeClass('d-none') : spinner.addClass('d-none');
        $(btn).prop('disabled', loading);
    }

    async function login(email, password) {
        const r = await Api.post('/auth/login', { email, password }, { silent: true });
        const data = r.data || r;
        Api.tokens.access = data.accessToken;
        Api.tokens.refresh = data.refreshToken;
        Api.tokens.user = data.user;
        return data.user;
    }

    async function register(payload) {
        const r = await Api.post('/auth/register', payload, { silent: true });
        const data = r.data || r;
        Api.tokens.access = data.accessToken;
        Api.tokens.refresh = data.refreshToken;
        Api.tokens.user = data.user;
        return data.user;
    }

    $(function () {
        // Show modal on first load if no valid token
        if (!Auth.hasValidToken()) {
            show();
        } else {
            App.start();
        }

        // ---- Login form ----
        $('#formLogin').on('submit', async function (e) {
            e.preventDefault();
            const $btn = $(this).find('button[type=submit]');
            const f = Object.fromEntries(new FormData(this));
            $('#loginError').text('');

            if (!f.email || !f.password) {
                $('#loginError').text('Email and password are required.');
                return;
            }

            setLoading($btn, true);
            try {
                const user = await login(f.email, f.password);
                hide();
                Toast.success('Welcome back', user.fullName || user.email);
                App.start();
            } catch (xhr) {
                const msg = xhr.responseJSON?.error?.message || 'Invalid email or password.';
                $('#loginError').text(msg);
            } finally {
                setLoading($btn, false);
            }
        });

        // ---- Register form ----
        $('#formRegister').on('submit', async function (e) {
            debbuger;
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
                Toast.success('Welcome to MediCare', 'Your account has been created.');
                App.start();
            } catch (xhr) {
                const msg = xhr.responseJSON?.error?.message || 'Registration failed.';
                $('#registerError').text(msg);
            } finally {
                setLoading($btn, false);
            }
        });
    });

    window.LoginModal = { show, hide };
})(window);