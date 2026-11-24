namespace SmartFault.Api.Services;

// Personelin iş yükü ve durumunu hesaplayan tek kaynak — WorkOrder ile aynı
// SaveChanges işleminde olmak zorunda.
public interface IEmployeeWorkloadService
{
    // Aktif/tamamlanan iş emirlerini hesaplar ve durumu günceller (elle Offline korunur).
    // SaveChangesAsync çağırmaz; açık iş emri sayısını döner.
    Task<int> RecalculateAsync(int? employeeId, CancellationToken ct = default);
}
