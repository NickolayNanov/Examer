using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Contact.Models;

public sealed class ContactFormModel
{
    [Required(ErrorMessage = "Въведете името си.")]
    [StringLength(100, ErrorMessage = "Името е твърде дълго.")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Въведете е-поща.")]
    [EmailAddress(ErrorMessage = "Невалидна е-поща.")]
    [StringLength(254, ErrorMessage = "Е-пощата е твърде дълга.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Въведете тема.")]
    [StringLength(150, ErrorMessage = "Темата е твърде дълга.")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Въведете съобщение.")]
    [StringLength(5000, ErrorMessage = "Съобщението е твърде дълго.")]
    public string? Message { get; set; }
}
