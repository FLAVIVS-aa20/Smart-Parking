using Microsoft.EntityFrameworkCore;
using SmartParking.Server.Data;
using SmartParking.Server.Models;

namespace SmartParking.Server.Services;

public class ParkingSlotService
{
    private readonly AppDbContext _db;

    public ParkingSlotService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ParkingSlot>> GetAllSlotsAsync()
    {
        return await _db.ParkingSlots
            .OrderBy(s => s.SlotNumber)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<ParkingSlot>> GetAvailableSlotsAsync()
    {
        return await _db.ParkingSlots
            .Where(s => s.Status == ParkingSlotStatus.Available)
            .OrderBy(s => s.SlotNumber)
            .AsNoTracking()
            .ToListAsync();
    }
}
