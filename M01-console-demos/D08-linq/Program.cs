// Demo D08: LINQ reads like SELECT ... WHERE ... ORDER BY, on objects.
Mission[] missions =
[
    new("Translate product brochure", MissionStatus.Open, new DateOnly(2026, 12, 15)),
    new("Fix old invoice export", MissionStatus.Completed, new DateOnly(2026, 9, 1)),
    new("Build landing page", MissionStatus.Open, new DateOnly(2026, 11, 30)),
    new("Write draft specification", MissionStatus.Draft, new DateOnly(2027, 1, 10)),
];

var open = missions.Where(m => m.Status == MissionStatus.Open)   // WHERE
                   .OrderBy(m => m.Deadline)                     // ORDER BY
                   .Select(m => m.TitleEn);                      // SELECT

Console.WriteLine($"open: {string.Join(", ", open)}");

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public record Mission(string TitleEn, MissionStatus Status, DateOnly Deadline);
