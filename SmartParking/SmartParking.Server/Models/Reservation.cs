namespace SmartParking.Server.Models;

public class Reservation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ParkingSlotId { get; set; }
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAt { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;

    public User User { get; set; } = null!;
    public ParkingSlot ParkingSlot { get; set; } = null!;
}
