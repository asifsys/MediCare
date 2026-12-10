--  Using a VALUES Cross Join (Cleaner if you want to avoid repeating values)
INSERT INTO AvailabilitySlots (
    DoctorId, 
    DayOfWeek, 
    StartTime, 
    EndTime, 
    SlotMinutes, 
    IsActive
)
SELECT 
    '2AD4BE73-D0EC-4BC4-BA02-041A5DC7AD3A', 
    d.DayOfWeek, 
    '09:00:00.0000000', 
    '22:00:00.0000000', 
    30, 
    1
FROM (VALUES (1), (2), (3), (4), (5), (6)) AS d(DayOfWeek);
----------------------