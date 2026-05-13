using PJATK_APBD_Kol1_Gr17c_s34434.DTOs;

namespace PJATK_APBD_Kol1_Gr17c_s34434.Services;

public interface ICustomerService
{
    Task<IEnumerable<CustomersDto>> GetAllAsync(string? lastName);
    Task<CustomersDto> AddCustomerWithRentalsAsync(CreateCustomerDto dto);
    
    //PUT
    Task<bool> UpdateCustomerAsync(string pesel, UpdateCustomerDto dto);
    Task<bool> DeleteCustomerAsync(string pesel);
}