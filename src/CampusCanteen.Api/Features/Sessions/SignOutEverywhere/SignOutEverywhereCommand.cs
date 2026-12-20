namespace CampusCanteen.Api.Features.Sessions.SignOutEverywhere;

/// <summary>The signed-in account, never a value in the request (D42).</summary>
public sealed record SignOutEverywhereCommand(Guid AccountId);
