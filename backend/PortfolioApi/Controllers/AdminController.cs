using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.DTOs;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")] // alleen Admin: zonder login 401 ingelogd zonder Admin 403
public class AdminController(UserManager<IdentityUser> userManager) : ControllerBase
{
    // deze rollen mag een Admin toekennen
    private static readonly string[] ToewijsbareRollen = ["Gast", "Editor"]; // rollen die admin mag geven

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var gebruikers = await userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var resultaat = new List<object>();
        foreach (var gebruiker in gebruikers)
        {
            var rollen = await userManager.GetRolesAsync(gebruiker);
            resultaat.Add(new { id = gebruiker.Id, email = gebruiker.Email, roles = rollen });
        }

        return Ok(resultaat);
    }

    [HttpPut("users/{id}/role")]
    public async Task<IActionResult> SetRole(string id, SetRoleDto dto)
    {
        // whitelist dus nooit de invoer van de client rechtstreeks als rol gebruiken
        var nieuweRol = ToewijsbareRollen.FirstOrDefault(r =>
            string.Equals(r, dto.Role, StringComparison.OrdinalIgnoreCase));

        if (nieuweRol is null)
        {
            return BadRequest(new
            {
                message = $"Ongeldige rol. Toegestaan: {string.Join(", ", ToewijsbareRollen)}."
            });
        }

        var gebruiker = await userManager.FindByIdAsync(id);
        if (gebruiker is null)
        {
            return NotFound(new { message = "Gebruiker niet gevonden." });
        }

        var huidigeRollen = await userManager.GetRolesAsync(gebruiker);

        // Admins wijzigen we niet (ook jezelf niet), zodat je nooit de laatste Admin kwijtraakt
        if (huidigeRollen.Contains("Admin"))
        {
            return BadRequest(new { message = "De rol van een Admin kan niet gewijzigd worden." });
        }

        // Eén rol per gebruiker: oude rol(len) vervangen door de nieuwe
        if (huidigeRollen.Count > 0)
        {
            var verwijderd = await userManager.RemoveFromRolesAsync(gebruiker, huidigeRollen);
            if (!verwijderd.Succeeded)
            {
                return StatusCode(500, verwijderd.Errors);
            }
        }

        var toegevoegd = await userManager.AddToRoleAsync(gebruiker, nieuweRol);
        if (!toegevoegd.Succeeded)
        {
            return StatusCode(500, toegevoegd.Errors);
        }

        // Maakt de bestaande cookie van deze gebruiker ongeldig: opnieuw inloggen is nodig
        await userManager.UpdateSecurityStampAsync(gebruiker);

        return Ok(new
        {
            message = $"Rol van {gebruiker.Email} is gewijzigd naar {nieuweRol}. De gebruiker moet opnieuw inloggen."
        });
    }
}
