using System.ComponentModel.DataAnnotations;

namespace ItHelpDesk.Application.DTOs.Authentication
{ 
    public class ResendOtpRequestDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;
    }
}