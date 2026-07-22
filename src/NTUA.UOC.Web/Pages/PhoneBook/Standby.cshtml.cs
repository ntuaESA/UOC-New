using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.PhoneBook;

public sealed class StandbyModel(IUocManagementService management) : PageModel
{
    [BindProperty(SupportsGet=true)] public DateTime From { get; set; }=DateTime.Today.AddDays(-30);
    [BindProperty(SupportsGet=true)] public DateTime To { get; set; }=DateTime.Today.AddDays(60);
    [BindProperty] public StandbyEdit Editor { get; set; }=new();
    public IReadOnlyList<StandbyItem> Items { get; private set; }=[];
    public async Task OnGetAsync(CancellationToken cancellationToken)=>Items=await management.GetStandbyAsync(From,To,cancellationToken);
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if(Editor.EndDate<Editor.StartDate){ModelState.AddModelError(string.Empty,"End date must be on or after start date.");Items=await management.GetStandbyAsync(From,To,cancellationToken);return Page();}
        await management.AddStandbyAsync(Editor,User.Identity?.Name??"development",cancellationToken);return RedirectToPage();
    }
}
