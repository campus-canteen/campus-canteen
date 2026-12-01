using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <summary>
/// Changes a dish (R12, R21, R22). The unique-name check runs before the dish changes, so a rejected rename changes nothing.
/// An omitted description or allergen list keeps the dish's current one.
/// </summary>
public sealed class UpdateMenuItemHandler(IMenuItemRepository menuItems, IUnitOfWork unitOfWork)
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
        return await SaveAsync(item.Value, cancellationToken);
    }

    private async Task<Result<UpdateMenuItemResponse>> SaveAsync(MenuItem item, CancellationToken cancellationToken)
    {
        var stored = await menuItems.UpdateAsync(item, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? UpdateMenuItemResponse.From(stored.Value) : saved.Error;
    }
}
