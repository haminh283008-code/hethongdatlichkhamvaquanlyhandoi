using ClinicQueue.Shared.Entities;

namespace ClinicQueue.Shared.Data;

public static class SeedData
{
    public static void Seed(AppDbContext db)
    {
        if (!db.Doctors.Any())
        {
            db.Doctors.AddRange(
                new Doctor { Name = "BS. Nguyễn Văn An", Specialty = "Nội tổng quát", Room = "P101" },
                new Doctor { Name = "BS. Trần Thị Bình", Specialty = "Nhi khoa", Room = "P102" },
                new Doctor { Name = "BS. Lê Hoàng Cường", Specialty = "Tim mạch", Room = "P201" },
                new Doctor { Name = "BS. Phạm Thu Hà", Specialty = "Da liễu", Room = "P202" });
            db.SaveChanges();
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var starts = new List<TimeOnly>();
        foreach (var hour in new[] { 8, 9, 10, 11, 13, 14, 15, 16 })
        {
            starts.Add(new TimeOnly(hour, 0));
            starts.Add(new TimeOnly(hour, 30));
        }

        foreach (var doctor in db.Doctors.ToList())
        {
            for (var d = 0; d < 7; d++)
            {
                var date = today.AddDays(d);
                if (db.Slots.Any(s => s.DoctorId == doctor.Id && s.Date == date)) continue;

                foreach (var start in starts)
                {
                    db.Slots.Add(new Slot
                    {
                        DoctorId = doctor.Id,
                        Date = date,
                        StartTime = start,
                        EndTime = start.AddMinutes(30)
                    });
                }
            }
        }
        db.SaveChanges();
    }
}