using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class UserInviteConfiguration : IEntityTypeConfiguration<UserInvite>
    {
        public void Configure(EntityTypeBuilder<UserInvite> builder)
        {
            builder.Property(i => i.Language).IsRequired().HasMaxLength(8);
            builder.Property(i => i.LastError).HasMaxLength(400);
            builder.Ignore(i => i.IsPending);

            builder.HasIndex(i => i.UserId).IsUnique();
            builder.HasIndex(i => new { i.SentDate, i.NextAttemptDate });

            // Deleting an account takes its invitation with it.
            builder.HasOne(i => i.User)
                .WithMany()
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
