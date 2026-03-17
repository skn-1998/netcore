using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Diary> Diaries => Set<Diary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Diary>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(d => d.Title).IsRequired().HasMaxLength(200);
            entity.Property(d => d.Body).IsRequired();
            entity.Property(d => d.ImageUrl).IsRequired();
            entity.Property(d => d.ImageKey).IsRequired();
            entity.Property(d => d.CreatedAt)
                  .IsRequired()
                  .HasDefaultValueSql("now()");
        });
    }
}
