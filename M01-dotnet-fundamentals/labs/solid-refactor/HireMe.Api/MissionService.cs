/// <summary>
/// Publishes a mission: a Client moves a Mission from Draft to Open,
/// and the Client is notified by email or SMS.
/// </summary>
public class MissionService
{
    public IResult Publish(int id, PublishRequest request)
    {
        // Find the mission
        var mission = Database.Missions.FirstOrDefault(m => m.Id == id);
        if (mission is null)
            return Results.NotFound();

        // Check the business rules
        if (mission.Status != "Draft")
            return Results.BadRequest("Only a draft mission can be published");
        if (mission.Budget <= 0)
            return Results.BadRequest("Budget must be greater than 0");

        // Change the status and keep a trace of it
        mission.Status = "Open";
        File.AppendAllText("missions.log", $"{DateTime.Now};{mission.Id};{mission.Status}{Environment.NewLine}");

        // Notify the client on the channel they asked for
        if (request.Channel == "email")
        {
            var email = new EmailNotifier();
            email.Send(request.ClientEmail, $"Mission {mission.Id} is now open");
        }
        else if (request.Channel == "sms")
        {
            var sms = new SmsNotifier();
            sms.Send(request.ClientEmail, $"Mission {mission.Id} is now open");
        }

        // Build the HTTP answer
        return Results.Ok(new
        {
            mission.Id,
            mission.TitleEn,
            mission.Budget,
            status = mission.Status,
            publishedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        });
    }
}
