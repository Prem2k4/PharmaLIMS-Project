using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Security;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class SignatureService : ISignatureService
{
    private readonly IUnitOfWork _uow;

    public SignatureService(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> VerifyPasswordAsync(int userId, string password)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        return user is not null && PasswordHasher.Verify(password, user.PasswordHash);
    }

    public async Task<ElectronicSignature> SignAsync(int userId, string password, string meaning,
        string entityType, int entityId, string? ip = null)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new LimsException("User not found.");

        if (!PasswordHasher.Verify(password, user.PasswordHash))
            throw new LimsException("Password verification failed. Signature not recorded.");

        var signature = new ElectronicSignature
        {
            UserId = userId,
            Meaning = meaning,
            EntityType = entityType,
            EntityId = entityId,
            SignedAt = DateTime.UtcNow,
            IpAddress = ip
        };
        await _uow.ElectronicSignatures.AddAsync(signature);
        await _uow.SaveChangesAsync();
        return signature;
    }
}
