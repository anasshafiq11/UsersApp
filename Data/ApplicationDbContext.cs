using Users.API.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Users.API.Data;


public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, Microsoft.AspNetCore.Identity.IdentityRole<int>, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // DbSets

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();


    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); 

        // ApplicationUser 
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");

            entity.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.LastName).IsRequired().HasMaxLength(100);

            // One to one: User -> Profile
            entity.HasOne(u => u.Profile)
                  .WithOne(p => p.User)
                  .HasForeignKey<UserProfile>(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            // One user -> many UserRoles
            entity.HasMany(u => u.UserRoles)
                  .WithOne(ur => ur.User)
                  .HasForeignKey(ur => ur.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        //UserProfile
        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(p => p.ProfileId);
            entity.Property(p => p.Bio).HasMaxLength(1000);
            entity.Property(p => p.Address).HasMaxLength(500);
            entity.Property(p => p.PhoneNumber).HasMaxLength(20);
        });

        // Role 
        builder.Entity<Role>(entity =>
        {
            entity.ToTable("ApplicationRoles");
            entity.HasKey(r => r.RoleId);
            entity.HasIndex(r => r.RoleName).IsUnique();
            entity.Property(r => r.RoleName).IsRequired().HasMaxLength(100);
            entity.Property(r => r.Description).HasMaxLength(500);

            entity.HasMany(r => r.UserRoles)
                  .WithOne(ur => ur.Role)
                  .HasForeignKey(ur => ur.RoleId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // UserRole (junction) 
        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserApplicationRoles");
            entity.HasKey(ur => ur.UserRoleId);

            // Composite unique index prevents duplicate (user, role) assignments
            entity.HasIndex(ur => new { ur.UserId, ur.RoleId }).IsUnique();
        });
    }
}
