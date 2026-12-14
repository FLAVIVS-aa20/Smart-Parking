using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartParking.Server.Services;

namespace SmartParking.Server.Controllers;

[ApiController]
[Route("api/parking-slots")]
[Authorize]
public class ParkingSlotsController : ControllerBase
{
    private readonly ParkingSlotService _slotService;

    public ParkingSlotsController(ParkingSlotService slotService)
    {
        _slotService = slotService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var slots = await _slotService.GetAllSlotsAsync();
        return Ok(slots);
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable()
    {
        var slots = await _slotService.GetAvailableSlotsAsync();
        return Ok(slots);
    }
}
