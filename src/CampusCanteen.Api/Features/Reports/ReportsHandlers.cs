using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetPeriodReport;

namespace CampusCanteen.Api.Features.Reports;

public static class ReportsHandlers
{
    /// <summary>Registers every Reports handler by its interface. Explicit on purpose: no scanning, no mediator.</summary>
    public static IServiceCollection AddReportsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetDailyReportQuery, GetDailyReportResponse>, GetDailyReportHandler>();
        services.AddScoped<IQueryHandler<GetPeriodReportQuery, GetPeriodReportResponse>, GetPeriodReportHandler>();
        return services;
    }
}
