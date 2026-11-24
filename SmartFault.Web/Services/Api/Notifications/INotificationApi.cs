namespace SmartFault.Web.Services.Api;

// Bildirim okuma uçları; yazma hâlâ Web'in kendi INotificationService'inde.
public interface INotificationApi
{
    // En yeniden eskiye, en fazla limit kadar + gerçek okunmamış sayısı; null = API'ye ulaşılamadı.
    Task<NotificationsApiModel?> GetAllAsync(string token, int limit, CancellationToken ct = default);

    // Bir bildirimi okundu işaretler ve hedef URL'ini döner (yönlendirme Web'de yapılır).
    Task<NotificationOpenResult> OpenAsync(string token, int id, CancellationToken ct = default);
}
