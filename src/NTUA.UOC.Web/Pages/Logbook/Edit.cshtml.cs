using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Logbook;

public sealed class EditModel(IUocManagementService management, ILogger<EditModel> logger) : PageModel
{
    [BindProperty] public LogbookEdit Editor { get; set; } = new();
    public IReadOnlyList<string> Utilities => LogbookUtilities.All;
    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (id is null) return Page();
        var entry = await management.GetLogbookEntryAsync(id.Value, cancellationToken);
        if (entry is null) return NotFound();
        Editor = entry;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ValidateEditor();
        if (!ModelState.IsValid) return Page();

        try
        {
            var id = await management.SaveLogbookEntryAsync(Editor, User.Identity?.Name ?? "development", cancellationToken);
            return RedirectToPage("/Logbook/Index", new { saved = true, id });
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning(exception, "Logbook database enhancement is unavailable.");
            StatusMessage = exception.Message;
            return Page();
        }
    }

    private void ValidateEditor()
    {
        if (string.IsNullOrWhiteSpace(Editor.Entry)) ModelState.AddModelError("Editor.Entry", "Logbook entry is required.");
        if (!LogbookUtilities.All.Contains(Editor.Utility)) ModelState.AddModelError("Editor.Utility", "Select a valid utility.");
        if (!Editor.EventDate.HasValue) ModelState.AddModelError("Editor.EventDate", "Event date is required.");
        if (!Editor.EventTime.HasValue) ModelState.AddModelError("Editor.EventTime", "Event time is required.");
        if (!Editor.RepairNotificationRequired && !string.IsNullOrWhiteSpace(Editor.RepairNotificationNumber))
            ModelState.AddModelError("Editor.RepairNotificationNumber", "Select 'A repair notification is required' before entering a notification number.");
        if (Editor.RepairNotificationCreatedDate.HasValue && string.IsNullOrWhiteSpace(Editor.RepairNotificationNumber))
            ModelState.AddModelError("Editor.RepairNotificationCreatedDate", "Enter the repair notification number before its created date.");
    }
}
