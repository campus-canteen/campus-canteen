using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <summary>
/// Creates a dish (R12: name and price in the domain, unique name here; R21, R22: description and allergens in the domain).
/// The audit log keeps its name and price (R45).
/// </summary>
public sealed class CreateMenuItemHandler(IMenuItemRepository menuItems, AuditTrail audit, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateMenuItemCommand, CreateMenuItemResponse>
{
    public async Task<Result<CreateMenuItemResponse>> HandleAsync(CreateMenuItemCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var price = Price.Create(command.Price);
        if (price.IsFailure)
        {
            return price.Error;
        }

        var allergens = AllergenList.Parse(command.Allergens);
        if (allergens.IsFailure)
        {
            return allergens.Error;
        }

        var item = MenuItem.Create(command.Name ?? string.Empty, command.Category, price.Value, description: command.Description, allergens: allergens.Value);
        if (item.IsFailure)
        {
            return item.Error;
        }

        if (await menuItems.ExistsWithNameAsync(item.Value.Name, excludingId: null, cancellationToken))
        {
            return MenuItemErrors.DuplicateName;
        }

        var added = await menuItems.AddAsync(item.Value, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.DishCreated, added.Value.Id)
            {
                TargetLabel = added.Value.Name,
                Amount = added.Value.Price.Amount,
            },
            cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? CreateMenuItemResponse.From(added.Value) : saved.Error;
    }
}
