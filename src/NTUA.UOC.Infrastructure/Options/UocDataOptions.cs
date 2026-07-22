namespace NTUA.UOC.Infrastructure.Options;

public sealed class UocDataOptions
{
    public const string SectionName = "UocData";

    public string UocConnectionStringName { get; init; } = "UocDatabase";

    public string MomentaryOutageConnectionStringName { get; init; } = "MomentaryOutageDatabase";
}

