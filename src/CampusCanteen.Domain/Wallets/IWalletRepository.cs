namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// Store of the students' wallets, one per student (D66). Same contract as every repository (D13): expected failures with
/// exactly these codes, never <c>null</c> or an exception. A wallet has a <c>Version</c> token (D14): saving fails with
/// <c>Concurrency.Conflict</c> (409) when another request changed the wallet since it was read, so two requests never
/// spend the same money; two first wallets of one student, or two entries with one reference, fail the same way.
/// </summary>
public interface IWalletRepository
{
    /// <summary>The student's wallet with its whole ledger, tracked. Fails with <c>Wallet.NotFound</c> (404).</summary>
    Task<Result<Wallet>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new wallet. Fails with <c>Wallet.AlreadyExists</c> (409) when the student has one.</summary>
    Task<Result<Wallet>> AddAsync(Wallet wallet, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a wallet with new entries to be saved under its <c>Version</c>. Fails with <c>Wallet.NotFound</c> (404) when
    /// it no longer exists.
    /// </summary>
    Task<Result<Wallet>> UpdateAsync(Wallet wallet, CancellationToken cancellationToken = default);
}
