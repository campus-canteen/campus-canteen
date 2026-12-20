using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <summary>
/// Changes a dish (R12, R21, R22). The unique-name check runs before the dish changes, so a rejected rename changes nothing.
/// An omitted description or allergen list keeps the dish's current one. The audit log (R45) gets what changed: its details
/// (with the old and new price when the price changed) and its state (deactivated or reactivated), nothing for no change.
/// </summary>
public sealed class UpdateMenuItemHandler(IMenuItemRepository menuItems, AuditTrail audit, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateMenuItemCommand, UpdateMenuItemResponse>
{
    public async Task<Result<UpdateMenuItemResponse>> HandleAsync(UpdateMenuItemCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var item = await menuItems.GetByIdAsync(command.Id, cancellationToken);
        if (item.IsFailure)
        {
            return item.Error;
        }

        var price = Price.Create(command.Price);
        if (price.IsFailure)
        {
            return price.Error;
        }

        var before = DishState.Of(item.Value);
        Result<Allergens> allergens = command.Allergens is null ? item.Value.Allergens : AllergenList.Parse(command.Allergens);
        if (allergens.IsFailure)
        {
            return allergens.Error;
        }

        var name = command.Name ?? string.Empty;
        if (await menuItems.ExistsWithNameAsync(name, command.Id, cancellationToken))
        {
            return MenuItemErrors.DuplicateName;
        }

        var updated = item.Value.Update(name, command.Category, price.Value, command.Description ?? item.Value.Description, allergens.Value);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        item.Value.SetActive(command.IsActive);
        return await SaveAsync(item.Value, before, command.ByAccountId, cancellationToken);
    }

    private async Task<Result<UpdateMenuItemResponse>> SaveAsync(MenuItem item, DishState before, Guid byAccountId, CancellationToken cancellationToken)
    {
        var stored = await menuItems.UpdateAsync(item, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        foreach (var change in Changes(byAccountId, before, item))
        {
            await audit.RecordAsync(change, cancellationToken);
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? UpdateMenuItemResponse.From(stored.Value) : saved.Error;
    }

    /// <summary>The audit entries of one update: its details, then its state, each only when it changed.</summary>
    private static IEnumerable<NewAuditEntry> Changes(Guid byAccountId, DishState before, MenuItem after)
    {
        var now = DishState.Of(after);
        if (now with { IsActive = before.IsActive } != before)
        {
            var repriced = now.Price != before.Price;
            yield return new NewAuditEntry(byAccountId, AuditAction.DishChanged, after.Id)
            {
                TargetLabel = after.Name,
                Amount = repriced ? now.Price : null,
                PreviousAmount = repriced ? before.Price : null,
            };
        }

        if (now.IsActive != before.IsActive)
        {
            var action = now.IsActive ? AuditAction.DishReactivated : AuditAction.DishDeactivated;
            yield return new NewAuditEntry(byAccountId, action, after.Id) { TargetLabel = after.Name };
        }
    }

    /// <summary>What an update can change, read before and after it.</summary>
    private sealed record DishState(string Name, string Category, decimal Price, string Description, Allergens Allergens, bool IsActive)
    {
        public static DishState Of(MenuItem item) =>
            new(item.Name, item.Category, item.Price.Amount, item.Description, item.Allergens, item.IsActive);
    }
}
