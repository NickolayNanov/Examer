using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public sealed class RegisterModel
{
    [Required(ErrorMessage = "Въведете е-поща.")]
    [EmailAddress(ErrorMessage = "Невалидна е-поща.")]
    [StringLength(254, ErrorMessage = "Е-пощата е твърде дълга.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Въведете потребителско име.")]
    [RegularExpression("^[A-Za-z0-9]{3,50}$", ErrorMessage = "Използвайте от 3 до 50 латински букви и цифри.")]
    public string? Username { get; set; }

    [Required(ErrorMessage = "Въведете парола.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е от 8 до 100 символа.")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Потвърдете паролата.")]
    [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
    public string? ConfirmPassword { get; set; }
}
