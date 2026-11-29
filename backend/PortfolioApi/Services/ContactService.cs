using Microsoft.EntityFrameworkCore;
using PortfolioApi.DTOs;
using PortfolioApi.Data;
using PortfolioApi.Models;

namespace PortfolioApi.Services;

public class ContactService
{
    private readonly PortfolioDbContext _context;

    public ContactService(PortfolioDbContext context)
    {
        _context = context;
    }

    public async Task<List<ContactDto>> GetAllAsync()
    {
        return await _context.Contacts
            .AsNoTracking()
            .OrderByDescending(c => c.VerzondenOp)
            .Select(c => new ContactDto
            {
                Id = c.Id,
                Naam = c.Naam,
                Emailadres = c.Emailadres,
                Bericht = c.Bericht,
                VerzondenOp = c.VerzondenOp,
                Gelezen = c.Gelezen
            })
            .ToListAsync();
    }

    public async Task<ContactDto?> GetByIdAsync(int id)
    {
        var c = await _context.Contacts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c is null ? null : Map(c);
    }

    public async Task<ContactDto> CreateAsync(ContactCreateDto dto)
    {
        var contact = new Contact
        {
            Naam = dto.Naam.Trim(),
            Emailadres = dto.Emailadres.Trim(),
            Bericht = dto.Bericht.Trim(),
            VerzondenOp = DateTime.UtcNow,
            Gelezen = false
        };

        _context.Contacts.Add(contact);
        await _context.SaveChangesAsync();

        return Map(contact);
    }

    public async Task<bool> UpdateAsync(int id, ContactUpdateDto dto)
    {
        var contact = await _context.Contacts.FindAsync(id);
        if (contact is null) return false;

        contact.Naam = dto.Naam.Trim();
        contact.Emailadres = dto.Emailadres.Trim();
        contact.Bericht = dto.Bericht.Trim();
        contact.Gelezen = dto.Gelezen;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var contact = await _context.Contacts.FindAsync(id);
        if (contact is null) return false;

        _context.Contacts.Remove(contact);
        await _context.SaveChangesAsync();
        return true;
    }

    private static ContactDto Map(Contact c) => new()
    {
        Id = c.Id,
        Naam = c.Naam,
        Emailadres = c.Emailadres,
        Bericht = c.Bericht,
        VerzondenOp = c.VerzondenOp,
        Gelezen = c.Gelezen
    };
}
