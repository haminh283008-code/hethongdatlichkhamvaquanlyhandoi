# Cơ sở dữ liệu (PostgreSQL)

```mermaid
erDiagram
    Doctor ||--o{ Slot : có
    Doctor ||--o{ Appointment : khám
    Slot ||--o| Appointment : được đặt
    Doctor ||--o{ QueueState : "hàng đợi theo ngày"

    Doctor { int Id PK  string Name  string Specialty  string Room }
    Slot { int Id PK  int DoctorId FK  date Date  time StartTime  time EndTime  bool IsBooked }
    Appointment { int Id PK  string PatientName  string PatientPhone  int DoctorId FK  int SlotId FK  date Date  int TicketNumber  string Status  datetime CreatedAt }
    QueueState { int Id PK  int DoctorId FK  date Date  int LastIssuedNumber  int CurrentServingNumber }
```

- `Slot`: unique (DoctorId, Date, StartTime).
- `QueueState`: unique (DoctorId, Date) – điều kiện cho `ON CONFLICT` khi cấp số.
- Dữ liệu tối thiểu theo đề: bệnh nhân, bác sĩ, khung giờ, số thứ tự, trạng thái lịch hẹn.