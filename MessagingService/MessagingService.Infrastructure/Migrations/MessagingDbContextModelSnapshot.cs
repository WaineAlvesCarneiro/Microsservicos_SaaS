using MessagingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

#nullable disable

namespace MessagingService.Infrastructure.Migrations;

[DbContext(typeof(MessagingDbContext))]
partial class MessagingDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "11.0.0")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);

        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

        modelBuilder.Entity("MessagingService.Domain.Entities.NotificationLog", entity =>
        {
            entity.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uniqueidentifier")
                .HasDefaultValueSql("NEWSEQUENTIALID()");

            entity.Property<DateTime?>("CompletedAtUtc")
                .HasColumnType("datetime2");

            entity.Property<DateTime>("CreatedAtUtc")
                .HasColumnType("datetime2");

            entity.Property<string>("FailureCode")
                .HasMaxLength(100)
                .HasColumnType("nvarchar(100)");

            entity.Property<Guid>("MessageId")
                .HasColumnType("uniqueidentifier");

            entity.Property<long?>("TenancyId")
                .HasColumnType("bigint");

            entity.Property<int>("Status")
                .HasColumnType("int");

            entity.Property<int>("Type")
                .HasColumnType("int");

            entity.HasKey("Id");
            entity.HasIndex("MessageId").IsUnique();
            entity.ToTable("NotificationLogs", "dbo");
        });

#pragma warning restore 612, 618
    }
}
