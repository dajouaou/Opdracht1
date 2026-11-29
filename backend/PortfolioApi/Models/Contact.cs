namespace PortfolioApi.Models;

public class Contact
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public string Emailadres { get; set; } = string.Empty;
    public string Bericht { get; set; } = string.Empty;
    public DateTime VerzondenOp { get; set; } = DateTime.UtcNow;
    public bool Gelezen { get; set; } = false;
}
