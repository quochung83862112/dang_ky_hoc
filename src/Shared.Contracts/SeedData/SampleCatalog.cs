namespace Shared.Contracts.SeedData;

public static class SampleCatalog
{
    public static readonly IReadOnlyList<SeedCourse> Courses =
    [
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111101"),
            "CS101",
            "Nhập môn Lập trình (Introduction to Programming)",
            3,
            "Lập trình cơ bản với C# và giải quyết vấn đề.",
            40),
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111102"),
            "CS202",
            "Cấu trúc dữ liệu & Giải thuật (Data Structures & Algorithms)",
            4,
            "Danh sách, cây, đồ thị, sắp xếp và tìm kiếm.",
            35),
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111103"),
            "SE301",
            "Kiến trúc Microservices & Hệ phân tán",
            3,
            "Thiết kế hệ thống phân tán với REST, gRPC, RabbitMQ và SignalR.",
            30),
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111104"),
            "DB201",
            "Hệ quản trị Cơ sở dữ liệu PostgreSQL",
            3,
            "Mô hình quan hệ, giao dịch ACID, tối ưu truy vấn và chỉ mục.",
            25),
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111105"),
            "AI401",
            "Trí tuệ nhân tạo ứng dụng (Applied AI)",
            3,
            "Học máy, xử lý ngôn ngữ tự nhiên và triển khai mô hình.",
            2)
    ];

    public static readonly IReadOnlyList<SeedStudent> Students =
    [
        new(
            Guid.Parse("22222222-2222-2222-2222-222222222201"),
            "SV001",
            "Nguyễn Văn An",
            "an.nguyen@student.edu.vn"),
        new(
            Guid.Parse("22222222-2222-2222-2222-222222222202"),
            "SV002",
            "Trần Thị Bình",
            "binh.tran@student.edu.vn"),
        new(
            Guid.Parse("22222222-2222-2222-2222-222222222203"),
            "SV003",
            "Lê Hoàng Cường",
            "cuong.le@student.edu.vn")
    ];
}

public record SeedCourse(
    Guid Id,
    string CourseCode,
    string Name,
    int Credits,
    string Description,
    int DefaultCapacity);

public record SeedStudent(
    Guid Id,
    string StudentCode,
    string FullName,
    string Email);
