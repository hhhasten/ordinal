using Microsoft.EntityFrameworkCore;
using Ordinal.Api.Entities;

namespace Ordinal.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Board> Boards { get; set; }
    public DbSet<Issue> Issues { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Board>(entity =>
        {
            entity
                .HasMany(p => p.Issues)
                .WithOne(i => i.Board)
                .HasForeignKey(i => i.BoardId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .Property(p => p.Title)
                .IsRequired()
                .HasMaxLength(100);
            entity
                .Property(p => p.Description)
                .HasMaxLength(200);
        });

        modelBuilder.Entity<Issue>(entity =>
        {
            entity
                .Property(i => i.Title)
                .IsRequired()
                .HasMaxLength(150);
            entity
                .Property(i => i.Status)
                .HasConversion<string>();
            entity
                .Property(i => i.Description)
                .HasMaxLength(200);
            entity
                .Property(i => i.Version)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .IsRowVersion();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity
                .HasMany(c => c.Boards)
                .WithOne(p => p.User)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("citext");

            entity.Property(u => u.Username)
                .IsRequired()
                .HasMaxLength(50)
                .HasColumnType("citext");

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.Username).IsUnique();
        });
    }
}
