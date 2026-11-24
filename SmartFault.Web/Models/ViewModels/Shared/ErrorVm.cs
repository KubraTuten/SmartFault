namespace SmartFault.Web.Models.ViewModels.Shared;

// Hata sayfalarında kullanıcıya gösterilecek bilgileri taşır.
public class ErrorVm
{
    public string ReferenceId { get; set; } = "";

    // HTTP durum kodu (404, 500, ...).
    public int StatusCode { get; set; } = 500;

    // Hata sayfasındaki geri dön butonunun hedefi.
    // Oturum açıksa role göre, değilse Login sayfasına yönlendirilir.
    public string HomeUrl { get; set; } = "/Account/Login";
    public string HomeLabel { get; set; } = "Back to Sign In";
}