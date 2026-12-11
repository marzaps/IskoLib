using IskoLib.Models;
using Microsoft.AspNetCore.Identity;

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

        // 2. Create the starter admin only if there is no admin at all
        var admins = await userManager.GetUsersInRoleAsync("Admin");
        if (admins.Count == 0)
        {
            var adminEmail = "admin@iskolib.test";
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Library Admin",
                StudentNumber = "ADMIN",
                YearLevel = "N/A",
                College = "N/A",
                Program = "N/A",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "Admin123!");

            // 3. Give the account the Admin role
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }

    public static async Task SeedBooksAsync(AppDbContext context)
    {
        
        if (!context.Books.Any())
        {
            var books = new List<Book>
            {
                new Book { Title = "The Great Gatsby", Author = "F. Scott Fitzgerald", Isbn = "9780743273565", AvailableCopies = 5 },
                new Book { Title = "To Kill a Mockingbird", Author = "Harper Lee", Isbn = "9780060935467", AvailableCopies = 3 },
                new Book { Title = "1984", Author = "George Orwell", Isbn = "9780451524935", AvailableCopies = 4 },
                new Book { Title = "Pride and Prejudice", Author = "Jane Austen", Isbn = "9780141439518", AvailableCopies = 2 },
                new Book { Title = "The Catcher in the Rye", Author = "J.D. Salinger", Isbn = "9780316769488", AvailableCopies = 6 }
            };

            context.Books.AddRange(books);
            await context.SaveChangesAsync();
        }
    }
}