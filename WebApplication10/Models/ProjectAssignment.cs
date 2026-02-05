using System;
using System.Collections.Generic;

namespace WebApplication10.Models;

public partial class ProjectAssignment
{
    public int AssignmentId { get; set; }

    public int? EmployeeId { get; set; }

    public int? ProjectId { get; set; }

    public DateOnly? AssignedDate { get; set; }

    public virtual Employee? Employee { get; set; }

    public virtual Project? Project { get; set; }
}
