namespace CondominioSaaS.Domain.Entities;

public class Morador
{
    public long Id { get; set; }
    public required string Nome { get; set; } = null!;
    public required string Celular { get; set; } = null!;
    public required string Email { get; set; } = null!;
    public bool IsProprietario { get; set; }
    public DateOnly DataEntrada { get; set; }
    public DateOnly? DataSaida { get; set; }
    public DateTime DataInclusao { get; set; }
    public DateTime? DataAlteracao { get; set; }
    public long ImovelId { get; set; }
    public virtual Imovel? Imovel { get; set; } = null!;
    public long TenancyId { get; set; }
    public virtual Tenancy? Tenancy { get; set; }

    public Morador(){}

    public Morador(string nome, string celular, string email, long imovelId, long tenancyId,
                   DateOnly dataEntrada, bool isProprietario = false)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("Nome é obrigatório.");
        if (!email.Contains("@"))
            throw new ArgumentException("E-mail inválido.");
        if (imovelId <= 0)
            throw new ArgumentException("Imóvel inválido.");
        if (tenancyId <= 0)
            throw new ArgumentException("Tenancy inválida.");

        Nome = nome;
        Celular = celular;
        Email = email;
        ImovelId = imovelId;
        TenancyId = tenancyId;
        IsProprietario = isProprietario;
        DataEntrada = dataEntrada;
        DataInclusao = DateTime.Now;
        Imovel = null!;
        Tenancy = null!;
    }

    public void AlterarEmail(string novoEmail)
    {
        if (string.IsNullOrWhiteSpace(novoEmail))
            throw new ArgumentException("O e-mail não pode ser nulo ou vazio.");

        if (!novoEmail.Contains("@"))
            throw new ArgumentException("E-mail inválido.");

        Email = novoEmail;
        DataAlteracao = DateTime.Now;
    }

    public void DefinirDataSaida(DateOnly? dataSaida)
    {
        if (dataSaida.HasValue && dataSaida.Value < DataEntrada)
            throw new ArgumentException("Data de saída não pode ser anterior à data de entrada.");

        DataSaida = dataSaida;
        DataAlteracao = DateTime.Now;
    }

    public bool ValidarDatas()
    {
        return !(DataSaida.HasValue && DataSaida.Value < DataEntrada);
    }

    public bool EstaAtivo()
    {
        return !DataSaida.HasValue || DataSaida.Value >= DateOnly.FromDateTime(DateTime.Now);
    }

    public void AtualizarDados(string nome, string celular, long imovelId, bool isProprietario)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("Nome é obrigatório.");

        Nome = nome;
        Celular = celular;
        ImovelId = imovelId;
        IsProprietario = isProprietario;
        DataAlteracao = DateTime.Now;
    }
}