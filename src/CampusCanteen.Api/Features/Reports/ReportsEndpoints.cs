using CampusCanteen.Api.Features.Reports.GetDailyReport;

namespace CampusCanteen.Api.Features.Reports;

public static class ReportsEndpoints
{
    /// <summary>Route group for the manager's reports (under the API version group). Each slice maps its own route.</summary>
    public static IEndpointRouteBuilder MapReportsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reports").WithTags("Reports");

        GetDailyReportEndpoint.Map(group);

        return app;
    }
}
