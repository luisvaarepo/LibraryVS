using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Data
{
    /// <summary>
    /// Central Entity Framework database context that maps library data and Identity data to SQLite tables.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        /// <summary>
        /// Creates a new database context instance.
        /// </summary>
        /// <param name="options">Configured EF Core options such as provider and connection string.</param>
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        /// <summary>
        /// Audit records for sensitive librarian actions.
        /// </summary>
        public DbSet<AdminAudit> AdminAudits { get; set; } = default!;

        /// <summary>
        /// Catalog of book titles.
        /// </summary>
        public DbSet<Book> Books { get; set; } = default!;

        /// <summary>
        /// Physical copies for each book title.
        /// </summary>
        public DbSet<BookCopy> BookCopies { get; set; } = default!;

        /// <summary>
        /// Checkout and return transactions.
        /// </summary>
        public DbSet<BookLoan> BookLoans { get; set; } = default!;

        /// <summary>
        /// Configures relationships, filters, and indexes used by the application.
        /// </summary>
        /// <param name="builder">EF model builder used to define entity mappings.</param>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Global query filter to exclude soft-deleted users and catalog items from queries by default.
            builder.Entity<ApplicationUser>().HasQueryFilter(u => !u.IsDeleted);
            builder.Entity<Book>().HasQueryFilter(b => !b.IsDeleted);
            builder.Entity<BookCopy>().HasQueryFilter(c => !c.IsDeleted);

            builder.Entity<Book>()
                .HasMany(b => b.Copies)
                .WithOne(c => c.Book)
                .HasForeignKey(c => c.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BookCopy>()
                .HasMany(c => c.Loans)
                .WithOne(l => l.BookCopy)
                .HasForeignKey(l => l.BookCopyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BookLoan>()
                .HasOne(l => l.Book)
                .WithMany()
                .HasForeignKey(l => l.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BookLoan>()
                .HasOne(l => l.Patron)
                .WithMany()
                .HasForeignKey(l => l.PatronId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BookLoan>()
                .HasOne(l => l.CheckedOutByUser)
                .WithMany()
                .HasForeignKey(l => l.CheckedOutByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BookLoan>()
                .HasOne(l => l.ReturnedByUser)
                .WithMany()
                .HasForeignKey(l => l.ReturnedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Book>()
                .HasIndex(b => b.Isbn)
                .IsUnique();

            builder.Entity<BookLoan>()
                .HasIndex(l => l.BookCopyId)
                .IsUnique()
                .HasFilter("ReturnedAtUtc IS NULL");

            builder.Entity<BookLoan>()
                .HasIndex(l => new { l.PatronId, l.BookId })
                .IsUnique()
                .HasFilter("ReturnedAtUtc IS NULL");

            builder.Entity<BookLoan>()
                .HasIndex(l => new { l.BookId, l.CheckedOutAtUtc });

            builder.Entity<BookLoan>()
                .HasIndex(l => new { l.BookCopyId, l.CheckedOutAtUtc });
        }
    }
}
