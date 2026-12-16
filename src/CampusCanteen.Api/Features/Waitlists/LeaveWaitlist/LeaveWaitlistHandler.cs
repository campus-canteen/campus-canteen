using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;

/// <summary>D70: the signed-in student leaves a dish's waitlist. Not being on it is no error: the answer is the same.</summary>
public sealed class LeaveWaitlistHandler(IWaitlistRepository waitlists, IUnitOfWork unitOfWork) : ICommandHandler<LeaveWaitlistCommand>
{
    public async Task<Result> HandleAsync(LeaveWaitlistCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = WaitlistEntry.CanJoin(command.StudentId, command.MenuDate, command.MenuItemId);
        if (valid.IsFailure)
        {
            return valid;
        }

        await waitlists.RemoveAsync(command.StudentId, command.MenuDate, command.MenuItemId, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
