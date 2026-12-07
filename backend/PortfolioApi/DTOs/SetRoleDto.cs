using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.DTOs;

public class SetRoleDto
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
