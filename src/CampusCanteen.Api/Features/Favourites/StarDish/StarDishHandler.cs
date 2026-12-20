using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.Favourites.StarDish;

/// <summary>
/// R43: the signed-in student stars a dish that exists, offered now or not. A dish already starred changes nothing. A
/// lost race on the unique index (two stars at once) is retried once and then finds the star.
/// </summary>
public sealed class StarDishHandler(
    IFavouriteDishRepository favourites,
    IMenuItemRepository menuItems,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<StarDishCommand>
{
    public async Task<Result> HandleAsync(StarDishCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = FavouriteDish.CanStar(command.StudentId, command.MenuItemId);
        if (valid.IsFailure)
        {
            return valid;
        }

        var result = await TryStarAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryStarAsync(command, cancellationToken);
    }

    private async Task<Result> TryStarAsync(StarDishCommand command, CancellationToken cancellationToken)
    {
        var dish = await menuItems.GetByIdAsync(command.MenuItemId, cancellationToken);
        if (dish.IsFailure)
        {
            return dish.Error;
        }

        if (await favourites.ExistsAsync(command.StudentId, command.MenuItemId, cancellationToken))
        {
            return Result.Success();
        }

        // CanStar accepted these same values, so Star cannot fail.
        var favourite = FavouriteDish.Star(command.StudentId, command.MenuItemId, clock.UtcNow).Value;
        await favourites.AddAsync(favourite, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
