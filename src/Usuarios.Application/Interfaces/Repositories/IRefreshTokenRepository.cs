public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token);

    Task<RefreshToken?> GetByHashForUpdateAsync(
        string tokenHash);

    Task RevokeFamilyAsync(
        Guid familyId,
        DateTime revokedAt);

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<Task<TResult>> operation);
}