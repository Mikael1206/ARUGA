using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Data;

public static class DbSeeder
{
    // IT Administrator credentials
    private const string AdminPassword = "ArugaAdmin@2026!";
    private const string DemoPassword = "PupCmsDemo!2026";

    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (db.Database.IsSqlite())
        {
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }

        // Existing records may predate the college/program catalog. Normalize
        // only invalid pairs to the agreed temporary CCIS/BSCS values.
        var existingPatients = await db.Patients.ToListAsync();
        foreach (var patient in existingPatients)
        {
            // Migrate the two previously stored full college names to the
            // newly specified database codes while retaining valid programs.
            var collegeCode = patient.College switch
            {
                "College of Science" => "CS",
                "Institute of Technology" => "ITech",
                _ => patient.College
            };

            if (CollegeProgramCatalog.IsValid(collegeCode, patient.Program))
            {
                patient.College = collegeCode;
            }
            else
            {
                // Legacy demo/invalid records use the agreed temporary pair.
                patient.College = "CCIS";
                patient.Program = "BSCS";
            }
        }
        await db.SaveChangesAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in new[] { "Admin", "Professor", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                EnsureSucceeded(result, $"creating role {roleName}");
            }
        }

        var admin = await EnsureAdminUserAsync(userManager, "admin@aruga-clinic.com", "System Administrator", "Admin", AdminPassword);
        await EnsureUserAsync(userManager, "professor1@pupcms.demo", "Demo Professor One", "Professor");
        await EnsureUserAsync(userManager, "professor2@pupcms.demo", "Demo Professor Two", "Professor");
        var students = new ApplicationUser[5];
        for (var index = 0; index < students.Length; index++)
        {
            students[index] = await EnsureUserAsync(
                userManager,
                $"student{index + 1}@pupcms.demo",
                $"Demo Student {index + 1:00}",
                "Student");
        }

        var patients = new Patient[students.Length];
        for (var index = 0; index < students.Length; index++)
        {
            var idNumber = $"2024-{index + 1:00000}-MN-0";
            var legacyIdNumber = $"DEMO-STU-{index + 1:0000}";
            var legacyPatient = await db.Patients.SingleOrDefaultAsync(candidate =>
                candidate.IdNumber == legacyIdNumber);
            if (legacyPatient is not null
                && !await db.Patients.AnyAsync(candidate => candidate.IdNumber == idNumber))
            {
                legacyPatient.IdNumber = idNumber;
                legacyPatient.UserId ??= students[index].Id;
                await db.SaveChangesAsync();
            }

            var patient = await db.Patients.SingleOrDefaultAsync(candidate => candidate.IdNumber == idNumber);
            if (patient is null)
            {
                patient = new Patient
                {
                    UserId = students[index].Id,
                    IdNumber = idNumber,
                    FirstName = "Demo",
                    LastName = $"Student {index + 1:00}",
                    Sex = index % 2 == 0 ? "Female" : "Male",
                    DateOfBirth = new DateTime(2000 + index, 1 + index, 10 + index),
                    College = "CCIS",
                    Program = "BSCS",
                    YearLevel = index % 4 + 1,
                    ContactNo = $"0900000000{index + 1}",
                    EmergencyContactName = $"Demo Contact {index + 1:00}",
                    EmergencyContactNo = $"0910000000{index + 1}"
                };
                db.Patients.Add(patient);
                await db.SaveChangesAsync();
            }

            patients[index] = patient;
        }

        var visits = new Visit[10];
        var now = DateTime.UtcNow;
        for (var index = 0; index < visits.Length; index++)
        {
            var patient = patients[index / 2];
            var visitLabel = $"Demo visit {index + 1:00}";
            var visit = await db.Visits.SingleOrDefaultAsync(candidate =>
                candidate.PatientId == patient.PatientId && candidate.Complaint == visitLabel);
            if (visit is null)
            {
                visit = new Visit
                {
                    PatientId = patient.PatientId,
                    ClinicianId = admin.Id,
                    VisitDate = now.AddDays(-(index + 1)),
                    Complaint = visitLabel,
                    Temperature = 36.5m + index % 4 * 0.1m,
                    BloodPressure = "120/80",
                    PulseRate = 70 + index,
                    Assessment = "Demo assessment for sample data.",
                    ActionTaken = "Demo care instructions provided."
                };
                db.Visits.Add(visit);
                await db.SaveChangesAsync();
            }

            visits[index] = visit;
        }

        var previousFollowUp = await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[0].VisitId,
            PatientId = visits[0].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(-14),
            Reason = "Demo follow-up: rescheduled original",
            Instructions = "Demo instructions for a rescheduled appointment.",
            Status = FollowUpStatus.Rescheduled
        });

        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[0].VisitId,
            PatientId = visits[0].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(7),
            Reason = "Demo follow-up: rescheduled appointment",
            Instructions = "Demo instructions for the new appointment date.",
            Status = FollowUpStatus.Scheduled,
            PreviousFollowUpId = previousFollowUp.FollowUpId
        });

        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[1].VisitId,
            PatientId = visits[1].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(-2),
            Reason = "Demo follow-up: overdue scheduled",
            Instructions = "Demo instructions for the overdue follow-up.",
            Status = FollowUpStatus.Scheduled
        });
        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[2].VisitId,
            PatientId = visits[2].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(3),
            Reason = "Demo follow-up: upcoming",
            Instructions = "Demo instructions for an upcoming appointment.",
            Status = FollowUpStatus.Scheduled
        });
        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[3].VisitId,
            PatientId = visits[3].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(-3),
            Reason = "Demo follow-up: completed and recovered",
            Instructions = "Demo completed follow-up.",
            Status = FollowUpStatus.Completed,
            Outcome = FollowUpOutcome.Recovered,
            OutcomeNotes = "Demo outcome: recovered.",
            CompletedAt = now.AddDays(-3)
        });
        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[4].VisitId,
            PatientId = visits[4].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(-1),
            Reason = "Demo follow-up: completed, another follow-up needed",
            Instructions = "Demo completed follow-up.",
            Status = FollowUpStatus.Completed,
            Outcome = FollowUpOutcome.NeedsAnotherFollowUp,
            OutcomeNotes = "Demo outcome: another follow-up is needed.",
            CompletedAt = now.AddDays(-1)
        });
        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[5].VisitId,
            PatientId = visits[5].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(-5),
            Reason = "Demo follow-up: missed",
            Instructions = "Demo instructions for a missed appointment.",
            Status = FollowUpStatus.Missed
        });
        await EnsureFollowUpAsync(db, new FollowUp
        {
            VisitId = visits[6].VisitId,
            PatientId = visits[6].PatientId,
            AssignedClinicianId = admin.Id,
            ScheduledDate = now.AddDays(4),
            Reason = "Demo cancellation reason: appointment no longer needed.",
            Instructions = "Demo instructions for a cancelled appointment.",
            Status = FollowUpStatus.Cancelled
        });

        var medicines = new[]
        {
            ("Demo Paracetamol", "tablet", 40, 10, 365),
            ("Demo Oral Rehydration Salts", "sachet", 5, 10, 180),
            ("Demo Antacid", "tablet", 8, 8, 120),
            ("Demo Gauze Pad", "piece", 100, 20, 240),
            ("Demo Adhesive Bandage", "piece", 60, 15, 20),
            ("Demo Saline Solution", "bottle", 25, 5, 300)
        };
        foreach (var (name, unit, stock, reorderLevel, expiryDays) in medicines)
        {
            if (!await db.Medicines.AnyAsync(medicine => medicine.Name == name))
            {
                db.Medicines.Add(new Medicine
                {
                    Name = name,
                    Unit = unit,
                    StockQuantity = stock,
                    ReorderLevel = reorderLevel,
                    ExpiryDate = now.Date.AddDays(expiryDays)
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role)
    {
        return await EnsureUserAsync(userManager, email, fullName, role, DemoPassword);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role,
        string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsApproved = true,
                LockoutEnabled = true,
                CreatedAt = DateTime.UtcNow
            };
            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"creating demo account {email}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(roleResult, $"assigning role {role} to {email}");
        }

        return user;
    }

    private static async Task<ApplicationUser> EnsureAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role,
        string password)
    {
        return await EnsureUserAsync(userManager, email, fullName, role, password);
    }

    private static async Task<FollowUp> EnsureFollowUpAsync(ApplicationDbContext db, FollowUp followUp)
    {
        var existing = await db.FollowUps.SingleOrDefaultAsync(candidate => candidate.Reason == followUp.Reason);
        if (existing is not null)
        {
            return existing;
        }

        db.FollowUps.Add(followUp);
        await db.SaveChangesAsync();
        return followUp;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Identity failed while {operation}: {errors}");
        }
    }
}
