namespace SmartFault.Web.Models.ViewModels.Shared;

// Breadcrumb kaydı. Url null ise mevcut sayfa link olmadan gösterilir.
public record Crumb(string Text, string? Url = null);
