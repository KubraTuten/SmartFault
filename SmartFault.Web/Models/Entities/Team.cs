namespace SmartFault.Web.Models;

// Employee.TeamId ile kalıcı ekip bilgisi; WorkOrder.Team/Fault.AssignedTeam ise anlık ad kaydı.
public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}