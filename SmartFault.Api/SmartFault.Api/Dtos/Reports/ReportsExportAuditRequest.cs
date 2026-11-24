namespace SmartFault.Api.Dtos;

// CSV export'ların kendi denetim kaydı; yalnızca Logs tablosuna bir satır yazar.
public class ReportsExportAuditRequest
{
    public string RangeLabel { get; set; } = "";
}
