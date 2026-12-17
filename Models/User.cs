namespace Ketemu.Models;

public class User
{
    public int Id { get; set; }
    public string Nrp { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? Phone { get; set; }
    public string Role { get; set; } = "student";
    public DateTime CreatedAt { get; set; }

    public bool IsAdmin => Role == "admin";

    public string Joined => Ketemu.Helpers.Fmt.Date(DateOnly.FromDateTime(CreatedAt));

    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? FullName;

    /// <summary>Short value taken from the password hash. Changes when the password changes, so old cookies stop working.</summary>
    public string Stamp => PasswordHash.Length >= 12 ? PasswordHash[^12..] : PasswordHash;
}
