using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.Shared;

/// <summary>The startup check of <c>Accounts</c>' sign-up settings (R23, R24, D53).</summary>
public class StudentSignUpOptionsTests
{
    [Fact]
    public void Given_OneDomainAndTheDefaults_When_Validating_Then_IsValidAndGivesD53sPolicy()
    {
        var options = new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"] };

        var valid = options.IsValid();

        valid.Should().BeTrue();
        options.ToPolicy().Should().Be(VerificationPolicy.Default);
    }

    public static TheoryData<StudentSignUpOptions> Unusable => new()
    {
        new StudentSignUpOptions(),
        new StudentSignUpOptions { StudentEmailDomains = [" "] },
        new StudentSignUpOptions { StudentEmailDomains = ["@info.uaic.ro"] },
        new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"], Verification = new() { CodeLifetime = TimeSpan.Zero } },
        new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"], Verification = new() { ResendAfter = TimeSpan.Zero } },
        new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"], Verification = new() { MaxAttempts = 0 } },
        new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"], Verification = new() { MaxAttempts = 11 } },
    };

    [Theory]
    [MemberData(nameof(Unusable))]
    public void Given_UnusableSettings_When_Validating_Then_IsInvalid(StudentSignUpOptions options)
    {
        var valid = options.IsValid();

        valid.Should().BeFalse();
    }
}
