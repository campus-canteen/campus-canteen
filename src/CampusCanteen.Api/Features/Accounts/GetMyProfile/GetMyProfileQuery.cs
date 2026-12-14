namespace CampusCanteen.Api.Features.Accounts.GetMyProfile;

/// <summary><paramref name="AccountId"/> is the signed-in account, never a value in the request (D42).</summary>
public sealed record GetMyProfileQuery(Guid AccountId);
