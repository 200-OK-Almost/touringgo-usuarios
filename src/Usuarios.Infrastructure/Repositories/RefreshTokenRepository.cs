using Microsoft.EntityFrameworkCore;
using Usuarios.Infrastructure.Data;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _context;

    public RefreshTokenRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RefreshToken token)
    {
        await _context.RefreshTokens.AddAsync(token);
    }

    public async Task<RefreshToken?> GetByHashForUpdateAsync(
        string tokenHash)
    {
        return await _context.RefreshTokens
            .FromSqlInterpolated($"""
                SELECT * FROM "RefreshTokens"
                WHERE "TokenHash" = {tokenHash}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync();
    }

    public async Task RevokeFamilyAsync(
        Guid familyId,
        DateTime revokedAt)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt =>
                rt.FamilyId == familyId &&
                rt.RevokedAt == null)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = revokedAt;
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<Task<TResult>> operation)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var result = await operation();

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}