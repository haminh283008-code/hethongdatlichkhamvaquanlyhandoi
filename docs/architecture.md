# Kiến trúc hệ thống

```mermaid
flowchart LR
    C[Patient Client] -->|REST| API[Appointment API]
    API -->|đọc/ghi| DB[(PostgreSQL)]
    API -->|TicketRequested| Q1[[ticket.requests]]
    API -->|AdvanceQueue| Q2[[queue.advance]]
    Q1 --> W[Queue Worker]
    Q2 --> W
    W -->|cấp số, cập nhật lượt| DB
    W -->|QueueEvent| EX{{clinic.events}}
    API -->|AppointmentCancelled| EX
    EX --> Q3[[notification.events]]
    Q3 --> N[Notification Service]
    N -->|SignalR| C
```

## Quyết định thiết kế

| Vấn đề | Lựa chọn | Lý do |
|---|---|---|
| Cấp số trùng khi nhiều yêu cầu đồng thời | `INSERT ... ON CONFLICT DO UPDATE ... RETURNING` trên bảng `QueueStates` | Tăng bộ đếm nguyên tử trong DB, không cần khóa ở ứng dụng |
| Đặt trùng một khung giờ | `UPDATE Slots SET IsBooked = true WHERE Id = @id AND IsBooked = false` | Chỉ một yêu cầu thắng, các yêu cầu còn lại nhận `409 Conflict` |
| Message bị xử lý lặp | Worker kiểm tra `Status == Pending` trước khi cấp số | Xử lý idempotent |
| Message lỗi | Ack thủ công, lỗi lần 1 → requeue, lỗi lần 2 → bỏ | Tránh vòng lặp vô hạn |
| Command vs Event | Command đi qua queue trực tiếp; Event đi qua topic exchange `clinic.events` | Nhiều consumer có thể đăng ký sự kiện |
| Realtime | SignalR group `doctor-{id}` và `appointment-{id}` | Client chỉ nhận dữ liệu mình quan tâm |

## Trình tự đặt lịch

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Appointment API
    participant D as DB
    participant R as RabbitMQ
    participant W as Queue Worker
    participant N as Notification Service
    C->>A: POST /appointments
    A->>D: giữ chỗ slot, lưu Appointment (Pending)
    A->>R: TicketRequested
    A-->>C: 202 Accepted (appointmentId)
    R->>W: TicketRequested
    W->>D: cấp số, Appointment = Confirmed
    W->>R: QueueEvent TicketIssued
    R->>N: QueueEvent
    N-->>C: SignalR TicketIssued
```