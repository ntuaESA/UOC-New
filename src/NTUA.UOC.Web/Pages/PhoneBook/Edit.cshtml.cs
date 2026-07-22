using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.PhoneBook;

public sealed class EditModel(IUocManagementService management, ILogger<EditModel> logger) : PageModel
{
    [BindProperty] public EmployeeEdit Editor { get; set; } = new();
    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (id is > 0)
        {
            Editor = await management.GetEmployeeAsync(id.Value, cancellationToken) ?? new EmployeeEdit();
            if (Editor.EmployeeId == 0) return RedirectToPage("/PhoneBook/Index");
        }
        if (Request.Query.ContainsKey("saved")) StatusMessage = "Employee saved.";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Editor.EmployeeId <= 0 || string.IsNullOrWhiteSpace(Editor.FirstName) || string.IsNullOrWhiteSpace(Editor.LastName))
        {
            ModelState.AddModelError(string.Empty, "Employee ID, first name, and last name are required.");
            return Page();
        }
        try
        {
            await management.SaveEmployeeAsync(Editor, User.Identity?.Name ?? "development", cancellationToken);
            return RedirectToPage(new { id = Editor.EmployeeId, saved = true });
        }
        catch(Exception exception)
        {
            logger.LogWarning(exception, "Employee could not be saved.");
            ModelState.AddModelError(string.Empty, "The employee could not be saved. Verify that the employee ID and radio number are valid.");
            return Page();
        }
    }
}
