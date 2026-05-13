using PJATK_APBD_Kol1_Gr17c_s34434.DTOs;

namespace PJATK_APBD_Kol1_Gr17c_s34434.Repositories;

public interface ICustomerRepository
{
    Task<IEnumerable<CustomersDto>> GetCustomersAsync(string? lastName);
    Task<CustomersDto> AddCustomerWithRentalsAsync(CreateCustomerDto dto);
    
    
    //PUT
    Task<bool> UpdateCustomerAsync(string pesel, UpdateCustomerDto dto);
    Task<bool> DeleteCustomerAsync(string pesel);
}