using NTUA.UOC.Application.Common;

namespace NTUA.UOC.Application.PhoneBook;

public interface IEmployeeDirectoryService
{
    Task<PagedResult<EmployeeDirectoryItem>> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

