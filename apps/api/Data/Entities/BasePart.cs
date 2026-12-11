using System;
using System.Collections.Generic;

namespace MesApi.Data.Entities;

public partial class BasePart
{
    public int Id { get; set; }

    public string PartNo { get; set; } = null!;

    public string PartName { get; set; } = null!;

    public string? Spec { get; set; }

    public string Unit { get; set; } = null!;

    public int SafetyStock { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
