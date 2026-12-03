using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class SpecificationService : ISpecificationService
{
    private readonly IUnitOfWork _uow;

    public SpecificationService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Specification>> GetAllAsync()
        => await _uow.Specifications.Query()
            .Include(s => s.Product)
            .Include(s => s.Limits).ThenInclude(l => l.TestMaster)
            .OrderBy(s => s.Product.Name).ThenByDescending(s => s.Version)
            .ToListAsync();

    public async Task<Specification?> GetActiveAsync(int productId)
        => await _uow.Specifications.Query()
            .Include(s => s.Limits).ThenInclude(l => l.TestMaster)
            .Include(s => s.Product)
            .FirstOrDefaultAsync(s => s.ProductId == productId && s.Status == SpecificationStatus.Active);

    public async Task<Specification?> GetByIdAsync(int id)
        => await _uow.Specifications.Query()
            .Include(s => s.Limits).ThenInclude(l => l.TestMaster)
            .Include(s => s.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IReadOnlyList<Specification>> GetHistoryAsync(int productId)
        => await _uow.Specifications.Query()
            .Include(s => s.Limits).ThenInclude(l => l.TestMaster)
            .Where(s => s.ProductId == productId)
            .OrderByDescending(s => s.Version)
            .ToListAsync();

    public async Task<IReadOnlyList<SpecificationLimit>> GetLimitsAsync(int specificationId)
        => await _uow.SpecificationLimits.Query()
            .Include(l => l.TestMaster)
            .Where(l => l.SpecificationId == specificationId)
            .ToListAsync();

    public async Task<Specification> CreateDraftVersionAsync(int productId, string changeReason)
    {
        if (string.IsNullOrWhiteSpace(changeReason))
            throw new LimsException("A change reason is required to create a new specification version.");

        var active = await _uow.Specifications.Query()
            .Include(s => s.Limits)
            .FirstOrDefaultAsync(s => s.ProductId == productId && s.Status == SpecificationStatus.Active);

        var maxVersion = await _uow.Specifications.Query()
            .Where(s => s.ProductId == productId)
            .MaxAsync(s => (int?)s.Version) ?? 0;

        var draft = new Specification
        {
            ProductId = productId,
            Version = maxVersion + 1,
            Status = SpecificationStatus.Draft,
            ChangeReason = changeReason
        };

        if (active is not null)
        {
            foreach (var limit in active.Limits)
            {
                draft.Limits.Add(new SpecificationLimit
                {
                    TestMasterId = limit.TestMasterId,
                    MinValue = limit.MinValue,
                    MaxValue = limit.MaxValue,
                    AcceptanceText = limit.AcceptanceText,
                    Unit = limit.Unit
                });
            }
        }

        await _uow.Specifications.AddAsync(draft);
        await _uow.SaveChangesAsync();
        return draft;
    }

    public async Task UpdateDraftLimitsAsync(int specificationId, IEnumerable<SpecificationLimit> limits)
    {
        var spec = await _uow.Specifications.Query()
            .Include(s => s.Limits)
            .FirstOrDefaultAsync(s => s.Id == specificationId)
            ?? throw new LimsException("Specification not found.");

        if (spec.Status != SpecificationStatus.Draft)
            throw new LimsException("Only Draft specifications can be edited. Approved/Active versions are immutable.");

        var limitList = limits.ToList();
        if (limitList.Count == 0)
            throw new LimsException("At least one test limit is required.");
        if (limitList.Select(l => l.TestMasterId).Distinct().Count() != limitList.Count)
            throw new LimsException("Each test may appear only once in a specification.");

        foreach (var existing in spec.Limits.ToList())
            _uow.SpecificationLimits.Remove(existing);

        foreach (var limit in limitList)
        {
            limit.SpecificationId = specificationId;
            limit.Id = 0; // ensure treated as new
        }
        await _uow.SpecificationLimits.AddRangeAsync(limitList);
        await _uow.SaveChangesAsync();
    }

    public async Task ActivateAsync(int specificationId, string reason, User approvedBy)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new LimsException("An activation reason is required.");

        var spec = await _uow.Specifications.Query()
            .FirstOrDefaultAsync(s => s.Id == specificationId)
            ?? throw new LimsException("Specification not found.");

        if (spec.Status != SpecificationStatus.Draft)
            throw new LimsException("Only Draft specifications can be activated.");

        var hasLimits = await _uow.SpecificationLimits.AnyAsync(l => l.SpecificationId == specificationId);
        if (!hasLimits)
            throw new LimsException("Cannot activate a specification without limits.");

        var currentActive = await _uow.Specifications.Query()
            .FirstOrDefaultAsync(s => s.ProductId == spec.ProductId && s.Status == SpecificationStatus.Active);

        if (currentActive is not null)
        {
            currentActive.Status = SpecificationStatus.Superseded;
        }

        spec.Status = SpecificationStatus.Active;
        spec.EffectiveDate = DateTime.UtcNow;
        spec.ApprovedAt = DateTime.UtcNow;
        spec.ChangeReason = reason;

        await _uow.SaveChangesAsync();
    }

    /// <summary>
    /// Evaluates a result against its specification limit.
    /// Numeric out-of-range → Oos; Text/PassFail mismatch → Fail; otherwise Pass.
    /// </summary>
    public ResultOutcome Evaluate(SpecificationLimit? limit, TestMaster test,
        decimal? numeric, string? text, bool? passFail)
    {
        if (limit is null)
            return ResultOutcome.Pending;

        return test.DataType switch
        {
            TestDataType.Numeric => EvaluateNumeric(limit, numeric),
            TestDataType.Text => string.IsNullOrWhiteSpace(limit.AcceptanceText) ||
                                 string.Equals(text?.Trim(), limit.AcceptanceText.Trim(), StringComparison.OrdinalIgnoreCase)
                ? ResultOutcome.Pass : ResultOutcome.Fail,
            TestDataType.PassFail => passFail == true ? ResultOutcome.Pass : ResultOutcome.Fail,
            _ => ResultOutcome.Pending
        };
    }

    private static ResultOutcome EvaluateNumeric(SpecificationLimit limit, decimal? value)
    {
        if (value is null) return ResultOutcome.Pending;
        if (limit.MinValue.HasValue && value < limit.MinValue) return ResultOutcome.Oos;
        if (limit.MaxValue.HasValue && value > limit.MaxValue) return ResultOutcome.Oos;
        return ResultOutcome.Pass;
    }
}
