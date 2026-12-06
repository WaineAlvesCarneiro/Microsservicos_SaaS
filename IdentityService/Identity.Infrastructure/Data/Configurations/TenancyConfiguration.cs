using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Data.Configurations;

public class TenancyConfiguration : IEntityTypeConfiguration<Tenancy>
{
    public void Configure(EntityTypeBuilder<Tenancy> builder)
    {
        builder.ToTable("Tenancy", "dbo");
        builder.HasKey(i => i.Id);

        builder.Property(u => u.Ativo)
            .HasDefaultValue(TipoTenancyAtivo.Ativo)
            .HasSentinel((TipoTenancyAtivo)(-1))
            .IsRequired();

        builder.Property(e => e.RazaoSocial)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Fantasia)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Cnpj)
            .HasMaxLength(18)
            .IsRequired();

        builder.Property(u => u.TipoTenancy)
            .HasSentinel((TipoDeTenancy)(-1))
            .IsRequired();

        builder.Property(m => m.Nome)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(m => m.Celular)
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(m => m.Telefone)
            .HasMaxLength(15);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(m => m.SmtpPassword)
            .HasMaxLength(2048);

        builder.Property(m => m.SmtpHost)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(m => m.SmtpPort)
            .IsRequired();

        builder.Property(m => m.SmtpEnableSsl)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(p => p.Cep)
            .HasMaxLength(14)
            .IsRequired();

        builder.Property(p => p.Uf)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.Cidade)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.Endereco)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.Complemento)
            .HasMaxLength(255);

        builder.Property(u => u.DataInclusao)
            .IsRequired();

        builder.Property(u => u.DataAlteracao);
    }
}