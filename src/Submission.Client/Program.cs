using System.Net;
using System.Net.Http.Json;

var apiBaseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

// Buoc 1: Lay danh sach bai tap dang mo
var assignments = await http.GetFromJsonAsync<List<AssignmentDto>>("/api/assignments");
var openAssignments = (assignments ?? []).Where(a => a.IsOpen).ToList();

Console.WriteLine("Danh sach bai tap dang mo:");
foreach (var a in openAssignments)
{
    Console.WriteLine($"- {a.Id}: {a.Title}");
}

if (openAssignments.Count == 0)
{
    Console.WriteLine("Khong co bai tap nao dang mo.");
    return;
}

var selectedAssignmentId = openAssignments[0].Id;

// Buoc 2: Tao luot nop moi cho bai tap duoc chon
var createRequest = new CreateSubmissionRequest(
    "SV001",
    "https://example.com/sv001/rest-api");

var createResponse = await http.PostAsJsonAsync(
    $"/api/assignments/{selectedAssignmentId}/submissions",
    createRequest);

if (createResponse.StatusCode != HttpStatusCode.Created)
{
    await PrintApiErrorAsync(createResponse);
    return;
}

var created = await createResponse.Content.ReadFromJsonAsync<SubmissionDto>();
Console.WriteLine($"\nDa tao luot nop: {created?.Id}");
Console.WriteLine($"Trang thai ban dau: {created?.Status}");

// Buoc 3: Doc lai chi tiet luot nop vua tao
if (created is not null)
{
    var detailResponse = await http.GetAsync($"/api/submissions/{created.Id}");
    if (detailResponse.IsSuccessStatusCode)
    {
        var detail = await detailResponse.Content.ReadFromJsonAsync<SubmissionDto>();
        Console.WriteLine($"Doc lai luot nop: {detail?.StudentCode} - {detail?.RepositoryUrl}");
    }
    else
    {
        await PrintApiErrorAsync(detailResponse);
    }
}

// Buoc 4: Gui yeu cau loi (400 BadRequest) de quan sat xu ly ApiError
var invalidResponse = await http.PostAsJsonAsync(
    $"/api/assignments/{selectedAssignmentId}/submissions",
    new CreateSubmissionRequest("", ""));

Console.WriteLine($"\nThu gui yeu cau loi: {(int)invalidResponse.StatusCode} {invalidResponse.StatusCode}");
await PrintApiErrorAsync(invalidResponse);

static async Task PrintApiErrorAsync(HttpResponseMessage response)
{
    var error = await response.Content.ReadFromJsonAsync<ApiError>();
    if (error is not null)
    {
        Console.WriteLine($"{error.Code}: {error.Message}");
    }
    else
    {
        Console.WriteLine($"HTTP {(int)response.StatusCode} ({response.StatusCode})");
    }
}

record AssignmentDto(
    int Id,
    string Title,
    string Description,
    bool IsOpen);

record CreateSubmissionRequest(
    string StudentCode,
    string RepositoryUrl);

record SubmissionDto(
    Guid Id,
    int AssignmentId,
    string StudentCode,
    string RepositoryUrl,
    string Status,
    DateTimeOffset ReceivedAt);

record ApiError(
    string Code,
    string Message);