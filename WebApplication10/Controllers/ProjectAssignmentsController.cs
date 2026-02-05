using Microsoft.AspNetCore.Authorization; // Required for Policy-based security
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication10.Models;

namespace WebApplication10.Controllers
{
    [Authorize] // All logged-in users can view assignments
    public class ProjectAssignmentsController : Controller
    {
        private readonly Attendance2Context _context;

        public ProjectAssignmentsController(Attendance2Context context)
        {
            _context = context;
        }

        // GET: ProjectAssignments
        public async Task<IActionResult> Index()
        {
            var assignments = _context.ProjectAssignments
                .Include(p => p.Employee)
                .Include(p => p.Project);
            return View(await assignments.ToListAsync());
        }

        // --- ASSIGN PROJECT (CREATE) ---
        [Authorize(Policy = "Management")] // Only Admin/Managers can assign
        public IActionResult Create()
        {
            // Improved: Show Names instead of just IDs
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName");
            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "ProjectName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "Management")]
        public async Task<IActionResult> Create([Bind("AssignmentId,EmployeeId,ProjectId,AssignedDate")] ProjectAssignment projectAssignment)
        {
            if (ModelState.IsValid)
            {
                _context.Add(projectAssignment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName", projectAssignment.EmployeeId);
            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "ProjectName", projectAssignment.ProjectId);
            return View(projectAssignment);
        }

        // --- EDIT ASSIGNMENT ---
        [Authorize(Policy = "Management")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var projectAssignment = await _context.ProjectAssignments.FindAsync(id);
            if (projectAssignment == null) return NotFound();

            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "FirstName", projectAssignment.EmployeeId);
            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "ProjectName", projectAssignment.ProjectId);
            return View(projectAssignment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "Management")]
        public async Task<IActionResult> Edit(int id, [Bind("AssignmentId,EmployeeId,ProjectId,AssignedDate")] ProjectAssignment projectAssignment)
        {
            if (id != projectAssignment.AssignmentId) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(projectAssignment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(projectAssignment);
        }

        // --- REMOVE ASSIGNMENT (DELETE) ---
        [Authorize(Policy = "AdminOnly")] // Only Admin can remove assignments
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var projectAssignment = await _context.ProjectAssignments
                .Include(p => p.Employee)
                .Include(p => p.Project)
                .FirstOrDefaultAsync(m => m.AssignmentId == id);

            if (projectAssignment == null) return NotFound();

            return View(projectAssignment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var projectAssignment = await _context.ProjectAssignments.FindAsync(id);
            if (projectAssignment != null) _context.ProjectAssignments.Remove(projectAssignment);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}