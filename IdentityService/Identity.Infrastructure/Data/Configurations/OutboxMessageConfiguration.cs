using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Data.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", "dbo");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.MessageType).HasMaxLength(200).IsRequired();
        builder.Property(message => message.Payload).IsRequired();
        builder.Property(message => message.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(message => message.ProcessedAtUtc).HasColumnType("datetime2");
        builder.Property(message => message.NextAttemptAtUtc).HasColumnType("datetime2");
        builder.Property(message => message.LeaseToken).HasMaxLength(36);
        builder.Property(message => message.LeaseUntilUtc).HasColumnType("datetime2");
        builder.Property(message => message.LastErrorType).HasMaxLength(200);
        builder.HasIndex(message => new { message.ProcessedAtUtc, message.NextAttemptAtUtc, message.CreatedAtUtc });
        builder.HasOne(message => message.Tenancy)
            .WithMany()
            .HasForeignKey(message => message.TenancyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
