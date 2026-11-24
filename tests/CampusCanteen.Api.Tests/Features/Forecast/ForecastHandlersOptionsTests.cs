using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Forecast;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Forecast;

public sealed class ForecastHandlersOptionsTests
{
    [Theory]
    [InlineData("Ai:WindowSize", "1")]
    [InlineData("Ai:SeriesLength", "10")]
    [InlineData("Ai:Rank", "0")]
    [InlineData("Ai:Rank", "11")]
    [InlineData("Ai:HistoryWorkingDays", "20")]
    public void Given_InvalidSsaSettings_When_ReadingOptions_Then_ThrowsValidationError(string key, string value)
    {
        using var provider = CreateProvider(new KeyValuePair<string, string?>(key, value));

        var readOptions = () => provider.GetRequiredService<IOptions<AiOptions>>().Value;

        readOptions.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Given_ValidSsaSettings_When_ResolvingMlNetForecaster_Then_UsesTheConfiguredVariant()
    {
        using var provider = CreateProvider(
            new KeyValuePair<string, string?>("Ai:Provider", "MlNet"),
            new KeyValuePair<string, string?>("Ai:WindowSize", "7"),
            new KeyValuePair<string, string?>("Ai:SeriesLength", "28"),
            new KeyValuePair<string, string?>("Ai:Rank", "3"));

        provider.GetRequiredService<IDemandForecaster>().Name.Should().Be("ssa-w7-s28-r3");
    }

    private static ServiceProvider CreateProvider(params KeyValuePair<string, string?>[] settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddForecastHandlers();
        return services.BuildServiceProvider();
    }
}
