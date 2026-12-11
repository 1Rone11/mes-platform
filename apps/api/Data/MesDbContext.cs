using System;
using System.Collections.Generic;
using MesApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MesApi.Data;

public partial class MesDbContext : DbContext
{
    public MesDbContext(DbContextOptions<MesDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BaseLine> BaseLines { get; set; }

    public virtual DbSet<BasePart> BaseParts { get; set; }

    public virtual DbSet<WorkOrder> WorkOrders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BaseLine>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("base_line_pkey");

            entity.ToTable("base_line");

            entity.HasIndex(e => e.Code, "base_line_code_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .HasColumnName("code");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");
        });

        modelBuilder.Entity<BasePart>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("base_part_pkey");

            entity.ToTable("base_part");

            entity.HasIndex(e => e.PartNo, "base_part_part_no_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.PartName)
                .HasMaxLength(60)
                .HasColumnName("part_name");
            entity.Property(e => e.PartNo)
                .HasMaxLength(30)
                .HasColumnName("part_no");
            entity.Property(e => e.SafetyStock)
                .HasDefaultValue(0)
                .HasColumnName("safety_stock");
            entity.Property(e => e.Spec)
                .HasMaxLength(60)
                .HasColumnName("spec");
            entity.Property(e => e.Unit)
                .HasMaxLength(10)
                .HasDefaultValueSql("'PCS'::character varying")
                .HasColumnName("unit");
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("work_order_pkey");

            entity.ToTable("work_order");

            entity.HasIndex(e => e.OrderNo, "work_order_order_no_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.LineId).HasColumnName("line_id");
            entity.Property(e => e.OrderNo)
                .HasMaxLength(30)
                .HasColumnName("order_no");
            entity.Property(e => e.PartId).HasColumnName("part_id");
            entity.Property(e => e.PlanEnd)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("plan_end");
            entity.Property(e => e.PlanQty).HasColumnName("plan_qty");
            entity.Property(e => e.PlanStart)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("plan_start");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasColumnName("status");

            entity.HasOne(d => d.Line).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.LineId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_order_line_id_fkey");

            entity.HasOne(d => d.Part).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.PartId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_order_part_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
