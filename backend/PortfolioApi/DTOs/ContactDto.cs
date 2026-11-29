namespace PortfolioApi.DTOs;

// Wat de API teruggeeft
public class ContactDto
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public string Emailadres { get; set; } = string.Empty;
    public string Bericht { get; set; } = string.Empty;
    public DateTime VerzondenOp { get; set; }
    public bool Gelezen { get; set; }
}