// Demo D14: two log lines with the same text. Only the second one keeps MissionId as a field.
// The console prints each log entry as JSON, the format a log store such as Azure receives.
using Microsoft.Extensions.Logging;

using (var factory = LoggerFactory.Create(logging => logging.AddJsonConsole()))
{
    var log = factory.CreateLogger("HireMe.Api.MissionNotifier");
    var missionId = 3;

#pragma warning disable CA2254 // the first line is the mistake the slide shows
    log.LogInformation($"Mission {missionId} published");            // ✗ opaque string
#pragma warning restore CA2254
    log.LogInformation("Mission {MissionId} published", missionId);  // ✓ queryable field
}   // leaving the block writes the pending log lines
