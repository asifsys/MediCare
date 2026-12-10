(function (window) {
    function show(type, title, message, delay = 5000) {
        const id = 'toast-' + Date.now() + Math.random().toString(36).slice(2, 7);
        const map = {
            success: { cls: 'text-bg-success', icon: 'bi-check-circle-fill' },
            error: { cls: 'text-bg-danger', icon: 'bi-x-circle-fill' },
            warn: { cls: 'text-bg-warning', icon: 'bi-exclamation-triangle-fill' },
            info: { cls: 'text-bg-primary', icon: 'bi-info-circle-fill' }
        };
        const cfg = map[type] || map.info;

        const html = `
            <div id="${id}" class="toast align-items-center border-0 ${cfg.cls}" role="alert">
              <div class="d-flex">
                <div class="toast-body d-flex align-items-start gap-2">
                  <i class="bi ${cfg.icon} mt-1"></i>
                  <div>
                    <div class="fw-semibold">${escapeHtml(title)}</div>
                    ${message ? `<div class="small opacity-90">${escapeHtml(message)}</div>` : ''}
                  </div>
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
              </div>
            </div>`;

        $('#toastContainer').append(html);
        const el = document.getElementById(id);
        const toast = new bootstrap.Toast(el, { delay });
        toast.show();
        el.addEventListener('hidden.bs.toast', () => el.remove());
    }

    function escapeHtml(s) {
        if (s == null) return '';
        return String(s).replace(/[&<>"']/g, c =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    window.Toast = {
        success: (t, m) => show('success', t, m),
        error: (t, m) => show('error', t, m),
        warn: (t, m) => show('warn', t, m),
        info: (t, m) => show('info', t, m)
    };
})(window);