using Microsoft.EntityFrameworkCore;
using SmartParking.Server.Data;
using SmartParking.Server.DTOs;
using SmartParking.Server.Models;

namespace SmartParking.Server.Services;

public enum ServiceStatus
{
    Success,
    NotFound,
    Conflict,
    Forbidden,
    BadRequest
}

public class ReservationService
{
    private readonly AppDbContext _db;

    public ReservationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(ServiceStatus Status, ReservationResponseDto? Data, string? Error)> CreateReservationAsync(int userId, int parkingSlotId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == parkingSlotId);
            if (slot is null)
            {
                await transaction.RollbackAsync();
                return (ServiceStatus.NotFound, null, "Parking slot not found.");
            }

            if (slot.Status != ParkingSlotStatus.Available)
            {
                await transaction.RollbackAsync();
                return (ServiceStatus.Conflict, null, "Parking slot is already occupied.");
            }

            var reservation = new Reservation
            {
                UserId = userId,
                ParkingSlotId = slot.Id,
                ReservedAt = DateTime.UtcNow,
                Status = ReservationStatus.Active
            };

            slot.Status = ParkingSlotStatus.Occupied;
            _db.Reservations.Add(reservation);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            var dto = new ReservationResponseDto
            {
                Id = reservation.Id,
                ParkingSlotId = slot.Id,
                SlotNumber = slot.SlotNumber,
                ReservedAt = reservation.ReservedAt,
                ReleasedAt = reservation.ReleasedAt,
                Status = reservation.Status
            };

            return (ServiceStatus.Success, dto, null);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return (ServiceStatus.Conflict, null, "Parking slot was just reserved by another user.");
        }
    }

    public async Task<List<ReservationResponseDto>> GetUserReservationsAsync(int userId)
    {
        return await _db.Reservations
            .Where(r => r.UserId == userId)
            .Include(r => r.ParkingSlot)
            .OrderByDescending(r => r.ReservedAt)
            .Select(r => new ReservationResponseDto
            {
                Id = r.Id,
                ParkingSlotId = r.ParkingSlotId,
                SlotNumber = r.ParkingSlot.SlotNumber,
                ReservedAt = r.ReservedAt,
                ReleasedAt = r.ReleasedAt,
                Status = r.Status
            })
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<(ServiceStatus Status, string? Error)> ReleaseReservationAsync(int userId, int reservationId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var reservation = await _db.Reservations
                .Include(r => r.ParkingSlot)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation is null)
            {
                await transaction.RollbackAsync();
                return (ServiceStatus.NotFound, "Reservation not found.");
            }

            if (reservation.UserId != userId)
            {
                await transaction.RollbackAsync();
                return (ServiceStatus.Forbidden, "You do not own this reservation.");
            }

            if (reservation.Status != ReservationStatus.Active)
            {
                await transaction.RollbackAsync();
                return (ServiceStatus.BadRequest, "Reservation is already completed.");
            }

            reservation.Status = ReservationStatus.Completed;
            reservation.ReleasedAt = DateTime.UtcNow;
            reservation.ParkingSlot.Status = ParkingSlotStatus.Available;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (ServiceStatus.Success, null);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return (ServiceStatus.Conflict, "Could not release reservation due to a database conflict.");
        }
    }
}
