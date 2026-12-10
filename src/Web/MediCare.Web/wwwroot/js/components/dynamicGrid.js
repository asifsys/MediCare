(function ($) {
    class DynamicGrid {
        /**
         * cfg = {
         *   el:              selector,
         *   title:           string,
         *   url:             API endpoint that accepts page/size/q/filters/sortBy/sortDir,
         *   columns:         [{ key, title, sortable, searchable, width, align, render, className }],
         *   rowActions:      (row) => html string,
         *   onRowClick:      (row) => void,
         *   pageSize:        number (default 20),
         *   emptyMessage:    string,
         *   extraToolbarHtml:html string,
         *   defaultSort:     { by, dir }
         * }
         */
        constructor(cfg) {
            this.cfg = Object.assign({
                pageSize: 20,
                emptyMessage: 'No records found.',
                defaultSort: { by: null, dir: 'asc' }
            }, cfg);

            this.state = {
                page: 1,
                size: this.cfg.pageSize,
                sortBy: this.cfg.defaultSort.by,
                sortDir: this.cfg.defaultSort.dir,
                global: '',
                columnFilters: {}
            };

            this._reqSeq = 0;
            this._debounce = null;
            this._render();
        }

        _render() {
            const cols = this.cfg.columns;

            const headerCols = cols.map(col => {
                const sortIcon = this.state.sortBy === col.key
                    ? (this.state.sortDir === 'asc' ? '▲' : '▼')
                    : '';
                const alignCls = col.align ? `text-${col.align}` : '';
                const styleAttr = col.width ? `style="width:${col.width}"` : '';
                const sortableAttr = col.sortable ? 'data-sortable="1"' : '';
                return `<th class="${alignCls}" ${styleAttr} ${sortableAttr} data-key="${col.key}">
                            ${col.title}
                            <span class="sort-icon">${sortIcon}</span>
                        </th>`;
            }).join('');

            const filterCols = cols.map(col => {
                const disabled = col.searchable === false ? 'disabled' : '';
                const placeholder = col.searchable === false ? '—' : 'Search…';
                return `<th><input type="text"
                            class="form-control form-control-sm grid-filter"
                            data-key="${col.key}"
                            placeholder="${placeholder}"
                            ${disabled}></th>`;
            }).join('');

            const extraActions = this.cfg.rowActions ? '<th class="text-end">Actions</th>' : '';
            const extraFilterTh = this.cfg.rowActions ? '<th></th>' : '';

            $(this.cfg.el).html(`
                <div class="card">
                    ${this.cfg.title ? `<div class="card-header">${this.cfg.title}</div>` : ''}
                    <div class="grid-toolbar">
                        <div class="input-group input-group-sm">
                            <span class="input-group-text bg-white"><i class="bi bi-search"></i></span>
                            <input type="text" class="form-control" id="gridGlobal"
                                   placeholder="Search across all columns…">
                            <button class="btn btn-outline-secondary" id="gridClear" title="Clear">
                                <i class="bi bi-x-lg"></i>
                            </button>
                        </div>
                        ${this.cfg.extraToolbarHtml || ''}
                        <div class="ms-auto d-flex align-items-center gap-2">
                            <span class="text-muted small">Rows per page</span>
                            <select class="form-select form-select-sm" id="gridPageSize" style="width:80px;">
                                <option>10</option>
                                <option selected>20</option>
                                <option>50</option>
                                <option>100</option>
                            </select>
                        </div>
                    </div>
                    <div class="table-responsive">
                        <table class="table grid-table">
                            <thead>
                                <tr>${headerCols}${extraActions}</tr>
                                <tr class="grid-filter-row">${filterCols}${extraFilterTh}</tr>
                            </thead>
                            <tbody id="gridBody">
                                <tr><td colspan="${cols.length + (this.cfg.rowActions ? 1 : 0)}"
                                         class="text-center py-5">
                                    <div class="spinner-border text-primary"></div>
                                </td></tr>
                            </tbody>
                        </table>
                    </div>
                    <div class="grid-pagination">
                        <span id="gridInfo"></span>
                        <nav><ul class="pagination" id="gridPager"></ul></nav>
                    </div>
                </div>
            `);

            this._bind();
            // Load only once the user is signed in. Pages build their grids as soon as the HTML is parsed, which is
            // BEFORE the person has signed in; a request sent then failed with 401 and the grid stayed empty for the
            // rest of the session. App.onReady runs now when already signed in, or right after the login completes.
            if (window.App && App.onReady) App.onReady(() => this.load()); else this.load();
        }

        _bind() {
            const self = this;

            $(this.cfg.el).on('input', '#gridGlobal', function () {
                clearTimeout(self._debounce);
                const v = $(this).val();
                self._debounce = setTimeout(() => {
                    self.state.global = v;
                    self.state.page = 1;
                    self.load();
                }, 350);
            });

            $(this.cfg.el).on('input', '.grid-filter', function () {
                const $inp = $(this);
                const key = $inp.data('key');
                const val = $inp.val();
                clearTimeout($inp.data('t'));
                $inp.data('t', setTimeout(() => {
                    if (val) self.state.columnFilters[key] = val;
                    else delete self.state.columnFilters[key];
                    self.state.page = 1;
                    self.load();
                }, 350));
            });

            $(this.cfg.el).on('click', 'th[data-sortable]', function () {
                const key = $(this).data('key');
                if (self.state.sortBy === key) {
                    self.state.sortDir = self.state.sortDir === 'asc' ? 'desc' : 'asc';
                } else {
                    self.state.sortBy = key;
                    self.state.sortDir = 'asc';
                }
                self.load();
            });

            $(this.cfg.el).on('change', '#gridPageSize', function () {
                self.state.size = parseInt($(this).val(), 10);
                self.state.page = 1;
                self.load();
            });

            $(this.cfg.el).on('click', '#gridPager a', function (e) {
                e.preventDefault();
                const p = parseInt($(this).data('page'), 10);
                if (p && p !== self.state.page) {
                    self.state.page = p;
                    self.load();
                }
            });

            $(this.cfg.el).on('click', '#gridClear', function () {
                self.state.global = '';
                self.state.columnFilters = {};
                self.state.page = 1;
                $(self.cfg.el).find('#gridGlobal').val('');
                $(self.cfg.el).find('.grid-filter').val('');
                self.load();
            });

            if (this.cfg.onRowClick) {
                $(this.cfg.el).on('click', 'tbody tr[data-id]', function (e) {
                    if ($(e.target).closest('button, a').length) return;
                    self.cfg.onRowClick($(this).data('row'));
                });
            }
        }

        async load() {
            const seq = ++this._reqSeq;
            const s = this.state;
            const cfg = this.cfg;

            const params = new URLSearchParams({ page: s.page, size: s.size });
            if (s.sortBy) params.set('sortBy', s.sortBy);
            if (s.sortBy) params.set('sortDir', s.sortDir);
            if (s.global) params.set('q', s.global);
            if (Object.keys(s.columnFilters).length)
                params.set('filters', JSON.stringify(s.columnFilters));

            const colCount = cfg.columns.length + (cfg.rowActions ? 1 : 0);
            $(cfg.el).find('#gridBody').html(
                `<tr><td colspan="${colCount}" class="text-center py-5">
                    <div class="spinner-border text-primary"></div>
                 </td></tr>`);

            try {
                const res = await Api.get(`${cfg.url}${cfg.url.includes('?') ? '&' : '?'}${params}`, { silent: true });
                if (seq !== this._reqSeq) return;

                // Accept either {items,total} at root or nested under .data
                const payload = res.data || res;
                this._paint(payload);
            } catch (e) {
                if (seq !== this._reqSeq) return;
                // Say WHY it failed instead of showing a blank grid: a stopped service, an expired sign-in and a
                // server error need different fixes.
                const status = e && e.status;
                const hint = status === 0 ? 'The browser got no answer from the gateway (http://localhost:7201). Is it running?'
                    : (status === 502 || status === 503 || status === 504) ? 'The service behind ' + cfg.url.split('/')[1] + ' is not running or not reachable (HTTP ' + status + '). Start it, then retry.'
                    : status === 401 ? 'Your session expired. Please sign in again.'
                    : status === 403 ? 'Your role is not allowed to see this list.'
                    : (Api.errorMessage ? Api.errorMessage(e) : 'Failed to load data.');
                const ref = e && e.getResponseHeader && e.getResponseHeader('X-Correlation-Id');
                $(cfg.el).find('#gridBody').html(
                    `<tr><td colspan="${colCount}" class="text-center text-danger py-5">
                        <i class="bi bi-exclamation-triangle fs-3 d-block mb-2"></i>
                        <div class="fw-semibold">Could not load this list</div>
                        <div class="small">${this._escape(hint)}${ref ? ' <span class="text-muted">Reference: ' + this._escape(ref) + '</span>' : ''}</div>
                        <button class="btn btn-sm btn-outline-danger mt-2" data-grid-retry>Retry</button>
                     </td></tr>`);
                $(cfg.el).find('[data-grid-retry]').off('click').on('click', () => this.load());
            }
        }

        _paint(payload) {
            const items = payload?.items || payload?.Items || [];
            const total = payload?.total ?? payload?.Total ?? 0;
            const cols = this.cfg.columns;
            const colCount = cols.length + (this.cfg.rowActions ? 1 : 0);

            if (!items.length) {
                $(this.cfg.el).find('#gridBody').html(
                    `<tr><td colspan="${colCount}" class="text-center text-muted py-5">
                        <i class="bi bi-inbox fs-2 d-block mb-2"></i>
                        ${this.cfg.emptyMessage}
                     </td></tr>`);
            } else {
                const self = this;
                const rows = items.map(row => {
                    const tds = cols.map(col => {
                        const val = self._get(row, col.key);
                        const html = col.render ? col.render(val, row) : self._escape(val);
                        const cls = [col.align ? 'text-' + col.align : '', col.className || '']
                            .filter(Boolean).join(' ');
                        return `<td class="${cls}">${html}</td>`;
                    }).join('');
                    const actions = self.cfg.rowActions
                        ? `<td class="text-end">${self.cfg.rowActions(row)}</td>` : '';
                    return `<tr data-id="${row.id}">${tds}${actions}</tr>`;
                }).join('');

                $(this.cfg.el).find('#gridBody').html(rows);

                // Attach the row data for onRowClick
                const $rows = $(this.cfg.el).find('#gridBody tr');
                items.forEach((r, i) => $rows.eq(i).data('row', r));
            }

            const from = total === 0 ? 0 : (this.state.page - 1) * this.state.size + 1;
            const to = Math.min(this.state.page * this.state.size, total);
            $(this.cfg.el).find('#gridInfo').text(`Showing ${from}–${to} of ${total}`);

            this._renderPager(total);
            // Optional hook so a page can enrich the freshly painted rows (e.g. fill in patient names).
            if (this.cfg.onLoaded) this.cfg.onLoaded(items);
        }

        _renderPager(total) {
            const pages = Math.max(1, Math.ceil(total / this.state.size));
            const cur = this.state.page;
            const win = 2;
            let html = '';

            const mk = (p, label, disabled, active) => `
                <li class="page-item ${disabled ? 'disabled' : ''} ${active ? 'active' : ''}">
                    <a class="page-link" href="#" data-page="${p}">${label}</a>
                </li>`;

            html += mk(cur - 1, '&laquo;', cur === 1, false);
            for (let p = 1; p <= pages; p++) {
                if (p === 1 || p === pages || Math.abs(p - cur) <= win) {
                    html += mk(p, p, false, p === cur);
                } else if (Math.abs(p - cur) === win + 1) {
                    html += `<li class="page-item disabled"><span class="page-link">…</span></li>`;
                }
            }
            html += mk(cur + 1, '&raquo;', cur === pages, false);

            $(this.cfg.el).find('#gridPager').html(html);
        }

        _get(obj, path) {
            return path.split('.').reduce((o, k) => (o == null ? o : o[k]), obj);
        }

        _escape(v) {
            if (v == null) return '';
            return String(v).replace(/[&<>"']/g, c =>
            ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
        }

        refresh() { this.load(); }
    }

    window.DynamicGrid = DynamicGrid;
})(jQuery);