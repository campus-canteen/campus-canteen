using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;
using CampusCanteen.Api.Features.Forecast.GetForecastBacktest;
using CampusCanteen.Api.Features.Forecast.GetForecastLog;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Forecast;

public static class ForecastHandlers
{
    /// <summary>
    /// The forecast's handler and its parts (README §8.3): the forecaster <c>Ai:Provider</c> picks, the baseline it
    /// falls back to, the candidates the backtest compares (D73), the working-day calendar from <c>Canteen:Holidays</c>, and this machine for the log (D37).
    /// </summary>
    public static IServiceCollection AddForecastHandlers(this IServiceCollection services)
    {
        services.AddOptions<AiOptions>()
            .BindConfiguration(AiOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.SeriesLength > options.WindowSize,
                $"{AiOptions.SectionName}:{nameof(AiOptions.SeriesLength)} must be greater than {nameof(AiOptions.WindowSize)}.")
            .Validate(
                options => options.Rank is null || options.Rank < options.WindowSize,
                $"{AiOptions.SectionName}:{nameof(AiOptions.Rank)} must be null or from 1 to {nameof(AiOptions.WindowSize)} - 1.")
            .Validate(
                options => options.HistoryWorkingDays >= (2L * options.WindowSize) + 1,
                $"{AiOptions.SectionName}:{nameof(AiOptions.HistoryWorkingDays)} must be at least twice {nameof(AiOptions.WindowSize)} plus one.")
            .ValidateOnStart();

        services.AddSingleton<SeasonalNaiveForecaster>();
        services.AddSingleton<IDemandForecaster>(provider =>
        {
            var aiOptions = provider.GetRequiredService<IOptions<AiOptions>>().Value;
            return aiOptions.Provider switch
            {
                AiProvider.Fake => new FakeDemandForecaster(),
                AiProvider.MlNet => new SsaDemandForecaster(new SsaOptions(
                    aiOptions.WindowSize,
                    aiOptions.SeriesLength,
                    aiOptions.Rank)),
                _ => provider.GetRequiredService<SeasonalNaiveForecaster>(),
            };
        });
        services.AddSingleton(provider =>
        {
            var aiOptions = provider.GetRequiredService<IOptions<AiOptions>>().Value;
            return new BacktestCandidates(
            [
                new SsaDemandForecaster(new SsaOptions(aiOptions.WindowSize, aiOptions.SeriesLength, aiOptions.Rank)),
                new SeasonalMedianForecaster(),
            ]);
        });
        services.AddSingleton(provider => new WorkingDayCalendar(provider.GetRequiredService<IOptions<CanteenOptions>>().Value.Holidays));
        services.AddSingleton(provider => HostInfo.Capture(provider.GetRequiredService<IOptions<AiOptions>>().Value.HostLabel));

        services.AddScoped<IQueryHandler<GetDemandForecastQuery, GetDemandForecastResponse>, GetDemandForecastHandler>();
        services.AddScoped<IQueryHandler<GetForecastAccuracyQuery, GetForecastAccuracyResponse>, GetForecastAccuracyHandler>();
        services.AddScoped<IQueryHandler<GetForecastBacktestQuery, GetForecastBacktestResponse>, GetForecastBacktestHandler>();
        services.AddScoped<IQueryHandler<GetForecastLogQuery, GetForecastLogResponse>, GetForecastLogHandler>();
        return services;
    }
}
