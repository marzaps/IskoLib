using IskoLib.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

 public DbSet<Book> Books => Set<Book>();

public DbSet<Borrowing> Borrowings => Set<Borrowing>();
public DbSet<LibrarySettings> LibrarySettings => Set<LibrarySettings>();
public DbSet<CheckInPurpose> CheckInPurposes => Set<CheckInPurpose>();
public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // A book that has borrowing records cannot be deleted by accident
        builder.Entity<Borrowing>()
            .HasOne(b => b.Book)
            .WithMany()
            .HasForeignKey(b => b.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        // Messages that already exist start as "New"
        builder.Entity<ContactMessage>()
            .Property(m => m.Status)
            .HasDefaultValue("New");

    }

}