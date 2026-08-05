using ItHelpDesk.Application.DTOs;
using ItHelpDesk.Application.DTOs.Authentication;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Email;
using ItHelpDesk.Domain.Entities.Authorization;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ItHelpDesk.Application.Services
{
    // Handles everything related to authentication and account lifecycle
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

       
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 15;
        private const int OtpExpiryMinutes = 10;
        private const int ResetCodeExpiryMinutes = 15;

        public AuthService(AppDbContext context, IConfiguration configuration, IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }


        // Registration Process
        public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request)
        {
            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (emailExists)
            {
                throw new InvalidOperationException("This email is already registered.");
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            string otpCode = GenerateSixDigitCode();

            var newUser = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PasswordHash = passwordHash,
                RoleId = request.RoleId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                IsEmailVerified = false,
                OtpCode = otpCode,
                OtpExpiry = DateTime.UtcNow.AddMinutes(OtpExpiryMinutes)
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            string emailBody = $@"
                <h2>Welcome to NexusHub!</h2>
                <p>Your verification code is:</p>
                <h1 style='letter-spacing: 4px;'>{otpCode}</h1>
                <p>This code expires in {OtpExpiryMinutes} minutes.</p>";

            await _emailService.SendEmailAsync(newUser.Email, "Verify your NexusHub account", emailBody);

            return new RegisterResponseDto
            {
                UserId = newUser.Id,
                FullName = newUser.FullName,
                Email = newUser.Email,
                Message = "Account created. Please check your email for a verification code."
            };
        }

        //Login Process
        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (user == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException(
                    $"Account is locked due to too many failed attempts. Try again after {user.LockoutEnd.Value:HH:mm} UTC.");
            }

            bool passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

            if (!passwordValid)
            {
                user.FailedLoginAttempts++;

                if (user.FailedLoginAttempts >= MaxFailedAttempts)
                {
                    user.LockoutEnd = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                }

                await _context.SaveChangesAsync();

                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            if (!user.IsEmailVerified)
            {
                throw new UnauthorizedAccessException("Please verify your email before logging in.");
            }

            // block login until an Admin has approved the account
            if (user.ApprovalStatus == "Pending")
            {
                throw new UnauthorizedAccessException("Your account is awaiting admin approval.");
            }

            if (user.ApprovalStatus == "Rejected")
            {
                throw new UnauthorizedAccessException("Your account request was not approved. Contact your administrator.");
            }

            // Successful login
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(user);

            return new LoginResponseDto
            {
                Token = token.TokenString,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                RoleName = user.Role.Name,
                TokenExpiration = token.ExpiresAt
            };
        }

        //Verify Email Process
        public async Task<string> VerifyEmailAsync(VerifyEmailRequestDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (user == null)
            {
                throw new InvalidOperationException("Invalid email or verification code.");
            }

            if (user.IsEmailVerified)
            {
                throw new InvalidOperationException("This email is already verified. Please log in.");
            }

            if (user.OtpCode != request.OtpCode)
            {
                throw new InvalidOperationException("Invalid verification code.");
            }

            if (user.OtpExpiry == null || user.OtpExpiry.Value < DateTime.UtcNow)
            {
                throw new InvalidOperationException("Verification code has expired. Please request a new one.");
            }

            user.IsEmailVerified = true;
            user.OtpCode = null;
            user.OtpExpiry = null;
            await _context.SaveChangesAsync();

            return "Email verified! Your account is now waiting for admin approval. You'll be notified once approved.";
        }

        // Resend OTP Process
        public async Task ResendOtpAsync(ResendOtpRequestDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (user == null)
            {
                throw new InvalidOperationException("Invalid email or verification code.");
            }

            if (user.IsEmailVerified)
            {
                throw new InvalidOperationException("This email is already verified. Please log in.");
            }

            string newOtpCode = GenerateSixDigitCode();
            user.OtpCode = newOtpCode;
            user.OtpExpiry = DateTime.UtcNow.AddMinutes(OtpExpiryMinutes);
            await _context.SaveChangesAsync();

            string emailBody = $@"
                <h2>NexusHub Verification Code</h2>
                <p>Your new verification code is:</p>
                <h1 style='letter-spacing: 4px;'>{newOtpCode}</h1>
                <p>This code expires in {OtpExpiryMinutes} minutes.</p>";

            await _emailService.SendEmailAsync(user.Email, "Your new NexusHub verification code", emailBody);
        }


        //Forgot Password Process
        public async Task ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            // IMPORTANT: if the user doesn't exist, we do NOT throw an error.
            // We silently do nothing and let the Controller return the same
            // generic "if this email exists..." message either way.
            // This prevents attackers from using this endpoint to discover
            // which emails are registered in our system.
            if (user == null)
            {
                return;
            }

            string resetCode = GenerateSixDigitCode();
            user.PasswordResetCode = resetCode;
            user.PasswordResetCodeExpiry = DateTime.UtcNow.AddMinutes(ResetCodeExpiryMinutes);
            await _context.SaveChangesAsync();

            string emailBody = $@"
                <h2>NexusHub Password Reset</h2>
                <p>You requested to reset your password. Your reset code is:</p>
                <h1 style='letter-spacing: 4px;'>{resetCode}</h1>
                <p>This code expires in {ResetCodeExpiryMinutes} minutes.</p>
                <p>If you didn't request this, you can safely ignore this email.</p>";

            await _emailService.SendEmailAsync(user.Email, "Reset your NexusHub password", emailBody);
        }


        //Reset Password Process
        public async Task ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            // Here we DO throw a clear error, because at this point the user
            // is already holding a code from their email - if it's wrong or
            // expired, they genuinely need to know that, not a vague message.
            if (user == null)
            {
                throw new InvalidOperationException("Invalid email or reset code.");
            }

            if (user.PasswordResetCode != request.ResetCode)
            {
                throw new InvalidOperationException("Invalid reset code.");
            }

            if (user.PasswordResetCodeExpiry == null || user.PasswordResetCodeExpiry.Value < DateTime.UtcNow)
            {
                throw new InvalidOperationException("Reset code has expired. Please request a new one.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            // Clear the resett code
            user.PasswordResetCode = null;
            user.PasswordResetCodeExpiry = null;

            // Good security practice: reset failed login attempts too,
            // in case the account was locked out before the reset.
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;

            await _context.SaveChangesAsync();
        }

        //Helper that generates a JWT token for the authenticated user.
        private (string TokenString, DateTime ExpiresAt) GenerateJwtToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role.Name)
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            int expiryMinutes = int.Parse(_configuration["Jwt:ExpiryMinutes"]!);
            var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return (tokenString, expiresAt);
        }


        //Helper that generates a random 6-digit code
        private string GenerateSixDigitCode()
        {
            var random = new Random();
            int code = random.Next(0, 1000000);
            return code.ToString().PadLeft(6, '0');
        }

        // Returns the logged-in user's own profile info 
        public async Task<ProfileDto> GetMyProfileAsync(int userId)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new InvalidOperationException("User not found.");

            return new ProfileDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                RoleName = user.Role.Name,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                YearsOfExperience = user.YearsOfExperience,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };
        }

        // Updates the logged-in user's own editable profile fields.
        public async Task<ProfileDto> UpdateMyProfileAsync(int userId, UpdateProfileDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new InvalidOperationException("User not found.");

            if (string.IsNullOrWhiteSpace(dto.FullName))
                throw new InvalidOperationException("Full name cannot be empty.");

            user.FullName = dto.FullName.Trim();
            user.PhoneNumber = dto.PhoneNumber?.Trim();
            user.DateOfBirth = dto.DateOfBirth;
            user.YearsOfExperience = dto.YearsOfExperience;

            await _context.SaveChangesAsync();

            return new ProfileDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                RoleName = user.Role.Name,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                YearsOfExperience = user.YearsOfExperience,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };
        }
    }
}