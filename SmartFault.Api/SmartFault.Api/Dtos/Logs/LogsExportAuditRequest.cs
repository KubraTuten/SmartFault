namespace SmartFault.Api.Dtos;

// CSV export'ların kendi denetim kaydı; yalnızca Logs tablosuna bir satır yazar.
public class LogsExportAuditRequest
{
    public int RowCount { get; set; }
}
