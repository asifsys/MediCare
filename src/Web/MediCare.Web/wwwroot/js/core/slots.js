/*
 * Booking-slot generator (pure functions, no DOM, unit-tested with node: tests/web/slots.test.js).
 *
 * A doctor publishes WEEKLY availability windows (e.g. Monday 09:00-12:00, 30-minute slots). The booking screen
 * needs concrete bookable times for the next N days, minus the times other patients already took and minus the
 * past. Window times are treated as the browser's local time (single-timezone deployment, e.g. India).
 */
(function (root, factory) {
    if (typeof module === 'object' && module.exports) module.exports = factory();
    else root.Slots = factory();
})(typeof self !== 'undefined' ? self : this, function () {
    'use strict';

    const DAYS = { sunday: 0, monday: 1, tuesday: 2, wednesday: 3, thursday: 4, friday: 5, saturday: 6 };

    // The API sends the weekday as a number (0 = Sunday) or, depending on JSON settings, as a name.
    function dayIndex(d) {
        if (typeof d === 'number') return d;
        const n = Number(d);
        if (!Number.isNaN(n)) return n;
        return DAYS[String(d).toLowerCase()];
    }

    // "09:30:00" -> 570 minutes after midnight
    function minutesOf(t) {
        const p = String(t).split(':');
        return parseInt(p[0], 10) * 60 + parseInt(p[1] || '0', 10);
    }

    // Times from the API are UTC but may lack the trailing "Z"; without it the browser would read them as local.
    function utcMs(s) {
        const str = String(s);
        return new Date(/Z$|[+-]\d\d:\d\d$/.test(str) ? str : str + 'Z').getTime();
    }

    /**
     * @param availability [{ dayOfWeek, startTime, endTime, slotMinutes, isActive }]
     * @param takenUtc     start times already booked (ISO strings, UTC)
     * @param now          Date used as "now"
     * @param days         how many days ahead to offer (default 14)
     * @param leadMinutes  do not offer slots starting sooner than this (default 30)
     * @returns [{ date: 'YYYY-MM-DD', day: Date, slots: [{ iso, label }] }]  only days that have slots
     */
    function generate(availability, takenUtc, now, days, leadMinutes) {
        days = days || 14;
        leadMinutes = leadMinutes === undefined ? 30 : leadMinutes;
        const taken = new Set((takenUtc || []).map(utcMs));
        const earliest = now.getTime() + leadMinutes * 60000;
        const out = [];

        for (let i = 0; i < days; i++) {
            const day = new Date(now.getFullYear(), now.getMonth(), now.getDate() + i);
            const seen = new Set();
            const slots = [];
            (availability || []).filter(a => a.isActive !== false && dayIndex(a.dayOfWeek) === day.getDay()).forEach(a => {
                const step = a.slotMinutes || 30;
                const end = minutesOf(a.endTime);
                for (let m = minutesOf(a.startTime); m + step <= end; m += step) {
                    const start = new Date(day.getFullYear(), day.getMonth(), day.getDate(), Math.floor(m / 60), m % 60);
                    const ms = start.getTime();
                    if (ms < earliest || taken.has(ms) || seen.has(ms)) continue;
                    seen.add(ms);
                    slots.push({ ms, iso: start.toISOString(), label: pad(start.getHours()) + ':' + pad(start.getMinutes()) });
                }
            });
            if (slots.length) {
                slots.sort((x, y) => x.ms - y.ms);
                out.push({ date: day.getFullYear() + '-' + pad(day.getMonth() + 1) + '-' + pad(day.getDate()), day, slots });
            }
        }
        return out;
    }

    function pad(n) { return String(n).padStart(2, '0'); }

    return { generate, dayIndex, minutesOf, utcMs };
});
