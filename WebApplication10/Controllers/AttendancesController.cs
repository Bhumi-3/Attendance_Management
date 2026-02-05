using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication10.Models;

namespace WebApplication10.Controllers
{
    [Authorize]
    public class AttendancesController : Controller
    {
        private readonly Attendance2Context _context;

        public AttendancesController(Attendance2Context context)
        {
            _context = context;
        }

        // Attendance list page (Sidebar -> Attendance Logs)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _context.Attendances
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .OrderByDescending(a => a.AttendanceDate)
                .ToListAsync();

            return View(list);
        }

        // --- ADMIN ACTION: View Pending Requests ---
        [Authorize(Policy = "Management")]
        public async Task<IActionResult> Pending()
        {
            var pendingRequests = await _context.Attendances
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .Where(a => a.Status == "Pending")
                .ToListAsync();

            return View(pendingRequests);
        }

        // --- EMPLOYEE ACTION: Create (With Auto-Approval Logic) ---
        [Authorize(Roles = "Employee")]
        public IActionResult Create()
        {
            var userId = GetCurrentUserId();

            var assignedProjects = _context.ProjectAssignments
                .Where(pa => pa.EmployeeId == userId)
                .Select(pa => pa.Project);

            ViewData["ProjectId"] = new SelectList(assignedProjects, "ProjectId", "ProjectName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Create([Bind("ProjectId,AttendanceDate,HoursWorked")] Attendance attendance)
        {
            var userId = GetCurrentUserId();
            attendance.EmployeeId = userId;

            if (ModelState.IsValid)
            {
                // 1) Is employee assigned to the project?
                bool isAssigned = await _context.ProjectAssignments
                    .AnyAsync(pa => pa.EmployeeId == userId && pa.ProjectId == attendance.ProjectId);

                // 2) Leave clash? (Assuming LeaveRequests.StartDate/EndDate are DateOnly)
                bool hasLeave = await _context.LeaveRequests
                    .AnyAsync(l => l.EmployeeId == userId
                                   && l.Status != "Rejected"
                                   && attendance.AttendanceDate >= l.StartDate
                                   && attendance.AttendanceDate <= l.EndDate);

                attendance.Status = (isAssigned && !hasLeave) ? "Approved" : "Pending";

                // If your model has CreatedAt (DateTime)
                attendance.CreatedAt = DateTime.Now;

                _context.Add(attendance);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(attendance);
        }

        // --- EMPLOYEE ACTION: Edit ---
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = GetCurrentUserId();
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.AttendanceId == id && a.EmployeeId == userId);

            if (attendance == null) return NotFound();

            return View(attendance);
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        // =========================
        // DASHBOARD (DateOnly-safe)
        // =========================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            // Using DateOnly to match your model (fixes DateOnly vs DateTime operator error)
            var today = DateOnly.FromDateTime(DateTime.Today);
            var tomorrow = today.AddDays(1);

            // ---- Top cards (Today's counts) - sequential awaits (avoid DbContext concurrency issues)
            var approvedToday = await _context.Attendances
                .CountAsync(a => a.AttendanceDate >= today
                              && a.AttendanceDate < tomorrow
                              && a.Status == "Approved");

            var pendingToday = await _context.Attendances
                .CountAsync(a => a.AttendanceDate >= today
                              && a.AttendanceDate < tomorrow
                              && a.Status == "Pending");

            var rejectedToday = await _context.Attendances
                .CountAsync(a => a.AttendanceDate >= today
                              && a.AttendanceDate < tomorrow
                              && a.Status == "Rejected");

            // Assuming LeaveRequests dates are also DateOnly (change to DateTime compare if yours are DateTime)
            var onLeaveToday = await _context.LeaveRequests
                .CountAsync(l => l.Status == "Approved"
                              && l.StartDate <= today
                              && l.EndDate >= today);

            // ---- Recent 10 records (latest by AttendanceDate)
            var recent = await _context.Attendances
                .Include(a => a.Employee)
                .Include(a => a.Project)
                .OrderByDescending(a => a.AttendanceDate) // or .OrderByDescending(a => a.CreatedAt) if you prefer and have CreatedAt
                .Take(10)
                .Select(a => new
                {
                    Employee = ((((a.Employee.FirstName ?? "") + " " + (a.Employee.LastName ?? "")).Trim()) == string.Empty)
                                ? (a.Employee.Email ?? "Unknown")
                                : ((a.Employee.FirstName ?? "") + " " + (a.Employee.LastName ?? "")).Trim(),
                    Date = a.AttendanceDate,      // DateOnly
                    Project = a.Project.ProjectName,
                    Status = a.Status
                })
                .ToListAsync();

            // ---- Pass to ViewBag (simple binding in view)
            ViewBag.TodayApproved = approvedToday;
            ViewBag.TodayPending = pendingToday;
            ViewBag.TodayRejected = rejectedToday;
            ViewBag.OnLeaveToday = onLeaveToday;

            ViewBag.Recent = recent;

            return View(); // Views/Attendances/Dashboard.cshtml
        }
    }
}