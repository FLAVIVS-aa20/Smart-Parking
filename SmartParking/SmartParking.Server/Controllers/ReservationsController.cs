using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartParking.Server.DTOs;
using SmartParking.Server.Services;

namespace SmartParking.Server.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly ReservationService _reservationService;

    public ReservationsController(ReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReservationDto dto)
    {
        var userId = GetCurrentUserId();
        var (status, data, error) = await _reservationService.CreateReservationAsync(userId, dto.ParkingSlotId);

        return status switch
        {
            ServiceStatus.Success => CreatedAtAction(nameof(GetMy), data),
            ServiceStatus.NotFound => NotFound(new { message = error }),
            ServiceStatus.Conflict => Conflict(new { message = error }),
            _ => BadRequest(new { message = error })
        };
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy()
    {
        var userId = GetCurrentUserId();
        var reservations = await _reservationService.GetUserReservationsAsync(userId);
        return Ok(reservations);
    }

    [HttpPost("{id:int}/release")]
    public async Task<IActionResult> Release(int id)
    {
        var userId = GetCurrentUserId();
        var (status, error) = await _reservationService.ReleaseReservationAsync(userId, id);

        return status switch
        {
            ServiceStatus.Success => Ok(new { message = "Reservation released." }),
            ServiceStatus.NotFound => NotFound(new { message = error }),
            ServiceStatus.Forbidden => Forbid(),
            ServiceStatus.BadRequest => BadRequest(new { message = error }),
            _ => Conflict(new { message = error })
        };
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID claim missing.");
        return int.Parse(claim);
    }
}
