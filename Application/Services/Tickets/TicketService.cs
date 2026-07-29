using Microsoft.EntityFrameworkCore;
using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Application.Permissions;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class TicketService : ITicketService
    {
        private readonly AppDbContext _context;

        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        public TicketService(AppDbContext context)
        {
            _context = context;
        }

        //API 1: Create a new ticket
        public async Task<TicketDetailDto> CreateTicketAsync(CreateTicketDto dto, int currentUserId, int currentRoleId)
        {
            // Only Employee/Admin can create — IT Agent and Manager are blocked here.
            if (!TicketPermission.CanCreate(currentRoleId))
                throw new UnauthorizedAccessException("You do not have permission to create tickets.");

            var ticket = new Ticket
            {
                TicketDescription = dto.TicketDescription,
                TicketDate = DateTime.UtcNow,
                CategoryId = dto.CategoryId,
                CustomerId = dto.CustomerId,
                UserId = currentUserId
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

            return await GetTicketByIdAsync(ticket.Id, currentUserId, currentRoleId)
                ?? throw new Exception("Failed to load newly created ticket.");
        }

        //Filtered List of Tickets
        public async Task<List<TicketListItemDto>> GetFilteredTicketsAsync(TicketFilterDto filter, int currentUserId, int currentRoleId)
        {
            var query = _context.Tickets.Include(t => t.Category).AsQueryable();

           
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
                // IT Agent: unassigned (new) tickets OR assigned to them
                var visibleIds = latestAssignment
                    .Where(kv => kv.Value == currentUserId)
                    .Select(kv => kv.Key)
                    .ToHashSet();

                var unassignedIds = allTicketIds
                    .Where(id => !latestAssignment.ContainsKey(id))
                    .ToHashSet();

                visibleIds.UnionWith(unassignedIds);
                query = query.Where(t => visibleIds.Contains(t.Id));
            }
            // Manager and Admin: no restriction: They can see everything.

            // Date preset handling: overrides DateFrom/DateTo unless "Custom"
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

                result.Add(new TicketListItemDto
                {
                    Id = ticket.Id,
                    TicketDescription = ticket.TicketDescription,
                    TicketDate = ticket.TicketDate,
                    CategoryDescription = ticket.Category?.CategoryDescription ?? "",
                    CurrentStatusDescription = status?.Status?.StatusDescription ?? "Unknown",
                    CurrentPriorityDescription = priority?.Priority?.PriorityDescription ?? "Unknown",
                    AssignedUserId = assignedUserId == 0 ? null : assignedUserId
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
            if (!isClosed)
            {
                if (currentRoleId == Employee && ticket.UserId != currentUserId)
                    return null;

                if (currentRoleId == ItAgent)
                {
                    bool isUnassigned = currentAssignment == null;
                    bool isMine = currentAssignment?.UserId == currentUserId;
                    if (!isUnassigned && !isMine)
                        return null;
                }
            }

            var priorityHistory = await _context.TicketPriorities
                .Where(tp => tp.TicketId == ticketId)
                .Include(tp => tp.Priority)
                .OrderByDescending(tp => tp.Date)
                .ToListAsync();

            var comments = await _context.TicketComments
                .Where(c => c.TicketId == ticketId)
                .OrderBy(c => c.TicketCommentDate)
                .ToListAsync();

            

            var currentPriority = priorityHistory.FirstOrDefault(); // newest-first list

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
                AssignedUserId = currentAssignment?.UserId,
                StatusHistory = statusHistory.Select(s => new StatusHistoryItemDto
                {
                    StatusDescription = s.Status?.StatusDescription ?? "",
                    Date = s.Date
                }).ToList(),
                Comments = comments.Select(c => new CommentDto
                {
                    TicketCommentText = c.TicketCommentText,
                    TicketCommentDate = c.TicketCommentDate
                }).ToList(),

                //flag to indicate if the ticket is editable based on the current user's role and the ticket's status
                IsEditable = TicketPermission.CanEdit(currentRoleId, currentUserId, ticket, statusDesc)
            };
        }

        //Update the ticket details (description, category, customer) if the user has permission to edit it
        public async Task<bool> UpdateTicketAsync(int ticketId, UpdateTicketDto dto, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            var currentStatus = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderByDescending(ts => ts.Date)
                .FirstOrDefaultAsync();

            var statusDesc = currentStatus?.Status?.StatusDescription ?? "";

            // This is the actual enforcement of "Open = editable
            if (!TicketPermission.CanEdit(currentRoleId, currentUserId, ticket, statusDesc))
                return false;

            ticket.TicketDescription = dto.TicketDescription;
            ticket.CategoryId = dto.CategoryId;
            ticket.CustomerId = dto.CustomerId;

            await _context.SaveChangesAsync();
            return true;
        }

        //change Status of the ticket if the user has permission to change it
        public async Task<bool> ChangeStatusAsync(int ticketId, ChangeStatusDto dto, int currentRoleId)
        {
            if (!TicketPermission.CanChangeStatus(currentRoleId))
                return false;

            var exists = await _context.Tickets.AnyAsync(t => t.Id == ticketId);
            if (!exists) return false;

            //how long did it take to resolve calculable later
            _context.TicketStatuses.Add(new TicketStatus
            {
                TicketId = ticketId,
                StatusId = dto.StatusId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        //Change Priority of the ticket
        public async Task<bool> ChangePriorityAsync(int ticketId, ChangePriorityDto dto, int currentRoleId)
        {
            if (!TicketPermission.CanChangePriority(currentRoleId))
                return false;

            var exists = await _context.Tickets.AnyAsync(t => t.Id == ticketId);
            if (!exists) return false;

            _context.TicketPriorities.Add(new TicketPriority
            {
                TicketId = ticketId,
                PriorityId = dto.PriorityId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        // Assign a ticket — Manager/Admin can assign to anyone;
        // IT Agent can only "take" an unassigned ticket for themselves.
        public async Task<bool> AssignTicketAsync(int ticketId, AssignTicketDto dto, int currentUserId, int currentRoleId)
        {
            var currentAssignment = await _context.TicketUsers
                .Where(tu => tu.TicketId == ticketId)
                .OrderByDescending(tu => tu.Date)
                .FirstOrDefaultAsync();

            int? currentAssignedUserId = currentAssignment?.UserId;

            bool allowed = TicketPermission.CanAssignToAnyone(currentRoleId)
                || (TicketPermission.CanSelfAssign(currentRoleId, currentAssignedUserId) && dto.UserId == currentUserId);

            if (!allowed) return false;

            var exists = await _context.Tickets.AnyAsync(t => t.Id == ticketId);
            if (!exists) return false;

            _context.TicketUsers.Add(new TicketUser
            {
                TicketId = ticketId,
                UserId = dto.UserId,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        //Delete a ticket
        public async Task<bool> DeleteTicketAsync(int ticketId, int currentRoleId)
        {
            if (!TicketPermission.CanDelete(currentRoleId))
                return false;

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            // Cascade delete
            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}