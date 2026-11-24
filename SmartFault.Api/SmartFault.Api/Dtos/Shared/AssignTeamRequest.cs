namespace SmartFault.Api.Dtos;

// Kesinti ve arıza ekip atamasının ortak girdisi — yalnızca TeamId; Web personel seçmiyor.
public class AssignTeamRequest
{
    public int TeamId { get; set; }
}
