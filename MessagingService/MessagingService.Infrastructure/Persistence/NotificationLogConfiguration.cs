using MessagingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessagingService.Infrastructure.Persistence;

public sealed class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    public void Configure(EntityTypeBuilder<NotificationLog> builder)
    {
        builder.ToTable("NotificationLogs", "dbo");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(log => log.MessageId).IsRequired();
        builder.HasIndex(log => log.MessageId).IsUnique();
        builder.Property(log => log.TenancyId).HasColumnType("bigint");
        builder.Property(log => log.Type).IsRequired();
        builder.Property(log => log.Status).IsRequired();
        builder.Property(log => log.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(log => log.CompletedAtUtc).HasColumnType("datetime2");
        builder.Property(log => log.FailureCode).HasMaxLength(100);
    }
}
