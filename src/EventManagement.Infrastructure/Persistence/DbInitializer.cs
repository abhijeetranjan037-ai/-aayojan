using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        var context = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager, logger);
        var adminUser = await EnsureUserAsync(
            userManager,
            logger,
            email: configuration["SeedUsers:AdminEmail"] ?? "admin@xyzevents.com",
            password: configuration["SeedUsers:AdminPassword"] ?? "Admin@123!",
            fullName: "Aayojan Super Admin",
            department: "Platform Administration",
            jobTitle: "Super Administrator",
            role: AppRoles.Admin);

        var organiserUser = await EnsureUserAsync(
            userManager,
            logger,
            email: configuration["SeedUsers:OrganiserEmail"] ?? "organiser@xyzevents.com",
            password: configuration["SeedUsers:OrganiserPassword"] ?? "Organiser@123!",
            fullName: "Priya Sharma",
            department: "Corporate Events",
            jobTitle: "Lead Event Organiser",
            role: AppRoles.Organiser);

        await EnsureUserAsync(
            userManager,
            logger,
            email: configuration["SeedUsers:ParticipantEmail"] ?? "participant@xyzevents.com",
            password: configuration["SeedUsers:ParticipantPassword"] ?? "Participant@123!",
            fullName: "Rahul Verma",
            department: "Engineering",
            jobTitle: "Software Engineer",
            role: AppRoles.Participant);

        await SeedCategoriesAsync(context, logger);
        await SeedSampleEventsAsync(context, organiserUser ?? adminUser, logger);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
                logger.LogInformation("Seeded role: {Role}", roleName);
            }
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger,
        string email,
        string password,
        string fullName,
        string department,
        string jobTitle,
        string role)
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
                Department = department,
                JobTitle = jobTitle,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Failed to seed user {Email}: {Errors}", email, errors);
                return null;
            }

            logger.LogInformation("Seeded user {Email} with role {Role}", email, role);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedCategoriesAsync(AppDbContext context, ILogger logger)
    {
        var defaultCategories = new List<EventCategory>
        {
            new() { Name = "Conference", Slug = "conference", Description = "Large-scale industry summits, keynotes, and multi-track talks." },
            new() { Name = "Training", Slug = "training", Description = "Structured instructor-led upskilling and certification bootcamps." },
            new() { Name = "Workshop", Slug = "workshop", Description = "Hands-on collaborative sessions with practical exercises." },
            new() { Name = "Webinar", Slug = "webinar", Description = "Live virtual presentations and interactive Q&A broadcasts." },
            new() { Name = "Hackathon", Slug = "hackathon", Description = "Time-boxed innovation sprints and team engineering challenges." },
            new() { Name = "Cultural", Slug = "cultural", Description = "Company celebrations, annual galas, and community showcases." }
        };

        var existingSlugs = await context.EventCategories
            .Select(c => c.Slug)
            .ToListAsync();

        var missing = defaultCategories
            .Where(c => !existingSlugs.Contains(c.Slug))
            .ToList();

        if (missing.Count > 0)
        {
            await context.EventCategories.AddRangeAsync(missing);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} event categories", missing.Count);
        }
    }

    private static async Task SeedSampleEventsAsync(
        AppDbContext context,
        ApplicationUser? organiser,
        ILogger logger)
    {
        if (organiser is null || await context.Events.AnyAsync())
        {
            return;
        }

        var categories = await context.EventCategories.ToDictionaryAsync(c => c.Slug);
        var now = DateTime.UtcNow;

        var sampleEvents = new List<Event>
        {
            new()
            {
                Title = "Aayojan Cloud & AI Summit 2026",
                Description = "Annual flagship conference exploring .NET cloud-native architectures, Azure AI services, and enterprise engineering.",
                Location = "XYZ Convention Centre, Bengaluru",
                IsVirtual = false,
                StartDateUtc = now.AddDays(14),
                EndDateUtc = now.AddDays(14).AddHours(8),
                Capacity = 120,
                Status = EventStatus.Published,
                CategoryId = categories["conference"].Id,
                OrganiserId = organiser.Id,
                CreatedAtUtc = now
            },
            new()
            {
                Title = "Clean Architecture in .NET Hands-On Workshop",
                Description = "Practical deep-dive into Domain-Driven Design, EF Core performance, and automated testing with xUnit.",
                Location = "Microsoft Teams Live",
                IsVirtual = true,
                StartDateUtc = now.AddDays(7),
                EndDateUtc = now.AddDays(7).AddHours(4),
                Capacity = 40,
                Status = EventStatus.Published,
                CategoryId = categories["workshop"].Id,
                OrganiserId = organiser.Id,
                CreatedAtUtc = now
            },
            new()
            {
                Title = "XYZ Winter Innovation Hackathon",
                Description = "24-hour cross-functional hackathon building internal productivity tools and AI copilots.",
                Location = "Innovation Hub, Hyderabad",
                IsVirtual = false,
                StartDateUtc = now.AddDays(21),
                EndDateUtc = now.AddDays(22),
                Capacity = 60,
                Status = EventStatus.Published,
                CategoryId = categories["hackathon"].Id,
                OrganiserId = organiser.Id,
                CreatedAtUtc = now
            }
        };

        await context.Events.AddRangeAsync(sampleEvents);
        await context.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} sample events", sampleEvents.Count);
    }
}
