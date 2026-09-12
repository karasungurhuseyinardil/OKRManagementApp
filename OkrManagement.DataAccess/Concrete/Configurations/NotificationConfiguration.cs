using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.Property(n => n.Message).IsRequired().HasMaxLength(500);
            builder.Property(n => n.MessageKey).HasMaxLength(100);
            builder.Property(n => n.MessageArgs).HasMaxLength(1000);
            builder.Property(n => n.Link).HasMaxLength(200);

            // Every read is "this user's notifications, newest first".
            builder.HasIndex(n => new { n.UserId, n.IsRead });

            // Deleting a user takes their notifications with them: they are
            // addressed to that person and mean nothing without them.
            builder.HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
