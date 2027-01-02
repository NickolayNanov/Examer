using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public sealed class LoginModel
{
    [Required(ErrorMessage = "Въведете потребителско име или е-поща.")]
    public string? Username { get; set; }

    [Required(ErrorMessage = "Въведете парола.")]
    public string? Password { get; set; }

    public bool RememberMe { get; set; }
}
