using System;
using System.Collections.Generic;

namespace MesApi.Data.Entities;

public partial class BaseLine
{
    public int Id { get; set; }

    public int WorkshopId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
