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
    // Only logged-in users can access the Index or Details
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly Attendance2Context _context;

        public EmployeesController(Attendance2Context context)
        {
            _context = context;
        }

        // GET: Employees - Accessible by anyone logged in (Staff, Manager, Admin)
        public async Task<IActionResult> Index()
        {
            var attendance2Context = _context.Employees.Include(e => e.Manager).Include(e => e.Role);
            return View(await attendance2Context.ToListAsync());
        }

        // --- CREATE ---
        // Restricted to Administrators only
        [Authorize(Policy = "AdminOnly")]
        public IActionResult Create()
        {
            ViewData["ManagerId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName");
            ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName"); // Show Names, not IDs
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create([Bind("EmployeeId,FirstName,LastName,Email,PasswordHash,Grade,RoleId,ManagerId,IsActive")] Employee employee)
        {
            if (ModelState.IsValid)
            {
                _context.Add(employee);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(employee);
        }
        // GET: Employees/MyProfile
        [Authorize]
        public async Task<IActionResult> MyProfile()
        {
            // Get the ID of the logged-in user
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim)) return NotFound();

            int userId = int.Parse(userIdClaim);

            // Fetch employee details, including their Manager's name
            var employee = await _context.Employees
                .Include(e => e.Manager)
                .FirstOrDefaultAsync(m => m.EmployeeId == userId);

            if (employee == null) return NotFound();

            return View(employee);
        }
        // --- EDIT ---
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            ViewData["ManagerId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName", employee.ManagerId);
            ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName", employee.RoleId);
            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int id, [Bind("EmployeeId,FirstName,LastName,Email,PasswordHash,Grade,RoleId,ManagerId,IsActive")] Employee employee)
        {
            if (id != employee.EmployeeId) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(employee);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(employee);
        }
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var project = await _context.Employees
                .FirstOrDefaultAsync(m => m.EmployeeId == id);

            if (project == null) return NotFound();

            return View(project);
        }

        // --- DELETE ---
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees
                .Include(e => e.Role)
                .FirstOrDefaultAsync(m => m.EmployeeId == id);

            return View(employee);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee != null) _context.Employees.Remove(employee);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
