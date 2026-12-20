namespace CampusCanteen.Api.Features.Auth.SignOut;

/// <summary>The session in the request's cookie; <c>null</c> when nobody is signed in.</summary>
public sealed record SignOutCommand(Guid? SessionId);
