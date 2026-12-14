using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartParking.Client.Models;

namespace SmartParking.Client.Services;

public class ApiService
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string? Token { get; private set; }
    public string? UserName { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(Token);

    public event Action? OnAuthStateChanged;

    public ApiService(HttpClient http)
    {
        _http = http;
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(RegisterDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register", dto);
        if (response.IsSuccessStatusCode)
            return (true, null);

        var err = await ReadErrorMessageAsync(response);
        return (false, err ?? "Registration failed.");
    }

    public async Task<(bool Success, string? Error)> LoginAsync(LoginDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", dto);
        if (!response.IsSuccessStatusCode)
        {
            var err = await ReadErrorMessageAsync(response);
            return (false, err ?? "Invalid credentials.");
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(_jsonOptions);
        if (auth is null || string.IsNullOrEmpty(auth.Token))
            return (false, "Invalid server response.");

        Token = auth.Token;
        UserName = auth.FullName;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        OnAuthStateChanged?.Invoke();
        return (true, null);
    }

    public void Logout()
    {
        Token = null;
        UserName = null;
        _http.DefaultRequestHeaders.Authorization = null;
        OnAuthStateChanged?.Invoke();
    }

    public async Task<List<ParkingSlotDto>> GetSlotsAsync(bool availableOnly = false)
    {
        var url = availableOnly ? "api/parking-slots/available" : "api/parking-slots";
        return await _http.GetFromJsonAsync<List<ParkingSlotDto>>(url, _jsonOptions) ?? new();
    }

    public async Task<(bool Success, string? Error)> ReserveSlotAsync(int slotId)
    {
        var response = await _http.PostAsJsonAsync("api/reservations", new CreateReservationDto { ParkingSlotId = slotId });
        if (response.IsSuccessStatusCode)
            return (true, null);

        var err = await ReadErrorMessageAsync(response);
        return (false, err ?? "Could not reserve slot.");
    }

    public async Task<List<ReservationResponseDto>> GetMyReservationsAsync()
    {
        return await _http.GetFromJsonAsync<List<ReservationResponseDto>>("api/reservations/my", _jsonOptions) ?? new();
    }

    public async Task<(bool Success, string? Error)> ReleaseReservationAsync(int reservationId)
    {
        var response = await _http.PostAsync($"api/reservations/{reservationId}/release", null);
        if (response.IsSuccessStatusCode)
            return (true, null);

        var err = await ReadErrorMessageAsync(response);
        return (false, err ?? "Could not release reservation.");
    }

    private static async Task<string?> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            if (json is not null && json.TryGetValue("message", out var msg))
                return msg;
        }
        catch { }
        return null;
    }
}
