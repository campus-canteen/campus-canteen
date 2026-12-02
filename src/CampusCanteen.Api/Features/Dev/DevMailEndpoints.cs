using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Dev;

/// <summary>
/// <c>GET /api/v1/dev/mail/latest-code?to=</c> (D53): the last sign-up code written to the pickup folder for an address,
/// so Newman and the end-to-end tests can sign a student up. Program.cs maps it only in Development with email going to
/// the pickup folder; no other environment has it. No handler: it reads a development folder, not the canteen's data.
/// </summary>
public static class DevMailEndpoints
{
    public const string Name = "GetLatestDevCode";

    public static Error ToRequired => Error.Validation("Dev.ToRequired", "Name the address: ?to=<email>.");

    public static Error NoMail => Error.NotFound("Dev.NoMail", "No code was sent to this address.");

    public static IEndpointRouteBuilder MapDevMailEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/dev/mail").WithTags("Development")
            .MapGet("/latest-code", Handle).WithName(Name).AllowAnonymous();
        return app;
    }

    private static Results<Ok<LatestCode>, ProblemHttpResult> Handle(string? to, PickupFolderMailbox mailbox)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            return ToRequired.ToProblem();
        }

        return mailbox.LatestCodeFor(to) is { } latest ? TypedResults.Ok(latest) : NoMail.ToProblem();
    }
}
