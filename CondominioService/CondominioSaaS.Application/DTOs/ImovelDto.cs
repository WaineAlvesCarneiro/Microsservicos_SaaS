namespace CondominioSaaS.Application.DTOs;

public record ImovelDto
{
    public long Id { get; set; }
    public required string Bloco { get; set; }
    public required string Apartamento { get; set; }
    public required string BoxGaragem { get; set; }
    public long TenancyId { get; set; }
    public TenancyDto? TenancyDto { get; set; }

    public ICollection<MoradorDto> MoradoresDto { get; set; } = [];
}
