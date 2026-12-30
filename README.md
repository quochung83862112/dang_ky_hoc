# Đề tài 02 - Hệ thống đăng ký học phần thời gian thực

## Tổng quan kiến trúc

Hệ thống đăng ký học phần theo kiến trúc Microservices trên nền **.NET 10**, **PostgreSQL**, **gRPC**, **RabbitMQ**, **SignalR** và **Blazor Web App**:

```
Student Client (Blazor) ──REST──> Registration API ──gRPC──> Course Capacity Service ──> PostgreSQL
        ▲                                │
        │ SignalR                        │ RegistrationCreated / RegistrationCancelled
        └──── Notification Service <── RabbitMQ (topic exchange) ──> Audit Worker ──> PostgreSQL (AuditLogs)
```

## Các dịch vụ trong Solution

| Project | Vai trò | Port mặc định |
| --- | --- | --- |
| `src/CourseCapacity.Service` | Quản lý sức chứa lớp học phần, kiểm tra & giữ/trả chỗ nguyên tử qua gRPC (`Protos/capacity.proto`) | `http://localhost:5270` (HTTP/2) |
| `src/Registration.API` | REST API cho sinh viên (`/courses`, `/courses/{id}`, `/registrations`, `/students/{studentId}/registrations`), chống trùng & quá chỗ, phát sự kiện RabbitMQ | `http://localhost:5120` |
| `src/Notification.Service` | Subscriber RabbitMQ (`notification.registration-events`), đẩy số chỗ mới qua SignalR Hub (`/hubs/course-capacity`) | `http://localhost:5056` |
| `src/Audit.Worker` | Subscriber RabbitMQ (`audit.registration-events`), lưu lịch sử thay đổi vào bảng `AuditLogs` | Worker |
| `src/Student.Client` | Giao diện Blazor tương tác thời gian thực với cập nhật chỗ trống trực tiếp qua SignalR | `http://localhost:5130` |
| `src/Shared.Contracts` | DTO, Event contracts (`RegistrationEvent`), cấu hình RabbitMQ và dữ liệu mẫu | Class Library |

## Dữ liệu mẫu tự động seed khi khởi động

- **Học phần**: `CS101` (40 chỗ), `CS202` (35 chỗ), `SE301` (30 chỗ), `DB201` (25 chỗ), `AI401` (2 chỗ — thuận tiện kiểm thử kịch bản hết chỗ).
- **Sinh viên**: `SV001` (Nguyễn Văn An), `SV002` (Trần Thị Bình), `SV003` (Lê Hoàng Cường).

## Hướng dẫn chạy cục bộ

1. **Khởi động PostgreSQL và RabbitMQ bằng Docker Compose**:
   ```bash
   docker compose up -d
   ```
   - PostgreSQL: `localhost:5433` (`course_registration`, user `postgres`, pass `ChangeThisPassword`)
   - RabbitMQ: `localhost:5672` (AMQP), `http://localhost:15672` (UI: `admin` / `ChangeThisPassword`)

2. **Chạy các service** (mỗi service trên 1 terminal):
   ```bash
   dotnet run --project src/CourseCapacity.Service
   dotnet run --project src/Registration.API
   dotnet run --project src/Notification.Service
   dotnet run --project src/Audit.Worker
   dotnet run --project src/Student.Client
   ```

3. **Truy cập giao diện**:
   - Student Client: `http://localhost:5130`
   - Registration OpenAPI (Development): `http://localhost:5120/openapi/v1.json`

4. **Chạy unit & pipeline tests**:
   ```bash
   dotnet test
   ```
