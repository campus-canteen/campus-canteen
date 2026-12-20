using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Favourites;

namespace CampusCanteen.Api.Features.Favourites.UnstarDish;

/// <summary>
/// R43: the signed-in student unstars a dish. A dish not starred, or no longer stored, is no error: the answer is the
/// same. Two unstars at once (a double tap) both read the star and the second delete finds no row, a
/// <c>Concurrency.Conflict</c>: retried once, it then finds nothing to remove.
/// </summary>
public sealed class UnstarDishHandler(IFavouriteDishRepository favourites, IUnitOfWork unitOfWork) : ICommandHandler<UnstarDishCommand>
{
    public async Task<Result> HandleAsync(UnstarDishCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = FavouriteDish.CanStar(command.StudentId, command.MenuItemId);
        if (valid.IsFailure)
        {
            return valid;
        }

        var result = await TryUnstarAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryUnstarAsync(command, cancellationToken);
    }

    private async Task<Result> TryUnstarAsync(UnstarDishCommand command, CancellationToken cancellationToken)
    {
        await favourites.RemoveAsync(command.StudentId, command.MenuItemId, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
