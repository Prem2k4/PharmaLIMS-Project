using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Versioned product specifications and acceptance limits.</summary>
public interface ISpecificationService
{
    Task<IReadOnlyList<Specification>> GetAllAsync();
    Task<Specification?> GetActiveAsync(int productId);
    Task<Specification?> GetByIdAsync(int id);
    Task<IReadOnlyList<Specification>> GetHistoryAsync(int productId);
    Task<IReadOnlyList<SpecificationLimit>> GetLimitsAsync(int specificationId);

    /// <summary>Creates a new Draft version (v+1) copied from the active version.</summary>
    Task<Specification> CreateDraftVersionAsync(int productId, string changeReason);

    /// <summary>Replaces the limit set of a Draft specification.</summary>
    Task UpdateDraftLimitsAsync(int specificationId, IEnumerable<SpecificationLimit> limits);

    /// <summary>Activates a draft: supersedes the current active version. Requires a reason.</summary>
    Task ActivateAsync(int specificationId, string reason, User approvedBy);

    /// <summary>Computes Pass/Fail/Oos for a result against a limit.</summary>
    ResultOutcome Evaluate(SpecificationLimit? limit, TestMaster test, decimal? numeric, string? text, bool? passFail);
}
