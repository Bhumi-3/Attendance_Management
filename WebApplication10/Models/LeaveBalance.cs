using System;
using System.Collections.Generic;

namespace WebApplication10.Models;

public partial class LeaveBalance
{
    public int BalanceId { get; set; }

    public int? EmployeeId { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    public decimal? AnnualLeaveCount { get; set; }

    public decimal? UsedLeaveCount { get; set; }

    public virtual Employee? Employee { get; set; }
}
