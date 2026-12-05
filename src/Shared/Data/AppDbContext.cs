using ClinicQueue.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Shared.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Slot> Slots => Set<Slot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<QueueState> QueueStates => Set<QueueState>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Doctor>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Specialty).HasMaxLength(100).IsRequired();
            e.Property(x => x.Room).HasMaxLength(50);
        });

        b.Entity<Slot>(e =>
        {
            e.HasIndex(x => new { x.DoctorId, x.Date, x.StartTime }).IsUnique();
            e.HasOne(x => x.Doctor).WithMany(d => d.Slots).HasForeignKey(x => x.DoctorId);
        });

        b.Entity<Appointment>(e =>
        {
            e.Property(x => x.PatientName).HasMaxLength(100).IsRequired();
            e.Property(x => x.PatientPhone).HasMaxLength(20).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.DoctorId, x.Date, x.TicketNumber });
            e.HasIndex(x => x.PatientPhone);
            e.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId);
            e.HasOne(x => x.Slot).WithMany().HasForeignKey(x => x.SlotId);
        });

        b.Entity<QueueState>(e =>
        {
            e.HasIndex(x => new { x.DoctorId, x.Date }).IsUnique();
        });
    }
}