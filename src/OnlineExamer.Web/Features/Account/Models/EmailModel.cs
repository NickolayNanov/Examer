using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public sealed class EmailModel
{
    [Required(ErrorMessage = "Въведете е-поща.")]
    [EmailAddress(ErrorMessage = "Невалидна е-поща.")]
    public string? Email { get; set; }
}
