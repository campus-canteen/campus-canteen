using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Forecast;

public static class ForecastHandlers
{
    /// <summary>
    /// The forecast's handler and its parts (README §8.3): the forecaster <c>Ai:Provider</c> picks, the baseline it
    /// falls back to, the working-day calendar from <c>Canteen:Holidays</c>, and this machine for the log (D37).
    /// </summary>
    public static IServiceCollection AddForecastHandlers(this IServiceCollection services)
    {
        services.AddOptions<AiOptions>().BindConfiguration(AiOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();

        services.AddSingleton<SeasonalNaiveForecaster>();
        services.AddSingleton<IDemandForecaster>(provider => provider.GetRequiredService<IOptions<AiOptions>>().Value.Provider switch
        {
            AiProvider.Fake => new FakeDemandForecaster(),
            AiProvider.MlNet => new SsaDemandForecaster(),
            _ => provider.GetRequiredService<SeasonalNaiveForecaster>(),
        });
        services.AddSingleton(provider => new WorkingDayCalendar(provider.GetRequiredService<IOptions<CanteenOptions>>().Value.Holidays));
        services.AddSingleton(provider => HostInfo.Capture(provider.GetRequiredService<IOptions<AiOptions>>().Value.HostLabel));

        services.AddScoped<IQueryHandler<GetDemandForecastQuery, GetDemandForecastResponse>, GetDemandForecastHandler>();
        return services;
    }
}
