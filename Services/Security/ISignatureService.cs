using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Electronic signatures (21 CFR Part 11) — password re-entry proofs.</summary>
public interface ISignatureService
{
    /// <summary>Verifies the user's password without throwing.</summary>
    Task<bool> VerifyPasswordAsync(int userId, string password);

    /// <summary>
    /// Verifies the password and records an ElectronicSignature.
    /// Throws LimsException when the password is wrong.
    /// </summary>
    Task<ElectronicSignature> SignAsync(int userId, string password, string meaning,
        string entityType, int entityId, string? ip = null);
}
