using PJATK_APBD_Kol1_Gr17c_s34434.DTOs;
using PJATK_APBD_Kol1_Gr17c_s34434.Repositories;

namespace PJATK_APBD_Kol1_Gr17c_s34434.Services;

public class CustomerService(ICustomerRepository repository) : ICustomerService
{
    public async Task<IEnumerable<CustomersDto>> GetAllAsync(string? lastName)
    {
        return await repository.GetCustomersAsync(lastName);
    }

    public async Task<CustomersDto> AddCustomerWithRentalsAsync(CreateCustomerDto dto)
    {
        // Tutaj można dodać dodatkową logikę biznesową przed zapisem
        return await repository.AddCustomerWithRentalsAsync(dto);
    }
    
    //PUT
    public async Task<bool> UpdateCustomerAsync(string pesel, UpdateCustomerDto dto)
    {
        return await repository.UpdateCustomerAsync(pesel, dto);
    }

    public async Task<bool> DeleteCustomerAsync(string pesel)
    {
        return await repository.DeleteCustomerAsync(pesel);
    }
}