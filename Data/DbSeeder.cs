using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Data;
using PharmaLIMS.Models;
using PharmaLIMS.Security;

namespace PharmaLIMS.Data;

/// <summary>
/// Seeds the database on first run: permissions, roles, users, test masters,
/// products with active specifications, and samples across the workflow.
/// Idempotent — does nothing if any user already exists.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DbSeeder");

        context.AuditInfo = new AuditContextInfo { UserName = "System", Reason = "Database seeding" };

        if (await context.Users.AnyAsync())
        {
            logger.LogInformation("Database already seeded — skipping.");
            return;
        }

        var permissions = await SeedPermissionsAsync(context);
        var roles = await SeedRolesAsync(context, permissions);
        var users = await SeedUsersAsync(context, roles);
        var tests = await SeedTestMastersAsync(context);
        var products = await SeedProductsWithSpecificationsAsync(context, tests);
        await SeedSamplesAsync(context, users, products, tests);

        await context.SaveChangesAsync();
        logger.LogInformation("Seeding completed.");
    }

    // ------------------------------------------------------------------
    // Permissions & roles
    // ------------------------------------------------------------------

    private static async Task<Dictionary<string, Permission>> SeedPermissionsAsync(ApplicationDbContext context)
    {
        var definitions = new (string Code, string Name, string Module)[]
        {
            ("Dashboard.View", "View dashboard", "Dashboard"),
            ("Products.View", "View products", "Products"),
            ("Products.Create", "Create products", "Products"),
            ("Products.Edit", "Edit products", "Products"),
            ("Products.Delete", "Delete products", "Products"),
            ("Tests.View", "View test masters", "Tests"),
            ("Tests.Create", "Create test masters", "Tests"),
            ("Tests.Edit", "Edit test masters", "Tests"),
            ("Tests.Delete", "Delete test masters", "Tests"),
            ("Specifications.View", "View specifications", "Specifications"),
            ("Specifications.Create", "Create specifications", "Specifications"),
            ("Specifications.Edit", "Edit specifications", "Specifications"),
            ("Specifications.Approve", "Approve specifications", "Specifications"),
            ("Samples.View", "View samples", "Samples"),
            ("Samples.Create", "Login samples", "Samples"),
            ("Samples.Accept", "Accept samples", "Samples"),
            ("Samples.Reject", "Reject samples", "Samples"),
            ("Samples.Hold", "Place samples on hold", "Samples"),
            ("Allotment.View", "View allotment workload", "Allotment"),
            ("Allotment.Assign", "Allot tests to analysts", "Allotment"),
            ("Results.View", "View results", "Results"),
            ("Results.Enter", "Enter test results", "Results"),
            ("Results.Correct", "Correct entered results", "Results"),
            ("Review.View", "View review queue", "Review"),
            ("Review.Perform", "Review results", "Review"),
            ("Approval.View", "View approval queue", "Approval"),
            ("Approval.Perform", "Approve/reject samples", "Approval"),
            ("Oos.View", "View OOS investigations", "OOS"),
            ("Oos.Investigate", "Perform OOS investigation", "OOS"),
            ("Oos.Conclude", "Record OOS conclusion", "OOS"),
            ("Oos.Approve", "QA approve OOS investigations", "OOS"),
            ("Coa.View", "View certificates of analysis", "COA"),
            ("Coa.Generate", "Generate COA documents", "COA"),
            ("Users.View", "View users", "Administration"),
            ("Users.Manage", "Manage users", "Administration"),
            ("Roles.View", "View roles", "Administration"),
            ("Roles.Manage", "Manage roles", "Administration"),
            ("Audit.View", "View audit trail", "Audit"),
            ("Audit.Export", "Export audit trail", "Audit"),
            ("Reports.View", "View reports", "Reports"),
            ("Profile.View", "View own profile", "Profile"),
            ("Profile.Edit", "Edit own profile", "Profile"),
        };

        var map = new Dictionary<string, Permission>(StringComparer.OrdinalIgnoreCase);
        foreach (var (code, name, module) in definitions)
        {
            var permission = new Permission { Code = code, Name = name, Module = module };
            context.Permissions.Add(permission);
            map[code] = permission;
        }

        await context.SaveChangesAsync();
        return map;
    }

    private static async Task<Dictionary<string, Role>> SeedRolesAsync(
        ApplicationDbContext context, Dictionary<string, Permission> permissions)
    {
        string[] All() => permissions.Keys.ToArray();
        string[] Except(params string[] codes) => permissions.Keys.Except(codes, StringComparer.OrdinalIgnoreCase).ToArray();

        var roleSpecs = new (string Name, string Description, string[] Codes)[]
        {
            ("SuperAdmin", "Full system access", All()),
            ("LabManager", "Laboratory manager — broad operational access", Except("Users.Manage", "Roles.Manage")),
            ("SampleReceptionist", "Sample login, acceptance and rejection", new[]
            {
                "Dashboard.View", "Samples.View", "Samples.Create", "Samples.Accept", "Samples.Reject",
                "Samples.Hold", "Products.View", "Profile.View", "Profile.Edit"
            }),
            ("Analyst", "Executes allotted tests and enters results", new[]
            {
                "Dashboard.View", "Samples.View", "Allotment.View", "Results.View", "Results.Enter",
                "Results.Correct", "Tests.View", "Specifications.View", "Profile.View", "Profile.Edit"
            }),
            ("Reviewer", "Reviews completed results", new[]
            {
                "Dashboard.View", "Samples.View", "Allotment.View", "Results.View",
                "Review.View", "Review.Perform", "Tests.View", "Specifications.View",
                "Profile.View", "Profile.Edit"
            }),
            ("Approver", "Final sample approval and COA release", new[]
            {
                "Dashboard.View", "Samples.View", "Results.View", "Review.View",
                "Approval.View", "Approval.Perform", "Oos.View", "Coa.View", "Coa.Generate",
                "Reports.View", "Tests.View", "Specifications.View", "Profile.View", "Profile.Edit"
            }),
            ("QA", "Quality assurance — OOS closure, specs, audit", new[]
            {
                "Dashboard.View", "Samples.View", "Results.View", "Review.View", "Approval.View",
                "Approval.Perform", "Oos.View", "Oos.Investigate", "Oos.Conclude", "Oos.Approve",
                "Coa.View", "Coa.Generate", "Specifications.View", "Specifications.Approve",
                "Audit.View", "Audit.Export", "Reports.View", "Profile.View", "Profile.Edit"
            }),
        };

        var roles = new Dictionary<string, Role>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, description, codes) in roleSpecs)
        {
            var role = new Role
            {
                Name = name,
                Description = description,
                IsSystem = true
            };

            foreach (var code in codes)
            {
                if (permissions.TryGetValue(code, out var permission))
                    role.RolePermissions.Add(new RolePermission { Permission = permission });
            }

            context.Roles.Add(role);
            roles[name] = role;
        }

        await context.SaveChangesAsync();
        return roles;
    }

    // ------------------------------------------------------------------
    // Users
    // ------------------------------------------------------------------

    private static async Task<Dictionary<string, User>> SeedUsersAsync(
        ApplicationDbContext context, Dictionary<string, Role> roles)
    {
        var specs = new (string Key, string Email, string FullName, string Role, string Password)[]
        {
            ("admin", "admin@pharmalims.local", "System Administrator", "SuperAdmin", "Admin@123"),
            ("labmanager", "lab.manager@pharmalims.local", "Dr. Meera Krishnan", "LabManager", "User@123"),
            ("reception", "reception@pharmalims.local", "Suresh Rao", "SampleReceptionist", "User@123"),
            ("analyst1", "analyst.one@pharmalims.local", "Anita Desai", "Analyst", "User@123"),
            ("analyst2", "analyst.two@pharmalims.local", "Ravi Kumar", "Analyst", "User@123"),
            ("reviewer", "reviewer@pharmalims.local", "Dr. Priya Nair", "Reviewer", "User@123"),
            ("approver", "approver@pharmalims.local", "Vikram Singh", "Approver", "User@123"),
            ("qa", "qa@pharmalims.local", "Neha Joshi", "QA", "User@123"),
        };

        var users = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, email, fullName, roleName, password) in specs)
        {
            var user = new User
            {
                Email = email,
                FullName = fullName,
                PasswordHash = PasswordHasher.Hash(password),
                Role = roles[roleName],
                IsActive = true
            };
            context.Users.Add(user);
            users[key] = user;
        }

        await context.SaveChangesAsync();
        return users;
    }

    // ------------------------------------------------------------------
    // Test masters
    // ------------------------------------------------------------------

    private static async Task<Dictionary<string, TestMaster>> SeedTestMastersAsync(ApplicationDbContext context)
    {
        var specs = new (string Code, string Name, string? Stp, string? Unit, TestDataType Type)[]
        {
            ("TST-pH", "pH Determination", "STP-CHM-001", "pH", TestDataType.Numeric),
            ("TST-ASSAY", "Assay by HPLC", "STP-CHM-002", "%", TestDataType.Numeric),
            ("TST-DISS", "Dissolution Study", "STP-CHM-003", "%", TestDataType.Numeric),
            ("TST-UNI", "Content Uniformity", "STP-CHM-004", "%", TestDataType.Numeric),
            ("TST-MOI", "Loss on Drying / Moisture", "STP-CHM-005", "%", TestDataType.Numeric),
            ("TST-HM", "Heavy Metals", "STP-CHM-006", "ppm", TestDataType.Numeric),
            ("TST-MIC", "Microbial Enumeration", "STP-MIC-001", "CFU/g", TestDataType.Numeric),
            ("TST-ENDO", "Bacterial Endotoxin", "STP-MIC-002", "EU/mL", TestDataType.Numeric),
            ("TST-APPR", "Appearance", "STP-VIS-001", null, TestDataType.Text),
            ("TST-REL", "Related Substances", "STP-CHM-007", "%", TestDataType.Numeric),
        };

        var tests = new Dictionary<string, TestMaster>(StringComparer.OrdinalIgnoreCase);
        foreach (var (code, name, stp, unit, type) in specs)
        {
            var test = new TestMaster
            {
                Code = code,
                Name = name,
                StpReference = stp,
                Unit = unit,
                DataType = type
            };
            context.TestMasters.Add(test);
            tests[code] = test;
        }

        await context.SaveChangesAsync();
        return tests;
    }

    // ------------------------------------------------------------------
    // Products + specifications
    // ------------------------------------------------------------------

    private sealed record ProductSeed(
        string Code, string Name, ProductType Type, string? Grade, string? Supplier,
        string? Storage, string[] TestCodes, (decimal? Min, decimal? Max, string? Text)[] Limits);

    private static async Task<Dictionary<string, Product>> SeedProductsWithSpecificationsAsync(
        ApplicationDbContext context, Dictionary<string, TestMaster> tests)
    {
        var specs = new ProductSeed[]
        {
            new("RM-PARA-001", "Paracetamol IP", ProductType.RawMaterial, "IP", "Aarti Pharmalabs",
                "Store in cool dry place below 25°C", new[] { "TST-ASSAY", "TST-MOI", "TST-APPR", "TST-HM" },
                new (decimal?, decimal?, string?)[] { (99.0m, 100.5m, null), (null, 0.5m, null), (null, null, "White crystalline powder"), (null, 10m, null) }),
            new("RM-ACET-001", "Acetic Acid Glacial IP", ProductType.RawMaterial, "IP", "Loba Chemie",
                "Store in tightly closed container, away from heat", new[] { "TST-ASSAY", "TST-pH" },
                new (decimal?, decimal?, string?)[] { (99.5m, 100.5m, null), (17.0m, null, null) }),
            new("RM-LACT-001", "Lactose Monohydrate IP", ProductType.RawMaterial, "IP", "Fonterra",
                "Store in dry place below 25°C", new[] { "TST-MOI", "TST-MIC", "TST-APPR" },
                new (decimal?, decimal?, string?)[] { (null, 0.2m, null), (null, 100m, null), (null, null, "White free-flowing powder") }),
            new("PM-BOTT-001", "HDPE Bottle 100 ml", ProductType.PackagingMaterial, null, "Transparent Containers",
                "Store in dry place", new[] { "TST-APPR" },
                new (decimal?, decimal?, string?)[] { (null, null, "Clear, free from defects") }),
            new("FP-PARA-500", "Paracetamol Tablets 500 mg", ProductType.FinishedProduct, null, null,
                "Store below 30°C, protect from moisture", new[] { "TST-ASSAY", "TST-DISS", "TST-UNI", "TST-MOI", "TST-HM", "TST-MIC", "TST-APPR" },
                new (decimal?, decimal?, string?)[] { (95.0m, 105.0m, null), (80.0m, null, null), (85.0m, 115.0m, null), (null, 0.5m, null), (null, 10m, null), (null, 1000m, null), (null, null, "White, circular, biconvex film coated tablets") }),
            new("FP-AMOX-250", "Amoxicillin Capsules 250 mg", ProductType.FinishedProduct, null, null,
                "Store below 25°C protected from moisture", new[] { "TST-ASSAY", "TST-DISS", "TST-MOI", "TST-REL", "TST-APPR" },
                new (decimal?, decimal?, string?)[] { (95.0m, 105.0m, null), (80.0m, null, null), (null, 3.0m, null), (null, 1.0m, null), (null, null, "Size '0' hard gelatin capsules") }),
            new("INT-GRAN-001", "Paracetamol Granules (In-process)", ProductType.Intermediate, null, null,
                "Store below 30°C", new[] { "TST-ASSAY", "TST-MOI", "TST-APPR" },
                new (decimal?, decimal?, string?)[] { (98.0m, 102.0m, null), (null, 1.0m, null), (null, null, "Free-flowing granules") }),
            new("WFI-001", "Water for Injection", ProductType.Water, "IP", null,
                "Store in closed containers", new[] { "TST-pH", "TST-ENDO", "TST-MIC" },
                new (decimal?, decimal?, string?)[] { (5.0m, 7.0m, null), (null, 0.25m, null), (null, 10m, null) }),
        };

        var products = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in specs)
        {
            var product = new Product
            {
                Code = spec.Code,
                Name = spec.Name,
                ProductType = spec.Type,
                Grade = spec.Grade,
                Supplier = spec.Supplier,
                StorageCondition = spec.Storage,
                IsActive = true
            };

            var specification = new Specification
            {
                Product = product,
                Version = 1,
                Status = SpecificationStatus.Active,
                EffectiveDate = DateTime.UtcNow.AddDays(-60),
                ChangeReason = "Initial issue"
            };
            product.Specifications.Add(specification);

            foreach (var code in spec.TestCodes)
            {
                if (!tests.TryGetValue(code, out var test))
                    continue;

                var idx = Array.IndexOf(spec.TestCodes, code);
                var (min, max, text) = spec.Limits[idx];
                specification.Limits.Add(new SpecificationLimit
                {
                    TestMaster = test,
                    MinValue = min,
                    MaxValue = max,
                    AcceptanceText = text,
                    Unit = test.Unit
                });
            }

            context.Products.Add(product);
            products[spec.Code] = product;
        }

        await context.SaveChangesAsync();
        return products;
    }

    // ------------------------------------------------------------------
    // Samples across the workflow
    // ------------------------------------------------------------------

    private static async Task SeedSamplesAsync(
        ApplicationDbContext context,
        Dictionary<string, User> users,
        Dictionary<string, Product> products,
        Dictionary<string, TestMaster> tests)
    {
        var reception = users["reception"];
        var analyst1 = users["analyst1"];
        var analyst2 = users["analyst2"];
        var reviewer = users["reviewer"];
        var approver = users["approver"];
        var manager = users["labmanager"];

        var now = DateTime.UtcNow;

        async Task<Sample> AddSampleAsync(
            string productCode, string batch, SampleType type, SamplePriority priority,
            DateTime received, int? dueInDays = null)
        {
            var sample = new Sample
            {
                SampleNumber = await NextSampleNumberAsync(context, now.Year),
                Product = products[productCode],
                BatchNumber = batch,
                Supplier = products[productCode].Supplier,
                SampleType = type,
                Quantity = 500,
                Unit = "g",
                ReceivedDate = received,
                ReceivedBy = reception,
                Priority = priority,
                DueDate = dueInDays.HasValue ? received.AddDays(dueInDays.Value) : null,
                Status = SampleStatus.Registered
            };
            context.Samples.Add(sample);
            await context.SaveChangesAsync(); // need Id before adding history/tests
            return sample;
        }

        void History(Sample sample, SampleStatus from, SampleStatus to, User by, DateTime at, string? reason = null)
            => context.SampleStatusHistories.Add(new SampleStatusHistory
            {
                Sample = sample,
                FromStatus = from,
                ToStatus = to,
                ChangedBy = by,
                ChangedAt = at,
                Reason = reason
            });

        SampleTest MakeTest(Sample sample, string testCode, User? analyst, SampleTestStatus status,
            int? specLimitId = null)
            => new()
            {
                Sample = sample,
                TestMaster = tests[testCode],
                SpecificationLimitId = specLimitId,
                Analyst = analyst,
                Status = status,
                AssignedAt = analyst is null ? null : sample.ReceivedDate.AddDays(1),
                CompletedAt = status is SampleTestStatus.Completed ? sample.ReceivedDate.AddDays(2) : null
            };

        // Helper to fetch spec limit ids for a product+test.
        async Task<int?> LimitIdAsync(string productCode, string testCode)
        {
            var product = products[productCode];
            var spec = await context.Specifications
                .Include(s => s.Limits)
                .FirstAsync(s => s.ProductId == product.Id && s.Status == SpecificationStatus.Active);
            return spec.Limits.FirstOrDefault(l => l.TestMaster.Code == testCode)?.Id;
        }

        // CurrentResultId is assigned in a second pass — setting it while both
        // SampleTest and TestResult are new creates an insert cycle.
        var pendingCurrentResults = new List<(SampleTest Test, TestResult Result)>();

        async Task FlushCurrentResultsAsync()
        {
            foreach (var (test, result) in pendingCurrentResults)
                test.CurrentResultId = result.Id;
            pendingCurrentResults.Clear();
            await context.SaveChangesAsync();
        }

        TestResult MakeResult(SampleTest test, User analyst, decimal? num, string? text, bool? pf,
            ResultOutcome outcome, DateTime at)
        {
            var result = new TestResult
            {
                SampleTest = test,
                NumericValue = num,
                TextValue = text,
                PassFailValue = pf,
                Outcome = outcome,
                EnteredBy = analyst,
                EnteredAt = at,
                Comments = null
            };
            result.Versions.Add(new ResultVersion
            {
                TestResult = result,
                VersionNumber = 1,
                NumericValue = num,
                TextValue = text,
                PassFailValue = pf,
                Outcome = outcome,
                ChangedBy = analyst,
                ChangedAt = at
            });
            context.TestResults.Add(result);
            pendingCurrentResults.Add((test, result));
            return result;
        }

        void CompleteWithPass(Sample sample, User analyst, string[] testCodes, DateTime resultDate)
        {
            foreach (var code in testCodes)
            {
                var test = MakeTest(sample, code, analyst, SampleTestStatus.Completed);
                sample.Tests.Add(test);
                var tm = tests[code];
                if (tm.DataType == TestDataType.Text)
                    MakeResult(test, analyst, null, "Complies", null, ResultOutcome.Pass, resultDate);
                else
                    MakeResult(test, analyst, 98.5m, null, null, ResultOutcome.Pass, resultDate);
                test.Status = SampleTestStatus.Completed;
            }
        }

        // ---------------- 1-2: Registered ----------------
        var s1 = await AddSampleAsync("RM-PARA-001", "B-2026-101", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-1));
        var s2 = await AddSampleAsync("FP-PARA-500", "B-2026-2201", SampleType.Incoming, SamplePriority.Urgent, now.AddHours(-5));
        s2.DueDate = now.AddDays(3);

        // ---------------- 3-4: Accepted ----------------
        var s3 = await AddSampleAsync("RM-ACET-001", "B-2026-330", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-4));
        History(s3, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-4).AddHours(3), "Sample received in good condition");
        s3.Status = SampleStatus.Accepted;

        var s4 = await AddSampleAsync("WFI-001", "WFI-LOT-88", SampleType.InProcess, SamplePriority.Routine, now.AddDays(-3));
        History(s4, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-3).AddHours(2), "Accepted for testing");
        s4.Status = SampleStatus.Accepted;

        // ---------------- 5-6: Allotted ----------------
        var s5 = await AddSampleAsync("FP-PARA-500", "B-2026-2198", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-6));
        History(s5, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-6).AddHours(2), null);
        History(s5, SampleStatus.Accepted, SampleStatus.Allotted, manager, now.AddDays(-5), "Tests allotted to analysts");
        s5.Status = SampleStatus.Allotted;
        var paraTests = new[] { "TST-ASSAY", "TST-DISS", "TST-UNI", "TST-MOI", "TST-HM", "TST-MIC", "TST-APPR" };
        foreach (var code in paraTests)
        {
            var lim = await LimitIdAsync("FP-PARA-500", code);
            var analyst = code is "TST-ASSAY" or "TST-DISS" or "TST-APPR" ? analyst1 : analyst2;
            s5.Tests.Add(MakeTest(s5, code, analyst, SampleTestStatus.Assigned, lim));
        }

        var s6 = await AddSampleAsync("FP-AMOX-250", "AMX-26-0412", SampleType.Incoming, SamplePriority.Urgent, now.AddDays(-2));
        s6.DueDate = now.AddDays(2);
        History(s6, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-2).AddHours(1), null);
        History(s6, SampleStatus.Accepted, SampleStatus.Allotted, manager, now.AddDays(-2).AddHours(4), null);
        s6.Status = SampleStatus.Allotted;
        foreach (var code in new[] { "TST-ASSAY", "TST-DISS", "TST-MOI", "TST-REL", "TST-APPR" })
        {
            var lim = await LimitIdAsync("FP-AMOX-250", code);
            s6.Tests.Add(MakeTest(s6, code, analyst2, SampleTestStatus.Assigned, lim));
        }

        // ---------------- 7-8: InTesting ----------------
        var s7 = await AddSampleAsync("FP-PARA-500", "B-2026-2177", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-8));
        History(s7, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-8).AddHours(1), null);
        History(s7, SampleStatus.Accepted, SampleStatus.Allotted, manager, now.AddDays(-7), null);
        History(s7, SampleStatus.Allotted, SampleStatus.InTesting, analyst1, now.AddDays(-7).AddHours(5), "Analysis started");
        s7.Status = SampleStatus.InTesting;
        foreach (var code in paraTests)
        {
            var lim = await LimitIdAsync("FP-PARA-500", code);
            var analyst = code is "TST-ASSAY" or "TST-DISS" or "TST-APPR" ? analyst1 : analyst2;
            var st = code == "TST-ASSAY" ? SampleTestStatus.InProgress : SampleTestStatus.Assigned;
            s7.Tests.Add(MakeTest(s7, code, analyst, st, lim));
        }

        var s8 = await AddSampleAsync("INT-GRAN-001", "GR-26-090", SampleType.InProcess, SamplePriority.Routine, now.AddDays(-5));
        History(s8, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-5).AddHours(2), null);
        History(s8, SampleStatus.Accepted, SampleStatus.Allotted, manager, now.AddDays(-4), null);
        History(s8, SampleStatus.Allotted, SampleStatus.InTesting, analyst1, now.AddDays(-4).AddHours(3), null);
        s8.Status = SampleStatus.InTesting;
        foreach (var code in new[] { "TST-ASSAY", "TST-MOI", "TST-APPR" })
        {
            var lim = await LimitIdAsync("INT-GRAN-001", code);
            var st = code == "TST-ASSAY" ? SampleTestStatus.InProgress : SampleTestStatus.Pending;
            s8.Tests.Add(MakeTest(s8, code, analyst1, st, lim));
        }

        // ---------------- 9-10: UnderReview ----------------
        async Task<Sample> ReviewedSampleAsync(string product, string batch, DateTime received, User analyst, string[] codes)
        {
            var sample = await AddSampleAsync(product, batch, SampleType.Incoming, SamplePriority.Routine, received);
            History(sample, SampleStatus.Registered, SampleStatus.Accepted, reception, received.AddHours(2), null);
            History(sample, SampleStatus.Accepted, SampleStatus.Allotted, manager, received.AddDays(1), null);
            History(sample, SampleStatus.Allotted, SampleStatus.InTesting, analyst, received.AddDays(1).AddHours(4), null);
            History(sample, SampleStatus.InTesting, SampleStatus.UnderReview, analyst, received.AddDays(2), "All results submitted for review");
            sample.Status = SampleStatus.UnderReview;
            CompleteWithPass(sample, analyst, codes, received.AddDays(2));
            await context.SaveChangesAsync();
            await FlushCurrentResultsAsync();
            return sample;
        }

        var s9 = await ReviewedSampleAsync("FP-PARA-500", "B-2026-2150", now.AddDays(-12), analyst1, paraTests);
        var s10 = await ReviewedSampleAsync("WFI-001", "WFI-LOT-87", now.AddDays(-10), analyst2, new[] { "TST-pH", "TST-ENDO", "TST-MIC" });

        // ---------------- 11: Approved ----------------
        var s11 = await ReviewedSampleAsync("RM-PARA-001", "PAR-IP-9921", now.AddDays(-15), analyst2, new[] { "TST-ASSAY", "TST-MOI", "TST-APPR", "TST-HM" });
        History(s11, SampleStatus.UnderReview, SampleStatus.Approved, approver, now.AddDays(-9), "All tests comply; batch approved");
        s11.Status = SampleStatus.Approved;
        var sig11 = new ElectronicSignature
        {
            User = approver,
            Meaning = "Approved by",
            EntityType = "Sample",
            EntityId = s11.Id,
            SignedAt = now.AddDays(-9)
        };
        context.ElectronicSignatures.Add(sig11);
        await context.SaveChangesAsync();
        context.ApprovalRecords.Add(new ApprovalRecord
        {
            Sample = s11,
            Approver = approver,
            Decision = ApprovalDecision.Approved,
            Comment = " complies with IP monograph",
            DecidedAt = now.AddDays(-9),
            Signature = sig11
        });
        await context.SaveChangesAsync();

        // ---------------- 12: Reported ----------------
        var s12 = await ReviewedSampleAsync("RM-LACT-001", "LAC-26-778", now.AddDays(-20), analyst1, new[] { "TST-MOI", "TST-MIC", "TST-APPR" });
        History(s12, SampleStatus.UnderReview, SampleStatus.Approved, approver, now.AddDays(-14), null);
        History(s12, SampleStatus.Approved, SampleStatus.Reported, approver, now.AddDays(-13), "COA issued to requester");
        s12.Status = SampleStatus.Reported;
        var sig12 = new ElectronicSignature
        {
            User = approver, Meaning = "Approved by", EntityType = "Sample", EntityId = s12.Id, SignedAt = now.AddDays(-14)
        };
        context.ElectronicSignatures.Add(sig12);
        await context.SaveChangesAsync();
        context.ApprovalRecords.Add(new ApprovalRecord
        {
            Sample = s12, Approver = approver, Decision = ApprovalDecision.Approved,
            Comment = "Complies", DecidedAt = now.AddDays(-14), Signature = sig12
        });
        await context.SaveChangesAsync();

        // ---------------- 13: Rejected ----------------
        var s13 = await AddSampleAsync("PM-BOTT-001", "BTL-LOT-552", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-7));
        History(s13, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-7).AddHours(2), null);
        History(s13, SampleStatus.Accepted, SampleStatus.Rejected, reception, now.AddDays(-6), "Containers arrived damaged — leakage observed on 12 units");
        s13.Status = SampleStatus.Rejected;
        s13.StatusReason = "Containers damaged on arrival";

        // ---------------- 14: OnHold ----------------
        var s14 = await AddSampleAsync("RM-ACET-001", "ACT-26-1190", SampleType.Incoming, SamplePriority.Routine, now.AddDays(-9));
        History(s14, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-9).AddHours(1), null);
        History(s14, SampleStatus.Accepted, SampleStatus.OnHold, manager, now.AddDays(-8), "Awaiting supplier CoA before testing");
        s14.Status = SampleStatus.OnHold;
        s14.StatusReason = "Awaiting supplier CoA";

        // ---------------- 15: OOS investigation ----------------
        var s15 = await AddSampleAsync("FP-PARA-500", "B-2026-2160", SampleType.Incoming, SamplePriority.Critical, now.AddDays(-11));
        s15.DueDate = now.AddDays(-1);
        History(s15, SampleStatus.Registered, SampleStatus.Accepted, reception, now.AddDays(-11).AddHours(2), null);
        History(s15, SampleStatus.Accepted, SampleStatus.Allotted, manager, now.AddDays(-10), null);
        History(s15, SampleStatus.Allotted, SampleStatus.InTesting, analyst1, now.AddDays(-10).AddHours(4), null);
        History(s15, SampleStatus.InTesting, SampleStatus.UnderReview, analyst1, now.AddDays(-8), "Results submitted");
        History(s15, SampleStatus.UnderReview, SampleStatus.OosInvestigation, reviewer, now.AddDays(-7), "Assay result 87.4% below lower specification limit 95.0%");
        s15.Status = SampleStatus.OosInvestigation;
        s15.StatusReason = "OOS — Assay 87.4% (limit 95.0-105.0%)";

        // OOS sample tests: mostly pass, assay fails.
        var oosCodes = new[] { "TST-ASSAY", "TST-DISS", "TST-UNI", "TST-MOI", "TST-HM", "TST-MIC", "TST-APPR" };
        TestResult? oosResult = null;
        SampleTest? oosTest = null;
        foreach (var code in oosCodes)
        {
            var lim = await LimitIdAsync("FP-PARA-500", code);
            var analyst = code is "TST-ASSAY" or "TST-DISS" or "TST-APPR" ? analyst1 : analyst2;
            var test = MakeTest(s15, code, analyst, SampleTestStatus.Completed, lim);
            s15.Tests.Add(test);
            if (code == "TST-ASSAY")
            {
                oosTest = test;
                oosResult = MakeResult(test, analyst, 87.4m, null, null, ResultOutcome.Oos, now.AddDays(-8));
            }
            else if (tests[code].DataType == TestDataType.Text)
            {
                MakeResult(test, analyst, null, "Complies", null, ResultOutcome.Pass, now.AddDays(-8));
            }
            else
            {
                MakeResult(test, analyst, 99.0m, null, null, ResultOutcome.Pass, now.AddDays(-8));
            }
        }

        context.OosInvestigations.Add(new OosInvestigation
        {
            Sample = s15,
            TestResult = oosResult,
            SampleTest = oosTest,
            Status = OosStatus.Registered,
            RegisteredBy = reviewer,
            RegisteredAt = now.AddDays(-7)
        });

        await context.SaveChangesAsync();
        await FlushCurrentResultsAsync();
    }

    private static async Task<string> NextSampleNumberAsync(ApplicationDbContext context, int year)
    {
        var prefix = $"SMP-{year}-";
        var last = await context.Samples
            .Where(s => s.SampleNumber.StartsWith(prefix))
            .OrderByDescending(s => s.SampleNumber)
            .Select(s => s.SampleNumber)
            .FirstOrDefaultAsync();
        var next = 1;
        if (last is not null && int.TryParse(last.AsSpan(prefix.Length), out var parsed))
            next = parsed + 1;
        return $"{prefix}{next:D6}";
    }
}
