using System.ComponentModel.DataAnnotations;

namespace SmartParking.Client.Models;

public enum ParkingSlotStatus
{
    Available,
    Occupied
}

public enum ReservationStatus
{
    Active,
    Completed
}

public class RegisterDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class ParkingSlotDto
{
    public int Id { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public ParkingSlotStatus Status { get; set; }
}

public class CreateReservationDto
{
    public int ParkingSlotId { get; set; }
}

public class ReservationResponseDto
{
    public int Id { get; set; }
    public int ParkingSlotId { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public DateTime ReservedAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public ReservationStatus Status { get; set; }
}
