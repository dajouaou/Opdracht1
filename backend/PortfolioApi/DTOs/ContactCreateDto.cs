namespace PortfolioApi.DTOs;

// Wat de frontend stuurt bij een nieuw bericht
public class ContactCreateDto
{
    public string Naam { get; set; } = string.Empty;
    public string Emailadres { get; set; } = string.Empty;
    public string Bericht { get; set; } = string.Empty;
}