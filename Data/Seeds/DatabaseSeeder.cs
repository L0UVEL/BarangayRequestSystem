using BarangaySystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Data.Seeds;

/// <summary>
/// Populates initial fictional barangay records, roles, and demo accounts when tables are empty.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task RunAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await SeedRolesAsync(roleManager);
        var (adminUser, staffUser, residentUser) = await SeedUsersAsync(userManager);
        await SeedSettingsAsync(db);
        await SeedPuroksAsync(db);
        await SeedHouseholdsAsync(db);
        await SeedResidentsAsync(db, residentUser);
        await SeedOfficialsAsync(db);
        await SeedDocumentRequestsAsync(db, staffUser);
        await SeedAnnouncementsAsync(db, staffUser);
        await SeedBlotterRecordsAsync(db, staffUser);

        Console.WriteLine("Database seeding complete (Barangay San Isidro fictional sample data).");
        Console.WriteLine($"Admin account: {adminUser.Email}");
        Console.WriteLine($"Staff account: {staffUser.Email}");
        Console.WriteLine($"Resident account: {residentUser.Email}");
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = ["Admin", "Staff", "Resident"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task<(ApplicationUser Admin, ApplicationUser Staff, ApplicationUser Resident)> SeedUsersAsync(
        UserManager<ApplicationUser> userManager)
    {
        var admin = await EnsureUserAsync(userManager, "admin@sanisidro.test", "Barangay Administrator", "Admin123!", "Admin");
        var staff = await EnsureUserAsync(userManager, "staff@sanisidro.test", "Ramon C. Bautista", "Staff123!", "Staff");
        var resident = await EnsureUserAsync(userManager, "resident@sanisidro.test", "Maria Clara Santos", "Resident123!", "Resident");
        return (admin, staff, resident);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user {email}: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedSettingsAsync(AppDbContext db)
    {
        if (await db.BarangaySettings.AnyAsync())
        {
            return;
        }

        db.BarangaySettings.Add(new BarangaySetting
        {
            BarangayName = "Barangay San Isidro",
            Municipality = "City of San Fernando",
            Province = "Pampanga",
            ContactNumber = "(045) 555-0192",
            Email = "hall@sanisidro.test",
            OfficeHours = "Mon-Fri, 8:00 AM-5:00 PM",
            ClearanceFee = 50.00m,
            ResidencyFee = 30.00m,
            IndigencyFee = 0.00m,
            DefaultValidityMonths = 6,
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedPuroksAsync(AppDbContext db)
    {
        if (await db.Puroks.AnyAsync())
        {
            return;
        }

        var puroks = new List<Purok>
        {
            new() { Name = "Purok 1", Description = "Sampaguita Street & Barangay Hall vicinity" },
            new() { Name = "Purok 2", Description = "Mabini Extension & Public Market side" },
            new() { Name = "Purok 3", Description = "Covered Court & Elementary School zone" },
            new() { Name = "Purok 4", Description = "Riverside & Maligaya Compound" },
            new() { Name = "Purok 5", Description = "Narra Avenue & Chapel area" },
            new() { Name = "Purok 6", Description = "Bagong Silang Subdivision" },
            new() { Name = "Purok 7", Description = "Sitio Bukid agricultural zone" }
        };

        db.Puroks.AddRange(puroks);
        await db.SaveChangesAsync();
    }

    private static async Task SeedHouseholdsAsync(AppDbContext db)
    {
        if (await db.Households.AnyAsync())
        {
            return;
        }

        var puroks = await db.Puroks.OrderBy(p => p.Id).ToListAsync();
        if (puroks.Count < 5)
        {
            return;
        }

        var households = new List<Household>
        {
            new() { HouseholdCode = "HH-001", PurokId = puroks[0].Id, AddressLine = "14 Sampaguita St., Purok 1", HeadName = "Nestor Santos" },
            new() { HouseholdCode = "HH-002", PurokId = puroks[1].Id, AddressLine = "28 Mabini Ext., Purok 2", HeadName = "Elena Reyes" },
            new() { HouseholdCode = "HH-003", PurokId = puroks[2].Id, AddressLine = "7 Kalayaan Rd., Purok 3", HeadName = "Mateo Villanueva" },
            new() { HouseholdCode = "HH-004", PurokId = puroks[3].Id, AddressLine = "42 Riverside Lane, Purok 4", HeadName = "Corazon Mendoza" },
            new() { HouseholdCode = "HH-005", PurokId = puroks[4].Id, AddressLine = "19 Narra Ave., Purok 5", HeadName = "Danilo Navarro" }
        };

        db.Households.AddRange(households);
        await db.SaveChangesAsync();
    }

    private static async Task SeedResidentsAsync(AppDbContext db, ApplicationUser residentUser)
    {
        if (await db.Residents.AnyAsync())
        {
            return;
        }

        var households = await db.Households.OrderBy(h => h.Id).ToListAsync();
        var puroks = await db.Puroks.OrderBy(p => p.Id).ToListAsync();
        if (households.Count < 5 || puroks.Count < 7)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var residents = new List<Resident>
        {
            new()
            {
                UserId = residentUser.Id,
                PurokId = puroks[0].Id,
                HouseholdId = households[0].Id,
                FirstName = "Maria Clara",
                MiddleName = "Dizon",
                LastName = "Santos",
                BirthDate = new DateOnly(1999, 5, 14),
                Sex = "Female",
                CivilStatus = "Single",
                ContactNumber = "0917-555-0101",
                Occupation = "Office Clerk",
                IsVoter = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[0].Id,
                HouseholdId = households[0].Id,
                FirstName = "Nestor",
                MiddleName = "Pineda",
                LastName = "Santos",
                BirthDate = new DateOnly(1962, 11, 3),
                Sex = "Male",
                CivilStatus = "Married",
                ContactNumber = "0917-555-0102",
                Occupation = "Retired Carpenter",
                IsVoter = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[1].Id,
                HouseholdId = households[1].Id,
                FirstName = "Elena",
                MiddleName = "Cruz",
                LastName = "Reyes",
                BirthDate = new DateOnly(1984, 8, 22),
                Sex = "Female",
                CivilStatus = "Widowed",
                ContactNumber = "0918-555-0103",
                Occupation = "Market Vendor",
                IsVoter = true,
                IsSoloParent = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[1].Id,
                HouseholdId = households[1].Id,
                FirstName = "Paolo",
                MiddleName = "Cruz",
                LastName = "Reyes",
                BirthDate = new DateOnly(2012, 3, 19),
                Sex = "Male",
                CivilStatus = "Single",
                ContactNumber = "",
                Occupation = "Student",
                IsVoter = false,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[2].Id,
                HouseholdId = households[2].Id,
                FirstName = "Mateo",
                MiddleName = "Garcia",
                LastName = "Villanueva",
                Suffix = "Jr.",
                BirthDate = new DateOnly(1993, 1, 9),
                Sex = "Male",
                CivilStatus = "Married",
                ContactNumber = "0919-555-0105",
                Occupation = "Tricycle Driver",
                IsVoter = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[3].Id,
                HouseholdId = households[3].Id,
                FirstName = "Corazon",
                MiddleName = "Salazar",
                LastName = "Mendoza",
                BirthDate = new DateOnly(1958, 7, 30),
                Sex = "Female",
                CivilStatus = "Married",
                ContactNumber = "0920-555-0106",
                Occupation = "Seamstress",
                IsVoter = true,
                IsPwd = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[4].Id,
                HouseholdId = households[4].Id,
                FirstName = "Danilo",
                MiddleName = "Aquino",
                LastName = "Navarro",
                BirthDate = new DateOnly(1979, 10, 12),
                Sex = "Male",
                CivilStatus = "Married",
                ContactNumber = "0921-555-0107",
                Occupation = "Electrician",
                IsVoter = true,
                IsVerified = true,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            },
            new()
            {
                PurokId = puroks[5].Id,
                HouseholdId = null,
                FirstName = "Bea",
                MiddleName = "Ramos",
                LastName = "Tolentino",
                BirthDate = new DateOnly(2004, 4, 25),
                Sex = "Female",
                CivilStatus = "Single",
                ContactNumber = "0922-555-0108",
                Occupation = "College Student",
                IsVoter = true,
                IsVerified = false,
                PrivacyConsentGiven = true,
                PrivacyConsentAt = now
            }
        };

        db.Residents.AddRange(residents);
        await db.SaveChangesAsync();
    }

    private static async Task SeedOfficialsAsync(AppDbContext db)
    {
        if (await db.Officials.AnyAsync())
        {
            return;
        }

        var termStart = new DateOnly(2023, 12, 1);
        var termEnd = new DateOnly(2026, 12, 31);

        var officials = new List<Official>
        {
            new() { FullName = "Hon. Roberto D. Cruz", Position = "Punong Barangay", Committee = "Executive & Peace and Order", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 1 },
            new() { FullName = "Ramon C. Bautista", Position = "Barangay Secretary", Committee = "Records & Administration", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 2 },
            new() { FullName = "Lourdes P. Aquino", Position = "Barangay Treasurer", Committee = "Budget & Finance", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 3 },
            new() { FullName = "Hon. Ernesto M. Pangilinan", Position = "Barangay Kagawad", Committee = "Peace and Order", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 4 },
            new() { FullName = "Hon. Teresita G. Ocampo", Position = "Barangay Kagawad", Committee = "Health and Sanitation", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 5 },
            new() { FullName = "Hon. Arnel V. Soriano", Position = "Barangay Kagawad", Committee = "Infrastructure & Disaster Preparedness", TermStart = termStart, TermEnd = termEnd, IsActive = true, DisplayOrder = 6 }
        };

        db.Officials.AddRange(officials);
        await db.SaveChangesAsync();
    }

    private static async Task SeedDocumentRequestsAsync(AppDbContext db, ApplicationUser staffUser)
    {
        if (await db.DocumentRequests.AnyAsync())
        {
            return;
        }

        var residents = await db.Residents.OrderBy(r => r.Id).ToListAsync();
        if (residents.Count < 3)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var requests = new List<DocumentRequest>
        {
            new()
            {
                TrackingNumber = "REQ-2026-0001",
                ResidentId = residents[0].Id,
                DocumentType = "Certificate of Indigency",
                Purpose = "Medical assistance",
                Status = "Released",
                FeeAmount = 0.00m,
                OrNumber = "EXEMPT",
                Remarks = "Claimed by resident at Window 1.",
                ProcessedByUserId = staffUser.Id,
                SignatoryName = "Hon. Roberto D. Cruz",
                SignatoryTitle = "Punong Barangay",
                RequestedAt = now.AddDays(-9),
                ApprovedAt = now.AddDays(-8),
                ReleasedAt = now.AddDays(-7),
                ValidUntil = DateOnly.FromDateTime(now.AddMonths(6))
            },
            new()
            {
                TrackingNumber = "REQ-2026-0002",
                ResidentId = residents[0].Id,
                DocumentType = "Barangay Clearance",
                Purpose = "Local employment",
                Status = "Approved",
                FeeAmount = 50.00m,
                Remarks = "Ready for pickup at Window 2. Bring valid ID.",
                ProcessedByUserId = staffUser.Id,
                SignatoryName = "Hon. Roberto D. Cruz",
                SignatoryTitle = "Punong Barangay",
                RequestedAt = now.AddDays(-2),
                ApprovedAt = now.AddDays(-1),
                ValidUntil = DateOnly.FromDateTime(now.AddMonths(6))
            },
            new()
            {
                TrackingNumber = "REQ-2026-0003",
                ResidentId = residents[2].Id,
                DocumentType = "Certificate of Residency",
                Purpose = "Bank account opening",
                Status = "Pending",
                FeeAmount = 30.00m,
                Remarks = "Awaiting staff review.",
                RequestedAt = now.AddHours(-6)
            }
        };

        db.DocumentRequests.AddRange(requests);
        await db.SaveChangesAsync();
    }

    private static async Task SeedAnnouncementsAsync(AppDbContext db, ApplicationUser staffUser)
    {
        if (await db.Announcements.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        var announcements = new List<Announcement>
        {
            new()
            {
                Title = "Free anti-rabies vaccination (Purok 3)",
                Content = "Bring your dogs and cats to the Barangay San Isidro covered court from 8:00 AM to 12:00 PM. First-come, first-served for registered residents.",
                Category = "Health",
                IsPinned = true,
                PublishedAt = now.AddDays(-1),
                ExpiresAt = now.AddDays(14),
                CreatedByUserId = staffUser.Id
            },
            new()
            {
                Title = "Barangay assembly schedule for Q1 2027",
                Content = "All purok leaders and household representatives are invited to attend the quarterly barangay assembly at the Barangay Hall multi-purpose room.",
                Category = "Assembly",
                IsPinned = false,
                PublishedAt = now.AddDays(-4),
                ExpiresAt = now.AddDays(30),
                CreatedByUserId = staffUser.Id
            }
        };

        db.Announcements.AddRange(announcements);
        await db.SaveChangesAsync();
    }

    private static async Task SeedBlotterRecordsAsync(AppDbContext db, ApplicationUser staffUser)
    {
        if (await db.BlotterRecords.AnyAsync())
        {
            return;
        }

        var residents = await db.Residents.OrderBy(r => r.Id).ToListAsync();
        if (residents.Count < 5)
        {
            return;
        }

        db.BlotterRecords.Add(new BlotterRecord
        {
            CaseNumber = "BLT-2026-0001",
            IncidentDate = DateTime.UtcNow.AddDays(-3),
            IncidentLocation = "Mabini Extension, Purok 2",
            ComplainantResidentId = residents[2].Id,
            ComplainantName = residents[2].FullName,
            RespondentResidentId = residents[4].Id,
            RespondentName = residents[4].FullName,
            Narrative = "Dispute regarding parking obstruction along the narrow alley near the public market entrance.",
            Status = "Under Mediation",
            ResolutionNotes = "First Lupong Tagapamayapa mediation session scheduled for Friday at 2:00 PM.",
            RecordedByUserId = staffUser.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-3)
        });
        await db.SaveChangesAsync();
    }
}
