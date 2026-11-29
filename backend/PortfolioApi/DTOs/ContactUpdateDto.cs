namespace PortfolioApi.DTOs;
public class ContactUpdateDto
{
    public string Naam { get; set; } = string.Empty;
    public string Emailadres { get; set; } = string.Empty;
    public string Bericht { get; set; } = string.Empty;
    public bool Gelezen { get; set; }
}
