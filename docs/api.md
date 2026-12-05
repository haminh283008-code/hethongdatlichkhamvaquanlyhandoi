# Đặc tả API

Base URL: `http://localhost:5001` · Swagger: `/swagger`

| Method | Đường dẫn | Mô tả | Trả về |
|---|---|---|---|
| GET | `/doctors?q=&specialty=` | Tra cứu bác sĩ / phòng khám | 200 |
| GET | `/doctors/{id}/slots?date=&onlyAvailable=` | Khung giờ của bác sĩ trong ngày | 200 / 404 |
| POST | `/appointments` | Đặt lịch, đẩy yêu cầu cấp số vào RabbitMQ | 202 / 400 / 404 / 409 |
| GET | `/appointments/{id}` | Trạng thái lịch hẹn, số thứ tự, số người đang chờ trước | 200 / 404 |
| GET | `/appointments?phone=` | Tra cứu lịch hẹn theo số điện thoại | 200 |
| DELETE | `/appointments/{id}` | Hủy lịch, trả lại khung giờ | 204 / 404 / 409 |
| GET | `/queues/{doctorId}?date=` | Trạng thái hàng đợi hiện tại | 200 / 404 |
| POST | `/queues/{doctorId}/next` | Gọi số tiếp theo (nhân viên) | 202 / 404 |

## Body đặt lịch

```json
{ "patientName": "Nguyễn Văn A", "patientPhone": "0912345678", "doctorId": 1, "slotId": 10 }
```

## Trạng thái lịch hẹn

`Pending` (đã nhận, chờ cấp số) → `Confirmed` (đã có số) → `Serving` (đang khám) → `Completed`; có thể sang `Cancelled`.

## Message RabbitMQ

| Tên | Loại | Nội dung |
|---|---|---|
| `ticket.requests` | queue | `{ appointmentId }` |
| `queue.advance` | queue | `{ doctorId, date }` |
| `clinic.events` | topic exchange | `{ type, doctorId, date, appointmentId, ticketNumber, currentServing, lastIssued, at }` |

Routing key sự kiện: `ticket.issued`, `queue.updated`, `appointment.cancelled`.

## SignalR (`/hubs/queue`)

- Client gọi: `JoinDoctor(doctorId)`, `LeaveDoctor(doctorId)`, `JoinAppointment(appointmentId)`
- Server gửi: `TicketIssued`, `QueueUpdated`, `AppointmentCancelled` (payload là `QueueEvent`)