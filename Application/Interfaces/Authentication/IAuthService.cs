using ItHelpDesk.Application.DTOs;
using ItHelpDesk.Application.DTOs.Authentication;
namespace ItHelpDesk.Application.Interfaces
{
    public interface IAuthService
    {
        Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request);
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
        Task<string> VerifyEmailAsync(VerifyEmailRequestDto request);
        Task ResendOtpAsync(ResendOtpRequestDto request);
        Task ForgotPasswordAsync(ForgotPasswordRequestDto request);
        Task ResetPasswordAsync(ResetPasswordRequestDto request);
        Task<ProfileDto> GetMyProfileAsync(int userId);
        Task<ProfileDto> UpdateMyProfileAsync(int userId, UpdateProfileDto dto);

    }
}
