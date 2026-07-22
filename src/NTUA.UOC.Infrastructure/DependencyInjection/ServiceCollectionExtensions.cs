using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Application.Outages;
using NTUA.UOC.Application.PhoneBook;
using NTUA.UOC.Infrastructure.Data;
using NTUA.UOC.Infrastructure.Operations;
using NTUA.UOC.Infrastructure.Options;
using NTUA.UOC.Infrastructure.Outages;
using NTUA.UOC.Infrastructure.PhoneBook;

namespace NTUA.UOC.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUocInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<UocDataOptions>(configuration.GetSection(UocDataOptions.SectionName));
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<UocDataOptions>>().Value;
            var uocConnectionString = configuration.GetConnectionString(options.UocConnectionStringName) ?? string.Empty;
            var outageConnectionString = configuration.GetConnectionString(options.MomentaryOutageConnectionStringName) ?? string.Empty;
            return new SqlConnectionFactory(uocConnectionString, outageConnectionString);
        });
        services.AddScoped<IDashboardService, SqlDashboardService>();
        services.AddScoped<IUocManagementService, SqlUocManagementService>();
        services.AddScoped<IOutageQueryService, SqlOutageQueryService>();
        services.AddScoped<IEmployeeDirectoryService, SqlEmployeeDirectoryService>();
        return services;
    }
}

