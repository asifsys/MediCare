// Run: node --test tests/web/slots.test.js
const test = require('node:test');
const assert = require('node:assert');
const Slots = require('../../src/Web/MediCare.Web/wwwroot/js/core/slots.js');

// Wednesday 4 Nov 2026, 10:00 local time
const NOW = new Date(2026, 10, 4, 10, 0, 0);
const WED_MORNING = { dayOfWeek: 3, startTime: '09:00:00', endTime: '12:00:00', slotMinutes: 30, isActive: true };

test('dayIndex accepts numbers and names', () => {
    assert.strictEqual(Slots.dayIndex(3), 3);
    assert.strictEqual(Slots.dayIndex('Wednesday'), 3);
    assert.strictEqual(Slots.dayIndex('0'), 0);
});

test('slots in the past and inside the 30 minute lead time are not offered', () => {
    const days = Slots.generate([WED_MORNING], [], NOW, 1);
    // 09:00..11:30 are 6 slots; at 10:00 now + 30min lead only 10:30, 11:00, 11:30 remain
    assert.deepStrictEqual(days[0].slots.map(s => s.label), ['10:30', '11:00', '11:30']);
});

test('a slot already booked by someone else is removed (taken times arrive in UTC, with or without Z)', () => {
    const eleven = new Date(2026, 10, 4, 11, 0, 0).toISOString();       // ends with Z
    const withoutZ = eleven.replace('Z', '');                            // what an Unspecified DateTime serialises to
    for (const taken of [eleven, withoutZ]) {
        const days = Slots.generate([WED_MORNING], [taken], NOW, 1);
        assert.deepStrictEqual(days[0].slots.map(s => s.label), ['10:30', '11:30']);
    }
});

test('inactive windows are ignored and the next Wednesday is offered when asking 14 days ahead', () => {
    const inactive = Object.assign({}, WED_MORNING, { isActive: false });
    assert.strictEqual(Slots.generate([inactive], [], NOW, 14).length, 0);
    const days = Slots.generate([WED_MORNING], [], NOW, 14);
    assert.strictEqual(days.length, 2);                                  // today (remaining) + next week
    assert.strictEqual(days[1].date, '2026-11-11');
    assert.strictEqual(days[1].slots.length, 6);
});

test('last slot must fit inside the window', () => {
    const w = { dayOfWeek: 4, startTime: '09:00:00', endTime: '10:20:00', slotMinutes: 30, isActive: true };
    const days = Slots.generate([w], [], NOW, 3);                        // Thursday 5 Nov
    assert.deepStrictEqual(days[0].slots.map(s => s.label), ['09:00', '09:30']);
});

test('overlapping windows do not create duplicate slots', () => {
    const a = { dayOfWeek: 4, startTime: '09:00:00', endTime: '10:00:00', slotMinutes: 30, isActive: true };
    const b = { dayOfWeek: 4, startTime: '09:30:00', endTime: '10:30:00', slotMinutes: 30, isActive: true };
    const days = Slots.generate([a, b], [], NOW, 3);
    assert.deepStrictEqual(days[0].slots.map(s => s.label), ['09:00', '09:30', '10:00']);
});
