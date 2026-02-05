using System.Linq;
using System.Security.Claims; // Needed to get the current Admin's ID
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication10.Models;

namespace WebApplication10.Controllers
{
    [Authorize]
    [Authorize]
    public class LeaveRequestsController : Controller
    {
        private readonly Attendance2Context _context;

        public LeaveRequestsController(Attendance2Context context)
        {
            _context = context;
        }
        // --- EMPLOYEE ACTION: Apply for Leave ---
        [Authorize]
        public async Task<IActionResult> ApplyLeave()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Get the employee's current leave balance for the current year/month
            var balance = await _context.LeaveBalances
                .Where(b => b.EmployeeId == userId)
                .OrderByDescending(b => b.Year).ThenByDescending(b => b.Month)
                .FirstOrDefaultAsync();

            if (balance == null)
            {
                TempData["ErrorMessage"] = "No leave balance found. Please contact HR.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Balance = balance;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyLeave([Bind("StartDate,EndDate,LeaveType,Comments")] LeaveRequest leaveRequest)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            int requestedDays = leaveRequest.EndDate.DayNumber - leaveRequest.StartDate.DayNumber + 1;

            var currentBalance = await _context.LeaveBalances
                .Where(b => b.EmployeeId == userId)
                .OrderByDescending(b => b.Year).ThenByDescending(b => b.Month)
                .FirstOrDefaultAsync();

            if (currentBalance == null || (currentBalance.AnnualLeaveCount) < requestedDays)
            {
                ModelState.AddModelError("", "Insufficient annual leave balance.");
                ViewBag.Balance = currentBalance;
                return View(leaveRequest);
            }

            if (ModelState.IsValid)
            {
                // MOVE balance: Deduct from Pool, Add to Used
                currentBalance.AnnualLeaveCount -= requestedDays;
                currentBalance.UsedLeaveCount += requestedDays;

                leaveRequest.EmployeeId = userId;
                leaveRequest.Status = "Pending";

                _context.Update(currentBalance);
                _context.Add(leaveRequest);
                await _context.SaveChangesAsync();

                return RedirectToAction("Index", "LeaveBalances");
            }
            return View(leaveRequest);
        }
        // --- VIEW TEAM PENDING REQUESTS ---
        public async Task<IActionResult> TeamPending()
        {
            var managerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Get requests only for employees who report to this manager
            var teamRequests = await _context.LeaveRequests
                .Include(l => l.Employee)
                .Where(l => l.Employee.ManagerId == managerId && l.Status == "Pending")
                .ToListAsync();

            return View(teamRequests);
        }

        // --- APPROVE / REJECT ACTION ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessRequest(int id, string decision)
        {
            var managerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var leaveRequest = await _context.LeaveRequests
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.LeaveId == id && l.Employee.ManagerId == managerId);

            if (leaveRequest == null) return Forbid();

            if (decision == "Reject")
            {
                leaveRequest.Status = "Rejected";

                // Calculate days to refund
                int refundDays = leaveRequest.EndDate.DayNumber - leaveRequest.StartDate.DayNumber + 1;

                var currentBalance = await _context.LeaveBalances
                    .Where(b => b.EmployeeId == leaveRequest.EmployeeId)
                    .OrderByDescending(b => b.Year).ThenByDescending(b => b.Month)
                    .FirstOrDefaultAsync();

                if (currentBalance != null)
                {
                    // REVERSE transaction: Deduct from Used, Add back to Annual
                    currentBalance.UsedLeaveCount -= refundDays;
                    currentBalance.AnnualLeaveCount += refundDays;

                    _context.Update(currentBalance);
                }
            }
            else
            {
                leaveRequest.Status = "Approved";
                // No balance change needed here because we already moved the days 
                // during the ApplyLeave step.
            }

            leaveRequest.ApprovedBy = managerId;
            _context.Update(leaveRequest);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(TeamPending));
        }

        // --- ADMIN ACTION: View Pending Leave Requests ---
        [Authorize(Policy = "Management")]
        public async Task<IActionResult> Pending()
        {
            var pending = await _context.LeaveRequests
                .Include(l => l.Employee)
                .Where(l => l.Status == "Pending")
                .OrderBy(l => l.StartDate)
                .ToListAsync();
            return View(pending);
        }

        // --- EMPLOYEE ACTION: Manage Own Leave ---
        [Authorize(Roles = "Employee")]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Create([Bind("StartDate,EndDate,LeaveType,Comments")] LeaveRequest leaveRequest)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            leaveRequest.EmployeeId = userId;
            leaveRequest.Status = "Pending";

            if (ModelState.IsValid)
            {
                _context.Add(leaveRequest);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(leaveRequest);
        }

        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Edit(int? id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var leaveRequest = await _context.LeaveRequests
                .FirstOrDefaultAsync(l => l.LeaveId == id && l.EmployeeId == userId);

            if (leaveRequest == null || leaveRequest.Status != "Pending")
                return BadRequest("You can only edit your own pending requests.");

            return View(leaveRequest);
        }
        [Authorize]
        public async Task<IActionResult> ProjectReport(string period = "day")
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var isAdmin = User.IsInRole("Administrator");

            // 1. Determine Scope
            IQueryable<Attendance> query = _context.Attendances
                .Include(a => a.Employee)
                .Include(a => a.Project);

            if (!isAdmin)
            {
                // Manager check: Get IDs of employees who report to this user
                var subordinates = await _context.Employees
                    .Where(e => e.ManagerId == userId)
                    .Select(e => e.EmployeeId)
                    .ToListAsync();

                if (!subordinates.Any()) return Forbid(); // Not a manager

                query = query.Where(a => subordinates.Contains(a.EmployeeId));
            }

            // 2. Apply Time Filter
            var today = DateTime.Today;
            query = period.ToLower() switch
            {
                "day" => query.Where(a => Convert.ToDateTime(a.AttendanceDate) == today),
                "week" => query.Where(a => Convert.ToDateTime(a.AttendanceDate) >= today.AddDays(-7)),
                "month" => query.Where(a => Convert.ToDateTime(a.AttendanceDate) >= today.AddDays(-30)),
                _ => query.Where(a => Convert.ToDateTime(a.AttendanceDate) == today)
            };

            ViewBag.Period = period;
            return View(await query.ToListAsync());
        }
    }
}