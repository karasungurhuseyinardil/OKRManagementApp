using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.EmailAddress).IsRequired().HasMaxLength(256);
            builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(256);
            builder.Property(u => u.SecurityStamp).IsRequired().HasMaxLength(64);
            builder.Property(u => u.NormalizedSearch).IsRequired().HasMaxLength(512);

            // Enforced by the database, not just by the duplicate check in UserManager:
            // that check alone loses a race between two concurrent registrations.
            builder.HasIndex(u => u.EmailAddress).IsUnique();

            // Restrict: a company is never removed with its people still in it.
            builder.HasOne(u => u.Company)
                .WithMany()
                .HasForeignKey(u => u.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(u => u.Departments)
                .WithMany(d => d.Users)
                .HasForeignKey(u => u.DepartmentID)
                .OnDelete(DeleteBehavior.SetNull);

            // Self-reference. Restrict: deleting a manager must not cascade
            // through the whole reporting tree.
            builder.HasOne(u => u.Manager)
                .WithMany()
                .HasForeignKey(u => u.ManagerID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
