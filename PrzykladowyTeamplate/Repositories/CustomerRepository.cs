using Microsoft.Data.SqlClient;
using PJATK_APBD_Kol1_Gr17c_s34434.DTOs;

namespace PJATK_APBD_Kol1_Gr17c_s34434.Repositories;

public class CustomerRepository(IConfiguration configuration) : ICustomerRepository
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")!;

    public async Task<IEnumerable<CustomersDto>> GetCustomersAsync(string? lastName)
    {
        var customers = new Dictionary<string, CustomersDto>();
        
        using var conn = new SqlConnection(_connectionString);
        var cmd = new SqlCommand(@"
            SELECT c.Pesel, c.FirstName, c.LastName, c.Phone, 
                   r.RentalId, r.CarId, r.StartDateTime, r.EndDateTime
            FROM Customer c
            LEFT JOIN Rental r ON c.Pesel = r.CustomerPesel
            WHERE (@LastName IS NULL OR c.LastName = @LastName)", conn);
        
        cmd.Parameters.AddWithValue("@LastName", (object?)lastName ?? DBNull.Value);
        
        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            var pesel = reader["Pesel"].ToString()!;
            if (!customers.TryGetValue(pesel, out var customer))
            {
                customer = new CustomersDto
                {
                    Pesel = pesel,
                    FirstName = reader["FirstName"].ToString()!,
                    LastName = reader["LastName"].ToString()!,
                    Phone = reader["Phone"]?.ToString(),
                    Rentals = new List<RentalsDto>()
                };
                customers.Add(pesel, customer);
            }

            if (reader["RentalId"] != DBNull.Value)
            {
                ((List<RentalsDto>)customer.Rentals).Add(new RentalsDto
                {
                    Id = (int)reader["RentalId"],
                    CarId = (int)reader["CarId"],
                    Start = (DateTime)reader["StartDateTime"],
                    End = (DateTime)reader["EndDateTime"]
                });
            }
        }
        return customers.Values;
    }

    public async Task<CustomersDto> AddCustomerWithRentalsAsync(CreateCustomerDto dto)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        using var transaction = conn.BeginTransaction();

        try
        {
            // 1. Sprawdź czy klient istnieje
            var checkCmd = new SqlCommand("SELECT COUNT(1) FROM Customer WHERE Pesel = @Pesel", conn, transaction);
            checkCmd.Parameters.AddWithValue("@Pesel", dto.Pesel);
            if ((int)(await checkCmd.ExecuteScalarAsync() ?? 0) > 0)
                throw new Exception("Klient o podanym PESEL już istnieje.");

            // 2. Dodaj klienta
            var insCustCmd = new SqlCommand(@"
                INSERT INTO Customer (Pesel, FirstName, LastName, Phone) 
                VALUES (@Pesel, @FN, @LN, @PH)", conn, transaction);
            insCustCmd.Parameters.AddWithValue("@Pesel", dto.Pesel);
            insCustCmd.Parameters.AddWithValue("@FN", dto.FirstName);
            insCustCmd.Parameters.AddWithValue("@LN", dto.LastName);
            insCustCmd.Parameters.AddWithValue("@PH", dto.Phone);
            await insCustCmd.ExecuteNonQueryAsync();

            // 3. Dodaj wypożyczenia
            foreach (var rental in dto.Rentals)
            {
                // Sprawdź czy samochód istnieje
                var checkCarCmd = new SqlCommand("SELECT COUNT(1) FROM Car WHERE Id = @Id", conn, transaction);
                checkCarCmd.Parameters.AddWithValue("@Id", rental.CarId);
                if ((int)(await checkCarCmd.ExecuteScalarAsync() ?? 0) == 0)
                    throw new Exception($"Samochód o ID {rental.CarId} nie istnieje.");

                var insRentCmd = new SqlCommand(@"
                    INSERT INTO Rental (CarId, CustomerPesel, StartDateTime, EndDateTime) 
                    VALUES (@CarId, @Pesel, @Start, @End)", conn, transaction);
                insRentCmd.Parameters.AddWithValue("@CarId", rental.CarId);
                insRentCmd.Parameters.AddWithValue("@Pesel", dto.Pesel);
                insRentCmd.Parameters.AddWithValue("@Start", rental.Start);
                insRentCmd.Parameters.AddWithValue("@End", rental.End);
                await insRentCmd.ExecuteNonQueryAsync();
            }

            transaction.Commit();
            return new CustomersDto 
            { 
                Pesel = dto.Pesel, 
                FirstName = dto.FirstName, 
                LastName = dto.LastName, 
                Phone = dto.Phone, 
                Rentals = dto.Rentals 
            };
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
    public async Task<bool> UpdateCustomerAsync(string pesel, UpdateCustomerDto dto)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        // Proste zapytanie UPDATE. Wykonujemy je i sprawdzamy, ile wierszy zostało zmienionych.
        var cmd = new SqlCommand(@"
            UPDATE Customer 
            SET FirstName = @FN, LastName = @LN, Phone = @PH 
            WHERE Pesel = @Pesel", conn);
            
        cmd.Parameters.AddWithValue("@Pesel", pesel);
        cmd.Parameters.AddWithValue("@FN", dto.FirstName);
        cmd.Parameters.AddWithValue("@LN", dto.LastName);
        cmd.Parameters.AddWithValue("@PH", dto.Phone ?? (object)DBNull.Value);

        var affectedRows = await cmd.ExecuteNonQueryAsync();
        
        // Jeśli affectedRows wynosi 0, oznacza to, że nie było takiego PESELu w bazie.
        return affectedRows > 0;
    }

    public async Task<bool> DeleteCustomerAsync(string pesel)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        // MOŻLIWOŚĆ 1: Sprawdzamy czy klient w ogóle istnieje
        var checkCustomerCmd = new SqlCommand("SELECT COUNT(1) FROM Customer WHERE Pesel = @Pesel", conn);
        checkCustomerCmd.Parameters.AddWithValue("@Pesel", pesel);
        if ((int)(await checkCustomerCmd.ExecuteScalarAsync() ?? 0) == 0)
        {
            return false; // Klient nie istnieje, zwrócimy 404 w kontrolerze
        }

        // MOŻLIWOŚĆ 2: Reguła biznesowa - czy ma aktywne wypożyczenia? (Data zakończenia w przyszłości)
        var checkActiveRentalsCmd = new SqlCommand(@"
            SELECT COUNT(1) FROM Rental 
            WHERE CustomerPesel = @Pesel AND EndDateTime > GETDATE()", conn);
        checkActiveRentalsCmd.Parameters.AddWithValue("@Pesel", pesel);
        
        if ((int)(await checkActiveRentalsCmd.ExecuteScalarAsync() ?? 0) > 0)
        {
            // Zwracamy wyjątek, bo to błąd logiki biznesowej (klient nie oddał jeszcze auta!)
            throw new Exception("Nie można usunąć klienta, który posiada aktualnie trwające wypożyczenia.");
        }

        // Jeśli klient istnieje i oddał wszystkie auta, możemy go bezpiecznie usunąć.
        // Używamy TRANSAKCJI, bo musimy najpierw usunąć historię jego wypożyczeń (klucz obcy).
        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Usuwamy historię wypożyczeń (dzieci)
            var delRentalsCmd = new SqlCommand("DELETE FROM Rental WHERE CustomerPesel = @Pesel", conn, transaction);
            delRentalsCmd.Parameters.AddWithValue("@Pesel", pesel);
            await delRentalsCmd.ExecuteNonQueryAsync();

            // 2. Usuwamy klienta (rodzica)
            var delCustomerCmd = new SqlCommand("DELETE FROM Customer WHERE Pesel = @Pesel", conn, transaction);
            delCustomerCmd.Parameters.AddWithValue("@Pesel", pesel);
            await delCustomerCmd.ExecuteNonQueryAsync();

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}