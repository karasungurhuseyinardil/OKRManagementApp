using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
            builder.Property(c => c.NormalizedName).IsRequired().HasMaxLength(150);
            builder.HasIndex(c => c.Name).IsUnique();
        }
    }
}
