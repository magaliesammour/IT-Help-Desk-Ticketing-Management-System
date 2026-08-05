using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Email;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace ItHelpDesk.Application.Services
{
  
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Sends a single HTML email to one recipient.
        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var senderEmail = _configuration["EmailSettings:SenderEmail"]!;
            var senderName = _configuration["EmailSettings:SenderName"]!;
            var appPassword = _configuration["EmailSettings:AppPassword"]!;
            var smtpServer = _configuration["EmailSettings:SmtpServer"]!;
            var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"]!);

            // "using" here ensures the SMTP connection is properly closed/disposed
            using var smtpClient = new SmtpClient(smtpServer)
            {
                Port = smtpPort,
              
                Credentials = new NetworkCredential(senderEmail, appPassword),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = body,
                // Every email sent through this app is HTML-formatted
                // rather than plain text.
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}