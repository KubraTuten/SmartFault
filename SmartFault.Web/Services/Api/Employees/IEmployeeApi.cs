namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki personel (Employee) uç noktalarına erişim.
public interface IEmployeeApi
{
    // Bearer token parametre olarak geçirilir; null = API'ye ulaşılamadı.
    Task<PagedEmployeesApiModel?> GetAllAsync(string token, int page, CancellationToken ct = default);

    Task<List<UnlinkedEmployeeApiModel>?> GetUnlinkedAsync(string token, CancellationToken ct = default);

    Task<EmployeeWriteResult> CreateAsync(string token, CreateEmployeeRequest request, CancellationToken ct = default);

    Task<EmployeeWriteResult> EditAsync(string token, int id, EditEmployeeRequest request, CancellationToken ct = default);

    Task<EmployeeWriteResult> DeleteAsync(string token, int id, CancellationToken ct = default);
}
