using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// Who may use a route (D42, README §7). Every <c>/api</c> route needs a signed-in account (the route groups in
/// <c>Program.cs</c>); a few are open with <c>AllowAnonymous()</c>, and a slice that belongs to one role adds that role's
/// policy in its <c>Map</c>. A route with no role policy is open to every signed-in role, the administrator included.
/// </summary>
public static class Policies
{
    /// <summary>Places, cancels and reads their own orders.</summary>
    public const string Student = nameof(Student);

    /// <summary>Dishes, daily menus, the forecast and the reports.</summary>
    public const string Manager = nameof(Manager);

    /// <summary>Pickups and no-shows.</summary>
    public const string CounterStaff = nameof(CounterStaff);

    public static IServiceCollection AddCanteenPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Student, policy => policy.RequireRole(nameof(AccountRole.Student)))
            .AddPolicy(Manager, policy => policy.RequireRole(nameof(AccountRole.Manager)))
            .AddPolicy(CounterStaff, policy => policy.RequireRole(nameof(AccountRole.CounterStaff)));

        return services;
    }
}
