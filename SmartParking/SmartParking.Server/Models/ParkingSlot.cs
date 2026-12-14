namespace SmartParking.Server.Models;

public class ParkingSlot
{
    public int Id { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public ParkingSlotStatus Status { get; set; } = ParkingSlotStatus.Available;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
