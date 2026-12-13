namespace CampusCanteen.Api.Features.Accounts.GetMyData;

/// <summary><paramref name="StudentId"/> is the signed-in student, never a value in the request (D42).</summary>
public sealed record GetMyDataQuery(Guid StudentId);
