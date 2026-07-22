namespace NTUA.UOC.Infrastructure.Options;

public sealed class UocDataOptions
{
    public const string SectionName = "UocData";

    public string ConnectionStringName { get; init; } = "UocDatabase";
}

