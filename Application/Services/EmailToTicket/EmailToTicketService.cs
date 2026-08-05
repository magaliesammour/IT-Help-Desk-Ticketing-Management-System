using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace ItHelpDesk.Application.Services
{
    // Runs continuously in the background for the lifetime of the app, checking the support inbox every 2 minutes for new emails.
    public class EmailToTicketService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;

        public EmailToTicketService(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _serviceProvider = serviceProvider;
            _configuration = configuration;
        }

        
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckInboxAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[EmailToTicket] Error checking inbox: {ex.Message}");
                }

                // Check every 2 minutes
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
        }


        // Connects to the support inbox via IMAP, finds all unread emails
        private async Task CheckInboxAsync()
        {
            var host = _configuration["IncomingEmail:ImapHost"];
            var port = int.Parse(_configuration["IncomingEmail:ImapPort"]!);
            var email = _configuration["IncomingEmail:Email"];
            var password = _configuration["IncomingEmail:Password"];
            var supportCategoryId = int.Parse(_configuration["IncomingEmail:SupportCategoryId"]!);

            using var client = new ImapClient();
            await client.ConnectAsync(host, port, true);
            await client.AuthenticateAsync(email, password);

            var inbox = client.Inbox;
            await inbox.OpenAsync(MailKit.FolderAccess.ReadWrite);

            // Only look at unread emails
            var unreadIds = await inbox.SearchAsync(SearchQuery.NotSeen);

            if (unreadIds.Count > 0)
            {
                Console.WriteLine($"[EmailToTicket] Found {unreadIds.Count} new email(s).");
            }

            
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<ItHelpDesk.Application.Interfaces.Email.IEmailService>();

            foreach (var id in unreadIds)
            {
                var message = await inbox.GetMessageAsync(id);

                var senderEmail = message.From.Mailboxes.FirstOrDefault()?.Address ?? "unknown@unknown.com";
                var senderName = message.From.Mailboxes.FirstOrDefault()?.Name ?? senderEmail;
                var subject = message.Subject ?? "No subject";
                var body = message.TextBody ?? message.HtmlBody ?? "(no content)";

                // Only process emails from KNOWN customers already in the system.
                // Unknown senders are ignored entirely
                var customer = await context.Customers
                    .FirstOrDefaultAsync(c => c.CustomerEmail.ToLower() == senderEmail.ToLower());

                if (customer == null)
                {
                    Console.WriteLine($"[EmailToTicket] Ignored email from unregistered sender: {senderEmail}");

                    string unrecognizedSenderBody = $@"
                        <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;"">
                            <h2 style=""color: #101C7A;"">We couldn't open a support ticket</h2>
                            <p>Hi,</p>
                            <p>Thanks for reaching out. Unfortunately, we weren't able to process your email because <strong>{senderEmail}</strong> isn't recognized as a registered customer in our system.</p>
                            <p>Please contact our support team directly, or ask them to add you as a customer, and then resend your message.</p>
                            <p style=""margin-top: 30px; color: #888; font-size: 13px;"">— The NexusHub Support Team</p>
                        </div>";

                    // This send is wrapped in its own try/catch 
                    try
                    {
                        await emailService.SendEmailAsync(
                            senderEmail,
                            "We couldn't open a support ticket for your message",
                            unrecognizedSenderBody
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[EmailToTicket] Could not send unrecognized-sender reply to {senderEmail}: {ex.Message}");
                    }

                    // Mark as read so I don't keep re-checking this same email forever
                    await inbox.AddFlagsAsync(id, MailKit.MessageFlags.Seen, true);
                    continue;
                }

                // Create the ticket: combine subject and body for the description
                var ticketDescription = $"[Email] {subject}\n\n{body}".Trim();
                if (ticketDescription.Length > 2000)
                    ticketDescription = ticketDescription.Substring(0, 2000);

                var ticket = new Ticket
                {
                    TicketDescription = ticketDescription,
                    TicketDate = DateTime.UtcNow,
                    CategoryId = supportCategoryId,
                    CustomerId = customer.Id,
                    UserId = 1 
                };

                context.Tickets.Add(ticket);
                await context.SaveChangesAsync();

                // Every ticket needs a status and priority row to exist properly.
                // Email-created tickets always default to Open / Medium
                context.TicketStatuses.Add(new TicketStatus
                {
                    TicketId = ticket.Id,
                    StatusId = 1, // Open
                    Date = DateTime.UtcNow
                });

                context.TicketPriorities.Add(new TicketPriority
                {
                    TicketId = ticket.Id,
                    PriorityId = 2, // Medium, by default
                    Date = DateTime.UtcNow
                });

                await context.SaveChangesAsync();

               
                string confirmationBody = $@"
                    <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;"">
                        <h2 style=""color: #101C7A;"">Your support ticket has been received</h2>
                        <p>Hi {customer.CustomerName},</p>
                        <p>Thank you for reaching out. Your IT support ticket has been successfully opened and our team will begin reviewing it shortly.</p>
                        <table style=""border-collapse: collapse; width: 100%; margin: 20px 0;"">
                            <tr>
                                <td style=""padding: 8px; font-weight: bold; color: #555;"">Ticket Number:</td>
                                <td style=""padding: 8px;"">#{ticket.Id}</td>
                            </tr>
                            <tr style=""background-color: #f5f5f5;"">
                                <td style=""padding: 8px; font-weight: bold; color: #555;"">Description:</td>
                                <td style=""padding: 8px;"">{subject}</td>
                            </tr>
                            <tr>
                                <td style=""padding: 8px; font-weight: bold; color: #555;"">Status:</td>
                                <td style=""padding: 8px; color: #00A651; font-weight: bold;"">Open</td>
                            </tr>
                        </table>
                        <p>We will keep you updated as we work on resolving this issue. If you have any additional details to share, simply reply to this email.</p>
                        <p style=""margin-top: 30px; color: #888; font-size: 13px;"">— The NexusHub Support Team</p>
                    </div>";

                await emailService.SendEmailAsync(
                    customer.CustomerEmail,
                    $"Ticket #{ticket.Id} Received — We're On It",
                    confirmationBody
                );

                // Mark as read so we don't process it again
                await inbox.AddFlagsAsync(id, MailKit.MessageFlags.Seen, true);

                Console.WriteLine($"[EmailToTicket] Created ticket #{ticket.Id} from {senderEmail}: \"{subject}\"");
            }

            await client.DisconnectAsync(true);
        }
    }
}