using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
    {
        public void Configure(EntityTypeBuilder<Department> builder)
        {
            builder.Property(d => d.Name).IsRequired().HasMaxLength(150);
            builder.Property(d => d.NormalizedName).IsRequired().HasMaxLength(150);
            // Unique within a company: two companies may both have "Finance".
            builder.HasIndex(d => new { d.CompanyId, d.Name }).IsUnique();

            // Restrict: a company is never removed with its people still in it.
            builder.HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class StatusConfiguration : IEntityTypeConfiguration<Status>
    {
        public void Configure(EntityTypeBuilder<Status> builder)
        {
            builder.Property(s => s.StatusName).IsRequired().HasMaxLength(64);
        }
    }
}
