using System;
using System.Collections.Generic;

namespace WebApplication10.Models;

public partial class Attendance
{
    public int AttendanceId { get; set; }

    public int? EmployeeId { get; set; }

    public int? ProjectId { get; set; }

    public DateOnly AttendanceDate { get; set; }

    public decimal? HoursWorked { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Employee? Employee { get; set; }

    public virtual Project? Project { get; set; }
}
