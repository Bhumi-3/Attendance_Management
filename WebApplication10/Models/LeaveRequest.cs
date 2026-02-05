using System;
using System.Collections.Generic;

namespace WebApplication10.Models;

public partial class LeaveRequest
{
    public int LeaveId { get; set; }

    public int? EmployeeId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string? LeaveType { get; set; }

    public string? Status { get; set; }

    public int? ApprovedBy { get; set; }

    public string? Comments { get; set; }

    public virtual Employee? ApprovedByNavigation { get; set; }

    public virtual Employee? Employee { get; set; }
}
