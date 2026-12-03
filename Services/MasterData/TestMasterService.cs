using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class TestMasterService : ITestMasterService
{
    private readonly IUnitOfWork _uow;

    public TestMasterService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<TestMaster>> GetAllAsync(bool activeOnly = false, string? search = null)
    {
        var q = _uow.TestMasters.Query().AsNoTracking();
        if (activeOnly) q = q.Where(t => t.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(t => t.Code.Contains(search) || t.Name.Contains(search));
        return await q.OrderBy(t => t.Code).ToListAsync();
    }

    public Task<TestMaster?> GetByIdAsync(int id)
        => _uow.TestMasters.Query().FirstOrDefaultAsync(t => t.Id == id);

    public async Task<TestMaster> CreateAsync(TestMaster test)
    {
        if (await _uow.TestMasters.AnyAsync(t => t.Code == test.Code))
            throw new LimsException($"Test code '{test.Code}' already exists.");
        await _uow.TestMasters.AddAsync(test);
        await _uow.SaveChangesAsync();
        return test;
    }

    public async Task UpdateAsync(TestMaster test)
    {
        _uow.TestMasters.Update(test);
        await _uow.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int id, bool isActive)
    {
        var test = await _uow.TestMasters.GetByIdAsync(id)
            ?? throw new LimsException("Test master not found.");
        test.IsActive = isActive;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var test = await _uow.TestMasters.GetByIdAsync(id)
            ?? throw new LimsException("Test master not found.");
        if (await _uow.SpecificationLimits.AnyAsync(l => l.TestMasterId == id) ||
            await _uow.SampleTests.AnyAsync(t => t.TestMasterId == id))
            throw new LimsException("Cannot delete a test that is referenced by specifications or samples. Deactivate it instead.");
        _uow.TestMasters.Remove(test);
        await _uow.SaveChangesAsync();
    }
}
