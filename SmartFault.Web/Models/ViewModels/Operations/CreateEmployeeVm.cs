using System.ComponentModel.DataAnnotations;
using SmartFault.Web.Helpers;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Teams/Create formunda opsiyonel login hesabı bilgisi almak için.
public class CreateEmployeeVm
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(InputLimits.Name, ErrorMessage = "Ad çok uzun.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Ekip zorunludur.")]
    [StringLength(InputLimits.TeamName, ErrorMessage = "Ekip adı çok uzun.")]
    public string Team { get; set; } = "";

    [StringLength(InputLimits.RoleTitle, ErrorMessage = "Unvan çok uzun.")]
    public string RoleTitle { get; set; } = "";

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(InputLimits.Phone, ErrorMessage = "Telefon numarası çok uzun.")]
    public string Phone { get; set; } = "";

    // Telefon için ülke kodu. Form henüz göndermezse +90 varsayılır.
    public string? CountryCode { get; set; } = PhoneNumber.DefaultDialCode;

    // Opsiyonel: doldurulursa aynı anda giriş yapabilecek bir AppUser da oluşturulur.
    [EmailAddress(ErrorMessage = "Lütfen geçerli bir e-posta adresi girin.")]
    [StringLength(InputLimits.Email, ErrorMessage = "E-posta adresi çok uzun.")]
    public string? Email { get; set; }
}
