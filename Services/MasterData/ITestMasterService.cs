using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Test master (STP) management.</summary>
public interface ITestMasterService
{
    Task<IReadOnlyList<TestMaster>> GetAllAsync(bool activeOnly = false, string? search = null);
    Task<TestMaster?> GetByIdAsync(int id);
    Task<TestMaster> CreateAsync(TestMaster test);
    Task UpdateAsync(TestMaster test);
    Task SetActiveAsync(int id, bool isActive);

    /// <summary>Soft-deletes the test master.</summary>
    Task DeleteAsync(int id);
}
