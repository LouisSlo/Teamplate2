using Microsoft.AspNetCore.Mvc;
using PJATK_APBD_Kol1_Gr17c_s34434.DTOs;
using PJATK_APBD_Kol1_Gr17c_s34434.Services;

namespace PJATK_APBD_Kol1_Gr17c_s34434.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(ICustomerService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? lastName)
    {
        var customers = await service.GetAllAsync(lastName);
        return Ok(customers);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateCustomerDto dto)
    {
        try 
        {
            var result = await service.AddCustomerWithRentalsAsync(dto);
            return Created($"/api/customers/{result.Pesel}", result);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
    
    [HttpPut("{pesel}")]
    public async Task<IActionResult> UpdateAsync(string pesel, [FromBody] UpdateCustomerDto dto)
    {
        try
        {
            var isUpdated = await service.UpdateCustomerAsync(pesel, dto);
            
            if (!isUpdated)
            {
                // Jeśli serwis zwrócił false, klient o tym numerze PESEL nie istnieje
                return NotFound($"Nie znaleziono klienta o numerze PESEL: {pesel}");
            }

            // Standardowy kod odpowiedzi dla pomyślnego PUT to 204 No Content
            return NoContent(); 
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

    [HttpDelete("{pesel}")]
    public async Task<IActionResult> DeleteAsync(string pesel)
    {
        try
        {
            var isDeleted = await service.DeleteCustomerAsync(pesel);
            
            if (!isDeleted)
            {
                return NotFound($"Nie znaleziono klienta o numerze PESEL: {pesel}");
            }

            // Standardowy kod odpowiedzi dla pomyślnego DELETE to 204 No Content
            return NoContent();
        }
        catch (Exception ex) when (ex.Message.Contains("aktualnie trwające wypożyczenia"))
        {
            // Przechwytujemy nasz specyficzny błąd biznesowy z Repozytorium
            // 409 Conflict to idealny kod HTTP, gdy nie możemy czegoś usunąć z powodu powiązań
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, "Wystąpił nieoczekiwany błąd serwera.");
        }
    }
}