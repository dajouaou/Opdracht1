using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Services;
using PortfolioApi.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly ContactService _service;

    public ContactController(ContactService service)
    {
        _service = service;
    }

    // alleen voor beheerders get
    [HttpGet]
    [Authorize(Roles = "Editor,Admin")]
    public async Task<ActionResult<List<ContactDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    // get
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Editor,Admin")]
    public async Task<ActionResult<ContactDto>> GetById(int id)
    {
        var contact = await _service.GetByIdAsync(id);
        return contact is null ? NotFound() : Ok(contact);
    }

    // contactformulier 
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<ContactDto>> Create(ContactCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Naam) ||
            string.IsNullOrWhiteSpace(dto.Emailadres) ||
            string.IsNullOrWhiteSpace(dto.Bericht))
        {
            return BadRequest("Naam, e-mailadres en bericht zijn verplicht.");
        }

        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // update
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Editor,Admin")]
    public async Task<IActionResult> Update(int id, ContactUpdateDto dto)
    {
        var ok = await _service.UpdateAsync(id, dto);
        return ok ? NoContent() : NotFound();
    }

    // delete
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Editor,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _service.DeleteAsync(id);
        return ok ? NoContent() : NotFound();
    }
}
