using CampusCanteen.Api.Common.Payments;

namespace CampusCanteen.Api.Tests.Common.Payments;

/// <summary>The payment settings' check at startup (D67): a live key never starts the API, and no message repeats a key.</summary>
[Trait("Decision", "D67")]
public sealed class PaymentOptionsTests
{
    private const string Wallet = "http://localhost:4200/wallet";

    [Fact]
    public void Given_TheDefaults_When_Checking_Then_PaymentsAreOffWithNoProblem()
    {
        var options = new PaymentOptions();

        options.Mode.Should().Be(PaymentMode.Off);
        options.Problems().Should().BeEmpty();
    }

    [Theory]
    [InlineData("sk_test_abc")]
    [InlineData(" rk_test_abc ")]
    public void Given_ATestKeyAndAWebhookSecret_When_Checking_Then_HasNoProblem(string key)
    {
        var options = new PaymentOptions { Mode = PaymentMode.Test, SecretKey = key, PublishableKey = "pk_test_abc", WebhookSecret = "whsec_abc", ReturnUrl = Wallet };

        options.Problems().Should().BeEmpty();
    }

    [Theory]
    [InlineData(PaymentMode.Off, "sk_live_abc")]
    [InlineData(PaymentMode.Fake, "rk_live_abc")]
    [InlineData(PaymentMode.Test, " SK_LIVE_abc")]
    public void Given_ALiveKey_When_CheckingInAnyMode_Then_IsRefusedWithoutRepeatingIt(PaymentMode mode, string key)
    {
        var options = new PaymentOptions { Mode = mode, SecretKey = key, PublishableKey = "pk_test_abc", WebhookSecret = "whsec_abc", ReturnUrl = Wallet };

        options.Problems().Should().ContainSingle().Which.Should().Contain("is a live key").And.NotContain("abc");
    }

    [Fact]
    public void Given_TestModeWithNothingElse_When_Checking_Then_NamesEveryMissingSetting()
    {
        var options = new PaymentOptions { Mode = PaymentMode.Test, ApiBase = "", TimeoutSeconds = 0 };

        options.Problems().Select(problem => problem.Split(' ')[0]).Should().Equal(
            "Stripe:SecretKey", "Stripe:PublishableKey", "Stripe:WebhookSecret", "Stripe:ReturnUrl", "Stripe:ApiBase", "Stripe:TimeoutSeconds");
    }

    [Fact]
    public void Given_TestModeWithNoKeys_When_Checking_Then_SaysWhereEachOneGoes()
    {
        var options = new PaymentOptions { Mode = PaymentMode.Test, ReturnUrl = Wallet };

        options.Problems().Should().SatisfyRespectively(
            key => key.Should().StartWith("Stripe:SecretKey is missing").And.Contain("tools/with-secrets.sh"),
            publishable => publishable.Should().StartWith("Stripe:PublishableKey is missing").And.Contain("tools/with-secrets.sh"),
            webhook => webhook.Should().StartWith("Stripe:WebhookSecret is missing").And.Contain("user secrets"));
    }

    [Fact]
    public void Given_ThePublishableKeyAsTheSecretOne_When_Checking_Then_SaysItIsNot()
    {
        var options = new PaymentOptions { Mode = PaymentMode.Test, SecretKey = "pk_test_abc", PublishableKey = "pk_test_abc", WebhookSecret = "whsec_abc", ReturnUrl = Wallet };

        options.Problems().Should().ContainSingle().Which.Should().StartWith("Stripe:SecretKey is not a secret test key").And.NotContain("abc");
    }

    [Fact]
    public void Given_TheSecretKeyAsThePublishableOne_When_Checking_Then_IsRefusedWithoutRepeatingIt()
    {
        var options = new PaymentOptions
        {
            Mode = PaymentMode.Test,
            SecretKey = "sk_test_abc",
            PublishableKey = "sk_test_abc",
            WebhookSecret = "whsec_abc",
            ReturnUrl = Wallet,
        };

        // It would reach every browser.
        options.Problems().Should().ContainSingle().Which.Should().StartWith("Stripe:PublishableKey").And.NotContain("abc");
    }

    [Theory]
    [InlineData(PaymentMode.Off)]
    [InlineData(PaymentMode.Test)]
    public void Given_ALivePublishableKey_When_CheckingInAnyMode_Then_IsRefusedWithoutRepeatingIt(PaymentMode mode)
    {
        var options = new PaymentOptions
        {
            Mode = mode,
            SecretKey = "sk_test_abc",
            PublishableKey = "pk_live_abc",
            WebhookSecret = "whsec_abc",
            ReturnUrl = Wallet,
        };

        options.Problems().Should().ContainSingle().Which.Should().Contain("is a live key").And.NotContain("abc");
    }

    [Theory]
    [InlineData("")]
    [InlineData("/wallet")]
    [InlineData("ftp://localhost/wallet")]
    public void Given_AReturnAddressThatIsNoWebPage_When_Checking_Then_SaysSo(string returnUrl)
    {
        var options = new PaymentOptions
        {
            Mode = PaymentMode.Test,
            SecretKey = "sk_test_abc",
            PublishableKey = "pk_test_abc",
            WebhookSecret = "whsec_abc",
            ReturnUrl = returnUrl,
        };

        options.Problems().Should().ContainSingle().Which.Should().StartWith("Stripe:ReturnUrl");
    }

    [Fact]
    public void Given_AModeThatDoesNotExist_When_Checking_Then_SaysSo()
    {
        var options = new PaymentOptions { Mode = (PaymentMode)9 };

        options.Problems().Should().Equal("Stripe:Mode must be Off, Fake or Test.");
    }
}
