using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.PhoneBook;

namespace NTUA.UOC.Web.Pages.PhoneBook;

public sealed class IndexModel(IEmployeeDirectoryService directory, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    public PagedResult<EmployeeDirectoryItem>? Results { get; private set; }
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Results = await directory.SearchAsync(Search, PageNumber, Paging.DefaultPageSize, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The employee directory could not be loaded.");
            StatusMessage = "Phone-book data is unavailable. Verify the approved database configuration.";
        }
    }
}

