using ItHelpDesk.Domain.Entities;
using ItHelpDesk.Domain.Entities.Authorization;
using ItHelpDesk.Domain.Entities.Tickets;
using Microsoft.EntityFrameworkCore;
namespace ItHelpDesk.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        //Authorization Related Entities
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        //Ticket Related Entities
        public DbSet<Category> Categories { get; set; }
        public DbSet<Priority> Priorities { get; set; }
        public DbSet<Status> Statuses { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<TicketStatus> TicketStatuses { get; set; }
        public DbSet<TicketPriority> TicketPriorities { get; set; }
        public DbSet<TicketUser> TicketUsers { get; set; }
        public DbSet<TicketComment> TicketComments { get; set; }
        public DbSet<TicketAttachment> TicketAttachments { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Team> Teams { get; set; }
        public DbSet<TeamMember> TeamMembers { get; set; }
        public DbSet<TicketWorkLog> TicketWorkLogs { get; set; }
        //Audit log table 
        public DbSet<AuditLog> AuditLogs { get; set; }
        // Assets QR Code 
        public DbSet<Asset> Assets { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // No duplicate emails allowed
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Employee" },
                new Role { Id = 2, Name = "IT Agent" },
                new Role { Id = 3, Name = "Manager" },
                new Role { Id = 4, Name = "Admin" }
            );
            modelBuilder.Entity<Status>().HasData(
                new Status { Id = 1, StatusDescription = "Open" },
                new Status { Id = 2, StatusDescription = "In Progress" },
                new Status { Id = 3, StatusDescription = "Resolved" },
                new Status { Id = 4, StatusDescription = "Closed" }
            );
            modelBuilder.Entity<Priority>().HasData(
                new Priority { Id = 1, PriorityDescription = "Low" },
                new Priority { Id = 2, PriorityDescription = "Medium" },
                new Priority { Id = 3, PriorityDescription = "High" },
                new Priority { Id = 4, PriorityDescription = "Critical" }
            );


            //Ticket system composite keys 
            //These tables track history (multiple rows per ticket over time),
            //so TicketId alone can't be the primary key.
            modelBuilder.Entity<TicketStatus>()
                .HasKey(ts => new { ts.TicketId, ts.StatusId, ts.Date });
            modelBuilder.Entity<TicketPriority>()
                .HasKey(tp => new { tp.TicketId, tp.PriorityId, tp.Date });
            modelBuilder.Entity<TicketUser>()
                .HasKey(tu => new { tu.TicketId, tu.UserId, tu.Date });

            // TicketAttachment: required link to Ticket (cascade delete - if ticket goes, its files go)
            modelBuilder.Entity<TicketAttachment>()
                .HasOne(ta => ta.Ticket)
                .WithMany(t => t.Attachments)
                .HasForeignKey(ta => ta.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            // TicketAttachment: optional link to TicketComment 
            modelBuilder.Entity<TicketAttachment>()
                .HasOne(ta => ta.TicketComment)
                .WithMany(tc => tc.Attachments)
                .HasForeignKey(ta => ta.TicketCommentId)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketAttachment: who uploaded it 
            modelBuilder.Entity<TicketAttachment>()
                .HasOne(ta => ta.UploadedByUser)
                .WithMany()
                .HasForeignKey(ta => ta.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification: recipient - Restrict so deleting a user doesn't cascade-wipe their notification history
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification: which ticket it's about
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Ticket)
                .WithMany()
                .HasForeignKey(n => n.TicketId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification: who triggered the event 
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.TriggeredByUser)
                .WithMany()
                .HasForeignKey(n => n.TriggeredByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ChatMessage: ticket , chat history goes with the ticket
            modelBuilder.Entity<ChatMessage>()
                .HasOne(cm => cm.Ticket)
                .WithMany()
                .HasForeignKey(cm => cm.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            // ChatMessage: sender 
            modelBuilder.Entity<ChatMessage>()
                .HasOne(cm => cm.SenderUser)
                .WithMany()
                .HasForeignKey(cm => cm.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // TeamMember: composite key (a user can only be in a given team once)
            modelBuilder.Entity<TeamMember>()
                .HasKey(tm => new { tm.TeamId, tm.UserId });

            modelBuilder.Entity<TeamMember>()
                .HasOne(tm => tm.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(tm => tm.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TeamMember>()
                .HasOne(tm => tm.User)
                .WithMany()
                .HasForeignKey(tm => tm.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket -> Team (optional, Restrict so deleting a team doesn't delete its tickets)
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Team)
                .WithMany()
                .HasForeignKey(t => t.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket -> CurrentWorker 
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.CurrentWorker)
                .WithMany()
                .HasForeignKey(t => t.CurrentWorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketWorkLog: ticket 
            modelBuilder.Entity<TicketWorkLog>()
                .HasOne(wl => wl.Ticket)
                .WithMany(t => t.WorkLogs)
                .HasForeignKey(wl => wl.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            // TicketWorkLog: who performed the action 
            modelBuilder.Entity<TicketWorkLog>()
                .HasOne(wl => wl.User)
                .WithMany()
                .HasForeignKey(wl => wl.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketWorkLog: who it was handed off to 
            modelBuilder.Entity<TicketWorkLog>()
                .HasOne(wl => wl.HandedOffToUser)
                .WithMany()
                .HasForeignKey(wl => wl.HandedOffToUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}