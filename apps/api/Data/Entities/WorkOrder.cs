using System;
using System.Collections.Generic;

namespace MesApi.Data.Entities;

public partial class WorkOrder
{
    public int Id { get; set; }

    public string OrderNo { get; set; } = null!;

    public int PartId { get; set; }

    public int LineId { get; set; }

    public int PlanQty { get; set; }

    public string Status { get; set; } = null!;

    public DateTime PlanStart { get; set; }

    public DateTime? PlanEnd { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual BaseLine Line { get; set; } = null!;

    public virtual BasePart Part { get; set; } = null!;
}
