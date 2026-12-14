using System.ComponentModel.DataAnnotations;
using SmartParking.Server.Models;

namespace SmartParking.Server.DTOs;

public class CreateReservationDto
{
    [Required]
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
