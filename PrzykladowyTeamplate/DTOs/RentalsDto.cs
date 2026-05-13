namespace PJATK_APBD_Kol1_Gr17c_s34434.DTOs;

public class RentalsDto
{
    public int? Id { get; set; } // Opcjonalne dla POST
    public int CarId { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}