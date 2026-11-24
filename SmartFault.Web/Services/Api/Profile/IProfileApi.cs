namespace SmartFault.Web.Services.Api;

// Paylaşımlı hesap profili (Operations+Customer). Field kendi IFieldApi profilini kullanır.
public interface IProfileApi
{
    Task<MyProfileResult> GetAsync(string token, CancellationToken ct = default);

    Task<ProfileWriteResult> EditAsync(string token, EditProfileRequest request, CancellationToken ct = default);
}
