using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.Property(r => r.TokenHash).IsRequired().HasMaxLength(64);

            // Every lookup is by hash, and two rows must never share one.
            builder.HasIndex(r => r.TokenHash).IsUnique();

            builder.HasIndex(r => r.UserId);

            // Deleting an account ends its sessions with it.
            builder.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
