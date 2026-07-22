using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.PhoneBook;

public sealed class ExportModel(IUocManagementService management) : PageModel
{
    public async Task<FileContentResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var items=await management.GetEmployeeExportAsync(cancellationToken);
        static string Csv(string? value)=>$"\"{(value??string.Empty).Replace("\"","\"\"")}\"";
        var csv=new StringBuilder("EmployeeId,FirstName,LastName,RadioCallNumber,PrimaryPhone,SecondaryPhone,OtherPhone,Active,District,Department,Title\r\n");
        foreach(var x in items) csv.AppendLine($"{x.EmployeeId},{Csv(x.FirstName)},{Csv(x.LastName)},{x.RadioCallNumber},{Csv(x.PrimaryPhone)},{Csv(x.SecondaryPhone)},{Csv(x.OtherPhone)},{x.EmploymentStatus},{Csv(x.District)},{Csv(x.Department)},{Csv(x.Title)}");
        return File(Encoding.UTF8.GetBytes(csv.ToString()),"text/csv",$"UOC-PhoneBook-{DateTime.Today:yyyyMMdd}.csv");
    }
}
