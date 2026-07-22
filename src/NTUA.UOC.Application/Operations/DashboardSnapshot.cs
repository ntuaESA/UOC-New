namespace NTUA.UOC.Application.Operations;

public sealed record DashboardSnapshot(
    long RecentOutages,
    long ActiveEmployees,
    long Feeders,
    long RecentLogbookEntries);

