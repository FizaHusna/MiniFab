using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Models;

namespace MiniFab.Api.Data;

    public class FabDbContext(DbContextOptions<FabDbContext> options) : DbContext(options)
    {
    
    public DbSet<Step> Steps => Set<Step>();

    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Lot> Lots => Set<Lot>();

    public DbSet<LotHistory> LotHistory => Set<LotHistory>();
    public DbSet<Measurement> Measurements => Set<Measurement>();
    public DbSet<EquipmentStateLog> EquipmentStateLogs => Set<EquipmentStateLog>();
    public DbSet<ControlLimit> ControlLimits => Set<ControlLimit>();
    public DbSet<SpcAlarm> SpcAlarms => Set<SpcAlarm>();

    protected override void OnModelCreating(ModelBuilder b)
    {
      b.Entity<Lot>().Property(l => l.State).HasConversion<string>();
      b.Entity<Equipment>().Property(e => e.State).HasConversion<string>();
      b.Entity<EquipmentStateLog>().Property(e => e.State).HasConversion<string>();

      b.Entity<Lot>().HasIndex(l => l.LotNumber).IsUnique();
      b.Entity<Step>().HasIndex(s => s.Sequence).IsUnique();
      b.Entity<Equipment>().HasIndex(e => e.Name).IsUnique();
      // One set of control limits per step
      b.Entity<ControlLimit>().HasIndex(c => c.StepId).IsUnique();
    }

}

    
