using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using WebApplication10.Models;

namespace WebApplication10.Controllers
{
    public class LeaveBalancesController : Controller
    {
        private readonly Attendance2Context _context;

        public LeaveBalancesController(Attendance2Context context)
        {
            _context = context;
        }

        // GET: LeaveBalances
        public async Task<IActionResult> Index()
        {
            // Get Current User ID and Role ID from Claims
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var viewerRoleClaim = User.FindFirst("RoleId")?.Value;
            int viewerRole = !string.IsNullOrEmpty(viewerRoleClaim) ? int.Parse(viewerRoleClaim) : 3;

            IQueryable<LeaveBalance> query = _context.LeaveBalances.Include(l => l.Employee);

            if (viewerRole == 1)
            {
                // Role 1: Administrator sees everything
                return View(await query.ToListAsync());
            }
            else if (viewerRole == 2)
            {
                // Role 2: Manager sees their own balance AND their team's balances
                query = query.Where(l => l.EmployeeId == userId || l.Employee.ManagerId == userId);
            }
            else
            {
                // Role 3: Employee sees only their own balance
                query = query.Where(l => l.EmployeeId == userId);
            }

            return View(await query.ToListAsync());
        }
        // --- MANAGER ACTION: View Team Leave Report ---
        public async Task<IActionResult> TeamReport(DateTime? startDate, DateTime? endDate)
        {
            var managerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Convert incoming DateTime? (from the HTML picker) to DateOnly
            DateOnly start = startDate.HasValue
                ? DateOnly.FromDateTime(startDate.Value)
                : new DateOnly(DateTime.Now.Year, DateTime.Now.Month, 1);

            DateOnly end = endDate.HasValue
                ? DateOnly.FromDateTime(endDate.Value)
                : DateOnly.FromDateTime(DateTime.Now);

            var reportData = await _context.LeaveRequests
                .Include(l => l.Employee)
                .Where(l => l.Employee.ManagerId == managerId
                         && l.Status == "Approved"
                         && l.StartDate >= start
                         && l.EndDate <= end)
                .OrderByDescending(l => l.StartDate)
                .ToListAsync();

            // Pass as strings so the HTML <input type="date"> can read them
            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            return View(reportData);
        }

        // GET: LeaveBalances/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leaveBalance = await _context.LeaveBalances
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(m => m.BalanceId == id);
            if (leaveBalance == null)
            {
                return NotFound();
            }

            return View(leaveBalance);
        }

        // GET: LeaveBalances/Create
        public IActionResult Create()
        {
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "EmployeeId");
            return View();
        }

        // POST: LeaveBalances/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EmployeeId,Year,Month,AnnualLeaveCount")] LeaveBalance leaveBalance)
        {
            if (ModelState.IsValid)
            {
                // 1. Check if a balance record already exists for this Employee, Year, and Month
                var existingBalance = await _context.LeaveBalances
                    .FirstOrDefaultAsync(b => b.EmployeeId == leaveBalance.EmployeeId
                                           && b.Year == leaveBalance.Year
                                           && b.Month == leaveBalance.Month);

                if (existingBalance != null)
                {
                    // 2. ADD the new amount to the existing balance
                    existingBalance.AnnualLeaveCount += leaveBalance.AnnualLeaveCount;
                    _context.Update(existingBalance);
                    TempData["SuccessMessage"] = "Balance updated successfully.";
                }
                else
                {
                    // 3. Create a NEW record if it doesn't exist
                    // (Ensure UsedLeaveCount starts at 0)
                    leaveBalance.UsedLeaveCount = 0;
                    _context.Add(leaveBalance);
                    TempData["SuccessMessage"] = "New balance record created.";
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName", leaveBalance.EmployeeId);
            return View(leaveBalance);
        }

        // GET: LeaveBalances/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leaveBalance = await _context.LeaveBalances.FindAsync(id);
            if (leaveBalance == null)
            {
                return NotFound();
            }
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "EmployeeId", leaveBalance.EmployeeId);
            return View(leaveBalance);
        }

        // POST: LeaveBalances/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BalanceId,EmployeeId,Year,Month,AnnualLeaveCount,UsedLeaveCount")] LeaveBalance leaveBalance)
        {
            if (id != leaveBalance.BalanceId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(leaveBalance);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeaveBalanceExists(leaveBalance.BalanceId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "EmployeeId", leaveBalance.EmployeeId);
            return View(leaveBalance);
        }

        // GET: LeaveBalances/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leaveBalance = await _context.LeaveBalances
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(m => m.BalanceId == id);
            if (leaveBalance == null)
            {
                return NotFound();
            }

            return View(leaveBalance);
        }

        // POST: LeaveBalances/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var leaveBalance = await _context.LeaveBalances.FindAsync(id);
            if (leaveBalance != null)
            {
                _context.LeaveBalances.Remove(leaveBalance);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LeaveBalanceExists(int id)
        {
            return _context.LeaveBalances.Any(e => e.BalanceId == id);
        }
    }
}
