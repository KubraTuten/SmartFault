namespace SmartFault.Web.Models.ViewModels.Shared;

public record TimelineVm(string[] Steps, int CurrentIndex, string? Subtitle = null);
