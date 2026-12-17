using System.ComponentModel.DataAnnotations;

namespace Ketemu.Models.ViewModels;

public static class Rules
{
    public const string NrpPattern = @"^[0-9]{10}$|^[A-Za-z0-9]{4,12}$";
    public const string NrpMessage = "An NRP is 10 digits, for example 5025231117.";
    public const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
    public const string EmailMessage = "That email address is missing something. Use the form name@example.com.";
    public const string PhonePattern = @"^[0-9+()\-\s]{6,20}$";
    public const string PhoneMessage = "Use digits only, for example 081234567890.";
    public const string ShortPassword = "At least 8 characters.";
    public const string Mismatch = "Passwords do not match.";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter the email you registered with.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Enter your password.")]
    public string? Password { get; set; }

    public string? Next { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Enter your NRP.")]
    [StringLength(12, ErrorMessage = "Keep the NRP under 12 characters.")]
    [RegularExpression(Rules.NrpPattern, ErrorMessage = Rules.NrpMessage)]
    public string? Nrp { get; set; }

    [Required(ErrorMessage = "Enter your full name.")]
    [StringLength(100, ErrorMessage = "Max 100 characters.")]
    public string? FullName { get; set; }

    [Required(ErrorMessage = "Enter an email address.")]
    [StringLength(120, ErrorMessage = "Max 120 characters.")]
    [RegularExpression(Rules.EmailPattern, ErrorMessage = Rules.EmailMessage)]
    public string? Email { get; set; }

    [StringLength(20, ErrorMessage = "Max 20 characters.")]
    [RegularExpression(Rules.PhonePattern, ErrorMessage = Rules.PhoneMessage)]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Choose a password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = Rules.ShortPassword)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Type the password again.")]
    [Compare(nameof(Password), ErrorMessage = Rules.Mismatch)]
    public string? Confirm { get; set; }
}

public class ProfileEditViewModel
{
    [Required(ErrorMessage = "Enter your NRP.")]
    [StringLength(12, ErrorMessage = "Keep the NRP under 12 characters.")]
    [RegularExpression(Rules.NrpPattern, ErrorMessage = Rules.NrpMessage)]
    public string? Nrp { get; set; }

    [Required(ErrorMessage = "Enter your full name.")]
    [StringLength(100, ErrorMessage = "Max 100 characters.")]
    public string? FullName { get; set; }

    [Required(ErrorMessage = "Enter an email address.")]
    [StringLength(120, ErrorMessage = "Max 120 characters.")]
    [RegularExpression(Rules.EmailPattern, ErrorMessage = Rules.EmailMessage)]
    public string? Email { get; set; }

    [StringLength(20, ErrorMessage = "Max 20 characters.")]
    [RegularExpression(Rules.PhonePattern, ErrorMessage = Rules.PhoneMessage)]
    public string? Phone { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Enter your current password.")]
    public string? Current { get; set; }

    [Required(ErrorMessage = "Choose a new password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = Rules.ShortPassword)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Type the new password again.")]
    [Compare(nameof(Password), ErrorMessage = Rules.Mismatch)]
    public string? Confirm { get; set; }
}

public class DeleteAccountViewModel
{
    [Required(ErrorMessage = "Enter your password to confirm.")]
    public string? Password { get; set; }
}

public class ProfileViewModel
{
    public required User User { get; init; }
    public int Posted { get; init; }
    public int Returned { get; init; }
}

public class ErrorViewModel
{
    public int Code { get; init; }
}
