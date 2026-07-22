namespace NTUA.UOC.Application.PhoneBook;

public sealed record EmployeeDirectoryItem(
    int EmployeeId,
    string FirstName,
    string LastName,
    int? RadioCallNumber,
    string? PrimaryPhone,
    string? SecondaryPhone,
    string? OtherPhone,
    bool EmploymentStatus,
    string? District,
    string? Department,
    string? Title);

