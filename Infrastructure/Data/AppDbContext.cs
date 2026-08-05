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
        public DbSet<FileEntity> Files { get; set; }
        public DbSet<TicketAttachment> TicketAttachments { get; set; }
        public DbSet<TicketAttachmentFile> TicketAttachmentFiles { get; set; }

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

            modelBuilder.Entity<TicketAttachmentFile>()
                .HasKey(taf => new { taf.TicketAttachmentId, taf.FileId });
        }
    }
}