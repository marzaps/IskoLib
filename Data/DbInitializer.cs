using IskoLib.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Data;

public static class DbInitializer
{
    public static async Task SeedAdminAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Create the "Admin" role if it doesn't exist yet
        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            await roleManager.CreateAsync(new IdentityRole("Admin"));
        }

        // 2. Create the admin account only if no admin exists yet
        var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");

        if (existingAdmins.Count == 0)
        {
            var adminEmail = "admin@iskolib.test";

            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Library Admin",
                StudentNumber = "ADMIN",
                LibraryId = "ADMIN",
                YearLevel = "N/A",
                College = "N/A",
                Program = "N/A",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "IskoLibAdmin123!");

            // 3. Give the account the Admin role
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }

    // Sample books for testing. The ISBNs are made-up placeholders, not real ones.
    // Runs only when the Books table is empty, so it never duplicates or overwrites real data.
    public static async Task SeedBooksAsync(AppDbContext context)
    {
        if (await context.Books.AnyAsync())
            return;

        context.Books.AddRange(
            new Book { Title = "Clean Code", Author = "Robert C. Martin", Isbn = "9780000000001", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Title = "The Pragmatic Programmer", Author = "Andrew Hunt and David Thomas", Isbn = "9780000000002", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Introduction to Algorithms", Author = "Thomas H. Cormen", Isbn = "9780000000003", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Database System Concepts", Author = "Abraham Silberschatz", Isbn = "9780000000004", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Title = "Computer Networking: A Top-Down Approach", Author = "James F. Kurose", Isbn = "9780000000005", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Operating System Concepts", Author = "Abraham Silberschatz", Isbn = "9780000000006", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Discrete Mathematics and Its Applications", Author = "Kenneth H. Rosen", Isbn = "9780000000007", TotalCopies = 4, AvailableCopies = 4 },
            new Book { Title = "Principles of Accounting", Author = "Jerry J. Weygandt", Isbn = "9780000000008", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Title = "Noli Me Tangere", Author = "Jose Rizal", Isbn = "9780000000009", TotalCopies = 5, AvailableCopies = 5 },
            new Book { Title = "El Filibusterismo", Author = "Jose Rizal", Isbn = "9780000000010", TotalCopies = 5, AvailableCopies = 5 },
            new Book { Title = "Philippine History", Author = "Teodoro A. Agoncillo", Isbn = "9780000000011", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Title = "General Psychology", Author = "Saundra K. Ciccarelli", Isbn = "9780000000012", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Engineering Mechanics: Statics", Author = "Russell C. Hibbeler", Isbn = "9780000000013", TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Calculus: Early Transcendentals", Author = "James Stewart", Isbn = "9780000000014", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Title = "Research Methods in Education", Author = "Louis Cohen", Isbn = "9780000000015", TotalCopies = 2, AvailableCopies = 2 }
        );

        await context.SaveChangesAsync();
    }
}