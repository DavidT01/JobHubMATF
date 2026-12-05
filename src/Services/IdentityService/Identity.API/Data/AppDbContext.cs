using Identity.API.Models;
using Identity.API.Data.Outbox;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Data
{

    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<UserNotification> Notifications => Set<UserNotification>();
        public DbSet<ProfileProvisioningOutboxMessage> ProfileProvisioningOutbox =>
            Set<ProfileProvisioningOutboxMessage>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UserNotification>(entity =>
            {
                entity.HasKey(n => n.Id);
                entity.Property(n => n.UserId).HasMaxLength(450).IsRequired();
                entity.Property(n => n.Title).HasMaxLength(200).IsRequired();
                entity.Property(n => n.Message).HasMaxLength(1000).IsRequired();
                entity.HasIndex(n => new { n.UserId, n.IsRead });
            });

            builder.Entity<ProfileProvisioningOutboxMessage>(entity =>
            {
                entity.ToTable("ProfileProvisioningOutbox");
                entity.HasKey(message => message.Id);
                entity.Property(message => message.UserId).HasMaxLength(450).IsRequired();
                entity.Property(message => message.EventType).HasMaxLength(100).IsRequired();
                entity.Property(message => message.Payload).IsRequired();
                entity.HasIndex(message => new { message.PublishedAtUtc, message.NextAttemptAtUtc });
            });
        }
    }
}