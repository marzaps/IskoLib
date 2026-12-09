using IskoLib.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}
    
    public DbSet<LibraryVisit> LibraryVisits => Set<LibraryVisit>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Borrowing> Borrowings => Set<Borrowing>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // required for Identity tables

        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.StudentNumber)
            .IsUnique();

        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.LibraryId)
            .IsUnique();

        // At most one open visit per user
        builder.Entity<LibraryVisit>()
            .HasIndex(v => v.UserId)
            .HasFilter("\"TimeOut\" IS NULL")
            .IsUnique();

        builder.Entity<Book>()
            .HasIndex(b => b.Isbn)
            .IsUnique();

        // At most one unreturned copy of the same ISBN per user
        builder.Entity<Borrowing>()
            .HasIndex(b => new { b.UserId, b.Isbn })
            .HasFilter("\"ReturnedAt\" IS NULL")
            .IsUnique();

        // Keep borrowing history: a catalog book with records cannot be deleted
        builder.Entity<Borrowing>()
            .HasOne(b => b.Book)
            .WithMany()
            .HasForeignKey(b => b.BookId)
            .OnDelete(DeleteBehavior.Restrict);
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