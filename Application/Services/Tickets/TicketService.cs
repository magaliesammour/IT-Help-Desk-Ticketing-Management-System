using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Email;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Application.Permissions;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using ItHelpDesk.Application.Helpers;


namespace ItHelpDesk.Application.Services.Tickets
{
    // The core of the whole app
    public class TicketService : ITicketService
    {

        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notificationService;

        public TicketService(AppDbContext context, IAuditLogService auditLogService, IEmailService emailService, INotificationService notificationService)
        {
            _context = context;
            _auditLogService = auditLogService;
            _emailService = emailService;
            _notificationService = notificationService;
        }

        // Small helper used by every method
        private static int? GetEffectiveAssignedUserId(TicketUser? assignment)
        {
            if (assignment == null || assignment.UserId == 0) return null;
            return assignment.UserId;
        }

        //API 1: Create a new ticket
        public async Task<TicketDetailDto> CreateTicketAsync(CreateTicketDto dto, int currentUserId, int currentRoleId)
        {
            // Only Employee/Admin can create
            if (!TicketPermission.CanCreate(currentRoleId))
                throw new UnauthorizedAccessException("You do not have permission to create tickets.");

            var ticket = new Ticket
            {
                TicketDescription = dto.TicketDescription,
                TicketDate = DateTime.UtcNow,
                CategoryId = dto.CategoryId,
                CustomerId = dto.CustomerId,
                UserId = currentUserId,
                TeamId = dto.TeamId // optional - Employee can route straight to a team at creation
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            // Every new ticket starts as "Open" automatically
            _context.TicketStatuses.Add(new TicketStatus
            {
                TicketId = ticket.Id,
                StatusId = 1,
                Date = DateTime.UtcNow
            });

            _context.TicketPriorities.Add(new TicketPriority
            {
                TicketId = ticket.Id,
                PriorityId = dto.PriorityId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "TicketCreated",
                entityType: "Ticket",
                entityId: ticket.Id,
                ticketId: ticket.Id,
                details: $"Ticket created: \"{ticket.TicketDescription}\"",
                performedByUserId: currentUserId
            );

            var customer = await _context.Customers.FindAsync(ticket.CustomerId);
            if (customer != null && !string.IsNullOrWhiteSpace(customer.CustomerEmail))
            {
                string emailBody = $@"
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
                    <td style=""padding: 8px;"">{ticket.TicketDescription}</td>
                </tr>
                <tr>
                    <td style=""padding: 8px; font-weight: bold; color: #555;"">Status:</td>
                    <td style=""padding: 8px; color: #00A651; font-weight: bold;"">Open</td>
                </tr>
            </table>
            <p>We will keep you updated as we work on resolving this issue. If you have any additional details to share, simply reply to this email.</p>
            <p style=""margin-top: 30px; color: #888; font-size: 13px;"">— The NexusHub Support Team</p>
        </div>";

                await _emailService.SendEmailAsync(
                    customer.CustomerEmail,
                    $"Ticket #{ticket.Id} Received — We're On It",
                    emailBody
                );
            }

            return await GetTicketByIdAsync(ticket.Id, currentUserId, currentRoleId)
                ?? throw new Exception("Failed to load newly created ticket.");
        }

        //Filtered List of Tickets
        public async Task<List<TicketListItemDto>> GetFilteredTicketsAsync(TicketFilterDto filter, int currentUserId, int currentRoleId)
        {
            var query = _context.Tickets.Include(t => t.Category).Include(t => t.Team).AsQueryable();


            var allTicketIds = await query.Select(t => t.Id).ToListAsync();
            var allAssignments = await _context.TicketUsers
                .Where(tu => allTicketIds.Contains(tu.TicketId))
                .ToListAsync();
            var latestAssignment = allAssignments
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            if (currentRoleId == Employee)
            {
                // Employee: only tickets they created
                query = query.Where(t => t.UserId == currentUserId);
            }
            else if (currentRoleId == ItAgent)
            {
                // IT Agent: unassigned (new) tickets, tickets assigned to them,
                // and any ticket that's Closed 
                var closedTicketIds = await _context.TicketStatuses
                    .Where(ts => ts.Status.StatusDescription == "Closed")
                    .Select(ts => ts.TicketId)
                    .Distinct()
                    .ToListAsync();

                var visibleIds = latestAssignment
                    .Where(kv => kv.Value == currentUserId)
                    .Select(kv => kv.Key)
                    .ToHashSet();

                var unassignedIds = allTicketIds
                 .Where(id => !latestAssignment.ContainsKey(id) || latestAssignment[id] == 0)
                 .ToHashSet();

                visibleIds.UnionWith(unassignedIds);
                visibleIds.UnionWith(closedTicketIds);
                query = query.Where(t => visibleIds.Contains(t.Id));
            }


            // Manager and Admin: no restriction: They can see everything.
            var now = DateTime.UtcNow;
            switch (filter.DatePreset)
            {
                case "Last7Days":
                    query = query.Where(t => t.TicketDate >= now.AddDays(-7));
                    break;
                case "LastMonth":
                    query = query.Where(t => t.TicketDate >= now.AddMonths(-1));
                    break;
                case "LastYear":
                    query = query.Where(t => t.TicketDate >= now.AddYears(-1));
                    break;
                case "Custom":
                    if (filter.DateFrom.HasValue)
                        query = query.Where(t => t.TicketDate >= filter.DateFrom.Value);
                    if (filter.DateTo.HasValue)
                        query = query.Where(t => t.TicketDate <= filter.DateTo.Value);
                    break;

            }

            if (filter.CategoryId.HasValue)
                query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
            if (!string.IsNullOrWhiteSpace(filter.Search))
                query = query.Where(t => t.TicketDescription.Contains(filter.Search));

            var tickets = await query.ToListAsync();
            var ticketIds = tickets.Select(t => t.Id).ToList();

            //fetch ALL status/priority rows for these tickets
            var allStatuses = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();

            var statusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allPriorities = await _context.TicketPriorities
                .Where(tp => ticketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();
            var priorityLookup = allPriorities
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var result = new List<TicketListItemDto>();

            foreach (var ticket in tickets)
            {
                statusLookup.TryGetValue(ticket.Id, out var status);
                priorityLookup.TryGetValue(ticket.Id, out var priority);
                latestAssignment.TryGetValue(ticket.Id, out var assignedUserId);

                //status and priority filters are applied here, after the initial query, because they require the latest status/priority for each ticket
                if (filter.StatusId.HasValue && status?.StatusId != filter.StatusId.Value)
                    continue;
                if (filter.PriorityId.HasValue && priority?.PriorityId != filter.PriorityId.Value)
                    continue;

                var slaPriorityDesc = priority?.Priority?.PriorityDescription ?? "Medium";
                var slaStatusDesc = status?.Status?.StatusDescription ?? "Unknown";

                result.Add(new TicketListItemDto
                {
                    Id = ticket.Id,
                    TicketDescription = ticket.TicketDescription,
                    TicketDate = ticket.TicketDate,
                    CategoryDescription = ticket.Category?.CategoryDescription ?? "",
                    CurrentStatusDescription = status?.Status?.StatusDescription ?? "Unknown",
                    CurrentPriorityDescription = priority?.Priority?.PriorityDescription ?? "Unknown",
                    AssignedUserId = assignedUserId == 0 ? null : assignedUserId,
                    SlaDeadline = SlaHelper.GetDeadline(ticket.TicketDate, slaPriorityDesc),
                    SlaStatus = SlaHelper.GetStatus(ticket.TicketDate, slaPriorityDesc, slaStatusDesc, DateTime.UtcNow),
                    TeamId = ticket.TeamId,
                    TeamName = ticket.Team?.Name,
                });
            }

            // Pagination applied
            return result
                .OrderByDescending(t => t.TicketDate)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();
        }

        //Single ticket details
        public async Task<TicketDetailDto?> GetTicketByIdAsync(int ticketId, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.Customer)
                .Include(t => t.Team)
                .Include(t => t.CurrentWorker)
                .FirstOrDefaultAsync(t => t.Id == ticketId);

            if (ticket == null) return null;

            var statusHistory = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderBy(ts => ts.Date)
                .ToListAsync();

            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();

            var currentStatus = statusHistory.LastOrDefault(); // oldest-first list
            var statusDesc = currentStatus?.Status?.StatusDescription ?? "";
            bool isClosed = statusDesc == "Closed";

            // Visibility gate:
            //  Closed tickets are visible to everyone
            // Otherwise: Employee must own it; IT Agent must be
            //   unassigned-or-assigned-to-them; Manager/Admin see all.
            var effectiveAssignedUserId = GetEffectiveAssignedUserId(currentAssignment);

            if (!isClosed)
            {
                if (currentRoleId == Employee && ticket.UserId != currentUserId)
                    return null;

                if (currentRoleId == ItAgent)
                {
                    bool isUnassigned = effectiveAssignedUserId == null;
                    bool isMine = effectiveAssignedUserId == currentUserId;
                    if (!isUnassigned && !isMine)
                        return null;
                }
            }

            var priorityHistory = await _context.TicketPriorities
                .Where(tp => tp.TicketId == ticketId)
                .Include(tp => tp.Priority)
                .OrderByDescending(tp => tp.Date)
                .ToListAsync();

            var commentsQuery = _context.TicketComments
       .Where(c => c.TicketId == ticketId)
       .AsQueryable();

            // Employees never see internal  notes
            if (currentRoleId == Employee)
            {
                commentsQuery = commentsQuery.Where(c => !c.IsInternal);
            }

            var comments = await commentsQuery
                .OrderBy(c => c.TicketCommentDate)
                .ToListAsync();

            var commenterIds = comments.Select(c => c.UserId).Distinct().ToList();
            var commenters = await _context.Users
                .Where(u => commenterIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            var currentPriority = priorityHistory.FirstOrDefault(); // newest-first list

            var slaPriorityDesc = currentPriority?.Priority?.PriorityDescription ?? "Medium";

            return new TicketDetailDto
            {
                Id = ticket.Id,
                TicketDescription = ticket.TicketDescription,
                TicketDate = ticket.TicketDate,
                CategoryId = ticket.CategoryId,
                CategoryDescription = ticket.Category?.CategoryDescription ?? "",
                CustomerId = ticket.CustomerId,
                CustomerName = ticket.Customer?.CustomerName ?? "",
                CurrentStatusDescription = statusDesc,
                CurrentPriorityDescription = currentPriority?.Priority?.PriorityDescription ?? "Unknown",
                AssignedUserId = effectiveAssignedUserId,
                SlaDeadline = SlaHelper.GetDeadline(ticket.TicketDate, slaPriorityDesc),
                SlaStatus = SlaHelper.GetStatus(ticket.TicketDate, slaPriorityDesc, statusDesc, DateTime.UtcNow),
                StatusHistory = statusHistory.Select(s => new StatusHistoryItemDto
                {
                    StatusDescription = s.Status?.StatusDescription ?? "",
                    Date = s.Date
                }).ToList(),
                Comments = comments.Select(c => new CommentDto
                {
                    Id = c.Id,
                    TicketCommentText = c.TicketCommentText,
                    TicketCommentDate = c.TicketCommentDate,
                    CommenterName = commenters.TryGetValue(c.UserId, out var name) ? name : "Unknown",
                    IsInternal = c.IsInternal,
                    ParentCommentId = c.ParentCommentId
                }).ToList(),
                //flag to indicate if the ticket is editable based on the current user's role and the ticket's status
                IsEditable = TicketPermission.CanEdit(currentRoleId, currentUserId, ticket, statusDesc),
                TeamId = ticket.TeamId,
                TeamName = ticket.Team?.Name,
                CurrentWorkerId = ticket.CurrentWorkerId,
                CurrentWorkerName = ticket.CurrentWorker?.FullName,
                TeamWorkStatus = ticket.TeamWorkStatus,
            };
        }

        //Update the ticket details (description, category, customer) if the user has permission to edit it
        public async Task<bool> UpdateTicketAsync(int ticketId, UpdateTicketDto dto, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.Customer)
                .Include(t => t.Team)
                .Include(t => t.CurrentWorker)
                .FirstOrDefaultAsync(t => t.Id == ticketId);

            var currentStatus = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderByDescending(ts => ts.Date)
                .FirstOrDefaultAsync();

            var statusDesc = currentStatus?.Status?.StatusDescription ?? "";

            if (!TicketPermission.CanEdit(currentRoleId, currentUserId, ticket, statusDesc))
                return false;

            ticket.TicketDescription = dto.TicketDescription;
            ticket.CategoryId = dto.CategoryId;
            ticket.CustomerId = dto.CustomerId;

            await _context.SaveChangesAsync();
            return true;
        }

        //change Status of the ticket if the user has permission to change it
        public async Task<bool> ChangeStatusAsync(int ticketId, ChangeStatusDto dto, int currentUserId, int currentRoleId)
        {
            if (!TicketPermission.CanChangeStatus(currentRoleId))
                return false;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            var oldStatus = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderByDescending(ts => ts.Date)
                .FirstOrDefaultAsync();

            var newStatus = await _context.Statuses.FindAsync(dto.StatusId);

            //how long did it take to resolve calculable
            _context.TicketStatuses.Add(new TicketStatus
            {
                TicketId = ticketId,
                StatusId = dto.StatusId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "StatusChanged",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: ticketId,
                details: $"Status changed from \"{oldStatus?.Status?.StatusDescription ?? "none"}\" to \"{newStatus?.StatusDescription ?? "unknown"}\"",
                performedByUserId: currentUserId
            );

            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();
            var assignedAgentId = GetEffectiveAssignedUserId(currentAssignment);

            await _notificationService.NotifyTicketEventAsync(
                ticketId,
                ticket.UserId,
                assignedAgentId,
                "StatusChanged",
                $"Ticket #{ticketId} status changed to \"{newStatus?.StatusDescription ?? "unknown"}\"",
                currentUserId
            );

            return true;
        }

        //Change Priority of the ticket
        public async Task<bool> ChangePriorityAsync(int ticketId, ChangePriorityDto dto, int currentUserId, int currentRoleId)
        {
            if (!TicketPermission.CanChangePriority(currentRoleId))
                return false;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            var oldPriority = await _context.TicketPriorities
                .Where(tp => tp.TicketId == ticketId)
                .Include(tp => tp.Priority)
                .OrderByDescending(tp => tp.Date)
                .FirstOrDefaultAsync();

            var newPriority = await _context.Priorities.FindAsync(dto.PriorityId);

            _context.TicketPriorities.Add(new TicketPriority
            {
                TicketId = ticketId,
                PriorityId = dto.PriorityId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "PriorityChanged",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: ticketId,
                details: $"Priority changed from \"{oldPriority?.Priority?.PriorityDescription ?? "none"}\" to \"{newPriority?.PriorityDescription ?? "unknown"}\"",
                performedByUserId: currentUserId
            );

            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();
            var assignedAgentId = GetEffectiveAssignedUserId(currentAssignment);

            await _notificationService.NotifyTicketEventAsync(
                ticketId,
                ticket.UserId,
                assignedAgentId,
                "PriorityChanged",
                $"Ticket #{ticketId} priority changed to \"{newPriority?.PriorityDescription ?? "unknown"}\"",
                currentUserId
            );

            return true;
        }

        // Assign a ticket: Manager/Admin can assign to anyone
        public async Task<bool> AssignTicketAsync(int ticketId, AssignTicketDto dto, int currentUserId, int currentRoleId)
        {
            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();
            
       
            int? currentAssignedUserId = GetEffectiveAssignedUserId(currentAssignment);

            bool allowed = TicketPermission.CanAssignToAnyone(currentRoleId)
                || (TicketPermission.CanSelfAssign(currentRoleId, currentAssignedUserId) && dto.UserId == currentUserId);

            if (!allowed) return false;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            var assignedUser = await _context.Users.FindAsync(dto.UserId);

            _context.TicketUsers.Add(new TicketUser
            {
                TicketId = ticketId,
                UserId = dto.UserId,
                Date = DateTime.UtcNow
            });

            ticket.TeamId = null;
            ticket.CurrentWorkerId = dto.UserId;
            ticket.TeamWorkStatus = "NotStarted";

            
            ticket.CurrentWorkerId = dto.UserId;
            ticket.TeamWorkStatus = "NotStarted";

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "TicketAssigned",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: ticketId,
                details: $"Assigned to {assignedUser?.FullName ?? "unknown user"}",
                performedByUserId: currentUserId
            );

            // Notify creator + the NEW assignee (whoever now owns the ticket), excluding whoever did the assigning
            await _notificationService.NotifyTicketEventAsync(
                ticketId,
                ticket.UserId,
                dto.UserId,
                "Assigned",
                $"Ticket #{ticketId} was assigned to {assignedUser?.FullName ?? "an agent"}",
                currentUserId
            );

            return true;
        }

        // Lets an IT Agent undo taking a ticket: releases it back to unassigned.
        public async Task<bool> UnassignTicketAsync(int ticketId, int currentUserId, int currentRoleId)
        {
            if (currentRoleId != ItAgent) return false;

            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();

            var effectiveAssignedUserId = GetEffectiveAssignedUserId(currentAssignment);
            if (effectiveAssignedUserId != currentUserId) return false;

            var exists = await _context.Tickets.AnyAsync(t => t.Id == ticketId);
            if (!exists) return false;

            _context.TicketUsers.Add(new TicketUser
            {
                TicketId = ticketId,
                UserId = 0,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "TicketUnassigned",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: ticketId,
                details: "Agent released the ticket (undo take)",
                performedByUserId: currentUserId
            );

            return true;
        }

        //Delete a ticket.
        public async Task<bool> DeleteTicketAsync(int ticketId, int currentUserId, int currentRoleId)
        {
            if (!TicketPermission.CanDelete(currentRoleId))
                return false;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            var description = ticket.TicketDescription;

            await _auditLogService.LogAsync(
                action: "TicketDeleted",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: null,
                details: $"Ticket deleted: \"{description}\"",
                performedByUserId: currentUserId
            );

            // Cascade delete
            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return true;
        }

        // Builds the stats + recent-tickets list 
        public async Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(int currentUserId)
        {
            var myTickets = await _context.Tickets
                .Where(t => t.UserId == currentUserId)
                .Include(t => t.Category)
                .OrderByDescending(t => t.TicketDate)
                .ToListAsync();

            var ticketIds = myTickets.Select(t => t.Id).ToList();

            var allStatuses = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();

            var statusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allPriorities = await _context.TicketPriorities
                .Where(tp => ticketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();

            var priorityLookup = allPriorities
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            int openCount = 0, inProgressCount = 0, resolvedCount = 0, closedCount = 0;
            var recentList = new List<TicketListItemDto>();

            foreach (var ticket in myTickets)
            {
                statusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "Unknown";

                switch (statusDesc)
                {
                    case "Open": openCount++; break;
                    case "In Progress": inProgressCount++; break;
                    case "Resolved": resolvedCount++; break;
                    case "Closed": closedCount++; break;
                }

                if (recentList.Count < 5)
                {
                    priorityLookup.TryGetValue(ticket.Id, out var priority);

                    recentList.Add(new TicketListItemDto
                    {
                        Id = ticket.Id,
                        TicketDescription = ticket.TicketDescription,
                        TicketDate = ticket.TicketDate,
                        CategoryDescription = ticket.Category?.CategoryDescription ?? "",
                        CurrentStatusDescription = statusDesc,
                        CurrentPriorityDescription = priority?.Priority?.PriorityDescription ?? "Unknown"
                    });
                }
            }

            return new EmployeeDashboardDto
            {
                TotalTicketsCreated = myTickets.Count,
                OpenTickets = openCount,
                InProgressTickets = inProgressCount,
                ResolvedTickets = resolvedCount,
                ClosedTickets = closedCount,
                RecentTickets = recentList
            };
        }

        // IT Agent dashboard
        public async Task<ItAgentDashboardDto> GetItAgentDashboardAsync(int currentUserId)
        {
            // Find every ticket ever assigned to this agent individually
            var allAssignments = await _context.TicketUsers.ToListAsync();
            var latestAssignment = allAssignments
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            var myTicketIds = latestAssignment
                .Where(kv => kv.Value == currentUserId)
                .Select(kv => kv.Key)
                .ToHashSet();

            //  tickets assigned to any Team this agent belongs to
            var myTeamIds = await _context.TeamMembers
                .Where(tm => tm.UserId == currentUserId)
                .Select(tm => tm.TeamId)
                .ToListAsync();

            var myTeamTicketIds = await _context.Tickets
                .Where(t => t.TeamId != null && myTeamIds.Contains(t.TeamId.Value))
                .Select(t => t.Id)
                .ToListAsync();

            myTicketIds.UnionWith(myTeamTicketIds);

            var myTickets = await _context.Tickets
                .Where(t => myTicketIds.Contains(t.Id))
                .Include(t => t.Category)
                .OrderByDescending(t => t.TicketDate)
                .ToListAsync();

            var allStatuses = await _context.TicketStatuses
                .Where(ts => myTicketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();

            var statusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allPriorities = await _context.TicketPriorities
                .Where(tp => myTicketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();

            var priorityLookup = allPriorities
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            int openCount = 0, inProgressCount = 0, closedCount = 0;
            var assignedList = new List<TicketListItemDto>();
            var closedList = new List<TicketListItemDto>();

            foreach (var ticket in myTickets)
            {
                statusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "Unknown";
                priorityLookup.TryGetValue(ticket.Id, out var priority);

                var dto = new TicketListItemDto
                {
                    Id = ticket.Id,
                    TicketDescription = ticket.TicketDescription,
                    TicketDate = ticket.TicketDate,
                    CategoryDescription = ticket.Category?.CategoryDescription ?? "",
                    CurrentStatusDescription = statusDesc,
                    CurrentPriorityDescription = priority?.Priority?.PriorityDescription ?? "Unknown"
                };

                switch (statusDesc)
                {
                    case "Open":
                        openCount++;
                        if (assignedList.Count < 5) assignedList.Add(dto);
                        break;
                    case "In Progress":
                        inProgressCount++;
                        if (assignedList.Count < 5) assignedList.Add(dto);
                        break;
                    case "Closed":
                        closedCount++;
                        if (closedList.Count < 5) closedList.Add(dto);
                        break;
                }
            }

            return new ItAgentDashboardDto
            {
                TotalAssigned = myTickets.Count,
                OpenCount = openCount,
                InProgressCount = inProgressCount,
                ClosedCount = closedCount,
                AssignedTickets = assignedList,
                RecentlyClosed = closedList
            };
        }

        //  the Manager dashboard
        public async Task<ManagerDashboardDto> GetManagerDashboardAsync()
        {
            var allTickets = await _context.Tickets.ToListAsync();
            var ticketIds = allTickets.Select(t => t.Id).ToList();

            var allStatuses = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();

            var statusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            int openCount = 0, inProgressCount = 0, resolvedCount = 0, closedCount = 0;

            foreach (var ticket in allTickets)
            {
                statusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "Unknown";

                switch (statusDesc)
                {
                    case "Open": openCount++; break;
                    case "In Progress": inProgressCount++; break;
                    case "Resolved": resolvedCount++; break;
                    case "Closed": closedCount++; break;
                }
            }

            // Agent workload: for each IT Agent, count tickets currently assigned to them
            // that are still active (not Closed)
            var allAssignments = await _context.TicketUsers.ToListAsync();
            var latestAssignment = allAssignments
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            var itAgents = await _context.Users
                .Where(u => u.RoleId == 2) // IT Agent
                .ToListAsync();

            var workload = new List<AgentWorkloadDto>();

            foreach (var agent in itAgents)
            {
                int count = 0;
                foreach (var kv in latestAssignment)
                {
                    if (kv.Value != agent.Id) continue;

                    statusLookup.TryGetValue(kv.Key, out var status);
                    var statusDesc = status?.Status?.StatusDescription ?? "";
                    if (statusDesc != "Closed") count++;
                }

                workload.Add(new AgentWorkloadDto
                {
                    UserId = agent.Id,
                    FullName = agent.FullName,
                    AssignedCount = count
                });
            }

            return new ManagerDashboardDto
            {
                TotalTickets = allTickets.Count,
                OpenCount = openCount,
                InProgressCount = inProgressCount,
                ResolvedCount = resolvedCount,
                ClosedCount = closedCount,
                AgentWorkload = workload.OrderByDescending(w => w.AssignedCount).ToList()
            };
        }

        // Builds the Admin dashboard
        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            var allTickets = await _context.Tickets.Include(t => t.Category).ToListAsync();
            var ticketIds = allTickets.Select(t => t.Id).ToList();

            var allStatuses = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();
            var latestStatusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allPriorities = await _context.TicketPriorities
                .Where(tp => ticketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();
            var priorityLookup = allPriorities
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allAssignments = await _context.TicketUsers
                .Where(tu => ticketIds.Contains(tu.TicketId))
                .ToListAsync();
            var latestAssignment = allAssignments
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            int openCount = 0, inProgressCount = 0, unassignedCount = 0, escalatedCount = 0, resolvedCount = 0;
            int critical = 0, high = 0, medium = 0, low = 0;
            var resolutionDurations = new List<TimeSpan>();

            foreach (var ticket in allTickets)
            {
                latestStatusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "Unknown";
                priorityLookup.TryGetValue(ticket.Id, out var priority);
                var priorityDesc = priority?.Priority?.PriorityDescription ?? "Unknown";
                latestAssignment.TryGetValue(ticket.Id, out var assignedUserId);
                bool isUnassigned = !latestAssignment.ContainsKey(ticket.Id) || assignedUserId == 0;

                if (statusDesc == "Open")
                {
                    openCount++;
                    if (isUnassigned) unassignedCount++;
                }
                else if (statusDesc == "In Progress")
                {
                    inProgressCount++;
                    if (isUnassigned) unassignedCount++;
                }
                else if (statusDesc == "Resolved")
                {
                    resolvedCount++;
                }

                if (priorityDesc == "Critical" && (statusDesc == "Open" || statusDesc == "In Progress"))
                    escalatedCount++;

                switch (priorityDesc)
                {
                    case "Critical": critical++; break;
                    case "High": high++; break;
                    case "Medium": medium++; break;
                    case "Low": low++; break;
                }

                // Resolution time
                if ((statusDesc == "Resolved" || statusDesc == "Closed") && status != null)
                {
                    var duration = status.Date - ticket.TicketDate;
                    if (duration > TimeSpan.Zero) resolutionDurations.Add(duration);
                }
            }

            string avgResolutionFormatted = resolutionDurations.Count > 0
                ? FormatResolutionDuration(TimeSpan.FromTicks((long)resolutionDurations.Average(d => d.Ticks)))
                : "N/A";

            // Recently updated: top 5 tickets ordered by their latest status change date
            var recentlyUpdated = allTickets
                .Select(t => new
                {
                    Ticket = t,
                    LatestDate = latestStatusLookup.TryGetValue(t.Id, out var s) ? s.Date : t.TicketDate
                })
                .OrderByDescending(x => x.LatestDate)
                .Take(5)
                .Select(x =>
                {
                    latestStatusLookup.TryGetValue(x.Ticket.Id, out var s);
                    priorityLookup.TryGetValue(x.Ticket.Id, out var p);
                    latestAssignment.TryGetValue(x.Ticket.Id, out var assignedUserId);
                    return new TicketListItemDto
                    {
                        Id = x.Ticket.Id,
                        TicketDescription = x.Ticket.TicketDescription,
                        TicketDate = x.Ticket.TicketDate,
                        CategoryDescription = x.Ticket.Category?.CategoryDescription ?? "",
                        CurrentStatusDescription = s?.Status?.StatusDescription ?? "Unknown",
                        CurrentPriorityDescription = p?.Priority?.PriorityDescription ?? "Unknown",
                        AssignedUserId = assignedUserId == 0 ? null : assignedUserId
                    };
                })
                .ToList();

            // Agent workload
            var itAgents = await _context.Users.Where(u => u.RoleId == 2).ToListAsync();
            var workloadList = new List<AgentWorkloadDto>();
            foreach (var agent in itAgents)
            {
                int count = 0;
                foreach (var kv in latestAssignment)
                {
                    if (kv.Value != agent.Id) continue;
                    latestStatusLookup.TryGetValue(kv.Key, out var s);
                    var sd = s?.Status?.StatusDescription ?? "";
                    if (sd != "Closed") count++;
                }
                workloadList.Add(new AgentWorkloadDto { UserId = agent.Id, FullName = agent.FullName, AssignedCount = count });
            }

            return new AdminDashboardDto
            {
                TotalTickets = allTickets.Count,
                UnassignedCount = unassignedCount,
                OpenCount = openCount,
                InProgressCount = inProgressCount,
                EscalatedCount = escalatedCount,
                AvgResolutionFormatted = avgResolutionFormatted,
                CriticalCount = critical,
                HighCount = high,
                MediumCount = medium,
                LowCount = low,
                RecentlyUpdated = recentlyUpdated,
                AgentWorkload = workloadList.OrderByDescending(w => w.AssignedCount).ToList()
            };
        }

        // Adds a comment 
        public async Task<bool> AddCommentAsync(int ticketId, AddCommentDto dto, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            if (string.IsNullOrWhiteSpace(dto.TicketCommentText))
                return false;

            // Only staff (IT Agent, Manager, Admin) can post internal notes.
            
            bool isInternal = dto.IsInternal && currentRoleId != Employee;

            _context.TicketComments.Add(new TicketComment
            {
                TicketId = ticketId,
                TicketCommentText = dto.TicketCommentText.Trim(),
                TicketCommentDate = DateTime.UtcNow,
                UserId = currentUserId,
                IsInternal = isInternal,
                ParentCommentId = dto.ParentCommentId
            });

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: isInternal ? "InternalNoteAdded" : "CommentAdded",
                entityType: "Ticket",
                entityId: ticketId,
                ticketId: ticketId,
                details: isInternal ? "Internal note added" : "Comment added",
                performedByUserId: currentUserId
            );

            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();
            var assignedAgentId = GetEffectiveAssignedUserId(currentAssignment);

            // Internal notes are invisible to Employees
            var notifyCreatorId = isInternal ? currentUserId : ticket.UserId;

            await _notificationService.NotifyTicketEventAsync(
                ticketId,
                notifyCreatorId,
                assignedAgentId,
                isInternal ? "InternalNoteAdded" : "CommentAdded",
                isInternal
                    ? $"An internal note was added to ticket #{ticketId}"
                    : $"A new comment was posted on ticket #{ticketId}",
                currentUserId
            );

            return true;
        }

        //the Agent Work Time + History Timeline data 
        
        public async Task<TicketHistoryDto?> GetTicketHistoryAsync(int ticketId, int currentUserId, int currentRoleId)
        {
            // Only Manager/Admin can view ticket history
            if (currentRoleId != Manager && currentRoleId != Admin)
                return null;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return null;

            var statusHistory = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderBy(ts => ts.Date)
                .ToListAsync();

            var assignments = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderBy(tu => tu.Date)
                .ToListAsync();

            // Audit logs tell us who made each status/assignment change
            var auditLogs = await _context.AuditLogs
                .Where(a => a.TicketId == ticketId && (a.Action == "StatusChanged" || a.Action == "TicketAssigned"))
                .OrderBy(a => a.CreatedAt)
                .ToListAsync();

            var statusChangeLogs = auditLogs.Where(a => a.Action == "StatusChanged").OrderBy(a => a.CreatedAt).ToList();
            var assignLogs = auditLogs.Where(a => a.Action == "TicketAssigned").OrderBy(a => a.CreatedAt).ToList();

            var userIds = assignments.Select(a => a.UserId).Distinct().ToList();
            var users = await _context.Users
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u);

            //End point for work-time calculation
            var currentStatus = statusHistory.LastOrDefault();
            var statusDesc = currentStatus?.Status?.StatusDescription ?? "";
            bool isFinished = statusDesc == "Resolved" || statusDesc == "Closed";
            DateTime endPoint = isFinished ? currentStatus!.Date : DateTime.UtcNow;

            // Agent Work Time: sum how long each agent held the ticket
            var workTimeByAgent = new Dictionary<int, TimeSpan>();

            for (int i = 0; i < assignments.Count; i++)
            {
                var segmentStart = assignments[i].Date;
                var segmentEnd = (i + 1 < assignments.Count) ? assignments[i + 1].Date : endPoint;

                if (segmentEnd < segmentStart) continue;

                var duration = segmentEnd - segmentStart;
                var agentId = assignments[i].UserId;

                if (workTimeByAgent.ContainsKey(agentId))
                    workTimeByAgent[agentId] += duration;
                else
                    workTimeByAgent[agentId] = duration;
            }

            var agentWorkTimes = workTimeByAgent.Select(kv => new AgentWorkTimeDto
            {
                UserId = kv.Key,
                FullName = users.TryGetValue(kv.Key, out var u) ? u.FullName : $"User #{kv.Key}",
                WorkTimeFormatted = FormatDuration(kv.Value)
            }).ToList();

            var totalWorkTime = workTimeByAgent.Values.Aggregate(TimeSpan.Zero, (sum, ts) => sum + ts);

            //Timeline: status changes + assignment changes, merged chronologically
            var timeline = new List<TicketHistoryEventDto>();

            for (int i = 1; i < statusHistory.Count; i++)
            {
                string? changedBy = null;
                if (i - 1 < statusChangeLogs.Count)
                {
                    var performer = await _context.Users.FindAsync(statusChangeLogs[i - 1].PerformedByUserId);
                    changedBy = performer?.FullName;
                }

                timeline.Add(new TicketHistoryEventDto
                {
                    EventType = "StatusChanged",
                    FromValue = statusHistory[i - 1].Status?.StatusDescription ?? "",
                    ToValue = statusHistory[i].Status?.StatusDescription ?? "",
                    ChangedByName = changedBy,
                    Date = statusHistory[i].Date
                });
            }

            for (int i = 1; i < assignments.Count; i++)
            {
                string? changedBy = null;
                if (i < assignLogs.Count)
                {
                    var performer = await _context.Users.FindAsync(assignLogs[i].PerformedByUserId);
                    changedBy = performer?.FullName;
                }

                timeline.Add(new TicketHistoryEventDto
                {
                    EventType = "AssignedAgentChanged",
                    FromValue = users.TryGetValue(assignments[i - 1].UserId, out var fromUser) ? fromUser.FullName : $"User #{assignments[i - 1].UserId}",
                    ToValue = users.TryGetValue(assignments[i].UserId, out var toUser) ? toUser.FullName : $"User #{assignments[i].UserId}",
                    ChangedByName = changedBy,
                    Date = assignments[i].Date
                });
            }

            timeline = timeline.OrderBy(e => e.Date).ToList();

            return new TicketHistoryDto
            {
                TicketId = ticketId,
                CreatedDate = ticket.TicketDate,
                CurrentStatusDescription = statusDesc,
                TotalWorkTimeFormatted = FormatDuration(totalWorkTime),
                AgentWorkTimes = agentWorkTimes,
                Timeline = timeline
            };
        }

        // Formats a TimeSpan into a short human-readable string 
        private static string FormatDuration(TimeSpan span)
        {
            if (span.TotalHours >= 1)
                return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{(int)span.TotalMinutes}m";
        }

        // Formats a resolution-time TimeSpan as days when it's a day or more, otherwise hours/minutes
        private static string FormatResolutionDuration(TimeSpan span)
        {
            if (span.TotalDays >= 1)
                return $"{span.TotalDays:0.0}d";
            if (span.TotalHours >= 1)
                return $"{(int)span.TotalHours}h";
            return $"{(int)span.TotalMinutes}m";
        }
    }
}