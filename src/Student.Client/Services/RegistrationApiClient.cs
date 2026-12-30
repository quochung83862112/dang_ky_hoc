using System.Net.Http.Json;
using System.Text.Json;
using Shared.Contracts.DTOs;

namespace Student.Client.Services;

public record ApiActionResult<T>(bool Success, T? Data, string? ErrorMessage);

public record AuditLogDto(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string Action,
    Guid? StudentId,
    string? DetailsJson,
    DateTimeOffset CreatedAt);

public class RegistrationApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public RegistrationApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<CourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<CourseDto>>("/courses", JsonOptions, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<StudentDto>> GetStudentsAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<StudentDto>>("/students", JsonOptions, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<RegistrationDto>> GetStudentRegistrationsAsync(
        Guid studentId,
        bool includeCancelled = false,
        CancellationToken cancellationToken = default)
    {
        var url = $"/students/{studentId}/registrations?includeCancelled={includeCancelled.ToString().ToLowerInvariant()}";
        return await _httpClient.GetFromJsonAsync<List<RegistrationDto>>(url, JsonOptions, cancellationToken) ?? [];
    }

    public async Task<ApiActionResult<RegistrationDto>> RegisterAsync(
        Guid studentId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/registrations",
            new CreateRegistrationRequest(studentId, courseId),
            JsonOptions,
            cancellationToken);

        return await ReadActionResultAsync<RegistrationDto>(response, cancellationToken);
    }

    public async Task<ApiActionResult<RegistrationDto>> CancelRegistrationAsync(
        Guid registrationId,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync($"/registrations/{registrationId}", cancellationToken);
        return await ReadActionResultAsync<RegistrationDto>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(
        int limit = 30,
        CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<AuditLogDto>>(
            $"/audit-logs?limit={limit}",
            JsonOptions,
            cancellationToken) ?? [];
    }

    private static async Task<ApiActionResult<T>> ReadActionResultAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            return new ApiActionResult<T>(true, data, null);
        }

        string? message = null;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions, cancellationToken);
            message = problem?.Message ?? problem?.Title;
        }
        catch
        {
            // Ignore malformed error body and fall back to status text.
        }

        return new ApiActionResult<T>(
            false,
            default,
            message ?? $"Yêu cầu thất bại (HTTP {(int)response.StatusCode}).");
    }

    private sealed record ErrorResponse(string? Message, string? Title);
}
