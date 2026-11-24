namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki Field'ın kendi kontrol paneli (Home) uçlarına erişim.
public interface IFieldApi
{
    Task<FieldDashboardResult> GetDashboardAsync(string token, CancellationToken ct = default);

    Task<FieldToggleResult> ToggleAvailabilityAsync(string token, CancellationToken ct = default);

    Task<FieldMapResult> GetMapAsync(string token, CancellationToken ct = default);

    // Field'ın kendi Employee profili — Operations/Customer'ın paylaştığı
    // IProfileApi'den ayrı, çünkü Employee'yi düzenliyor.
    Task<FieldProfileResult> GetProfileAsync(string token, CancellationToken ct = default);

    Task<FieldProfileWriteResult> EditProfileAsync(string token, EditFieldProfileRequest request, CancellationToken ct = default);
}
