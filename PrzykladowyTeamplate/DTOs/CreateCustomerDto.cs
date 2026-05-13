namespace PJATK_APBD_Kol1_Gr17c_s34434.DTOs;

public class CreateCustomerDto
{
    public string Pesel { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Phone { get; set; }
    public IEnumerable<RentalsDto> Rentals { get; set; }
}