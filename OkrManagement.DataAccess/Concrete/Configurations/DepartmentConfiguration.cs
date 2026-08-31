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
            builder.HasIndex(d => d.Name).IsUnique();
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
