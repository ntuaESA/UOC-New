using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.PhoneBook;

public sealed class DepartmentsModel(IUocManagementService management) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? EditId { get; set; }
    [BindProperty] public DepartmentEdit Editor { get; set; } = new();
    public IReadOnlyList<DepartmentItem> Items { get; private set; } = [];
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Editor.DivisionCode) || string.IsNullOrWhiteSpace(Editor.DivisionName) || string.IsNullOrWhiteSpace(Editor.DistrictCode))
        { ModelState.AddModelError(string.Empty, "Code, name, and district are required."); await LoadAsync(cancellationToken); return Page(); }
        await management.SaveDepartmentAsync(Editor, cancellationToken);
        return RedirectToPage();
    }
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Items = await management.GetDepartmentsAsync(cancellationToken); Districts = await management.GetPhoneDistrictsAsync(cancellationToken);
        if (EditId is > 0) { var item=Items.SingleOrDefault(x=>x.DivisionId==EditId); if(item is not null) Editor=new DepartmentEdit{DivisionId=item.DivisionId,DivisionCode=item.DivisionCode,DivisionName=item.DivisionName,DistrictCode=item.DistrictCode}; }
    }
}
