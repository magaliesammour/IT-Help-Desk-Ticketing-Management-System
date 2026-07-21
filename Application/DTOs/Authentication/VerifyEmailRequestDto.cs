using System.ComponentModel.DataAnnotations;

namespace ItHelpDesk.Application.DTOs.Authentication
{   
    public class VerifyEmailRequestDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Verification code is required.")]
        public string OtpCode { get; set; } = string.Empty;
    }
}