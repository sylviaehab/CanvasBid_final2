using CanvasBid.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanvasBid.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("artists/pending")]
    public async Task<IActionResult> ListPendingArtists()
    {
        var artists = await _adminService.GetPendingArtistsAsync();
        return Ok(artists);
    }

    [HttpPost("artists/{id}/approve")]
    public async Task<IActionResult> ApproveArtist(int id)
    {
        var approved = await _adminService.ApproveArtistAsync(id);
        if (!approved)
        {
            return NotFound(new { message = "Artist not found" });
        }

        return Ok(new { message = "Artist approved" });
    }

    [HttpPost("artists/{id}/reject")]
    public async Task<IActionResult> RejectArtist(int id)
    {
        var rejected = await _adminService.RejectArtistAsync(id);
        if (!rejected)
        {
            return NotFound(new { message = "Artist not found" });
        }

        return Ok(new { message = "Artist rejected" });
    }

    [HttpGet("artworks/pending")]
    public async Task<IActionResult> ListPendingArtworks()
    {
        var artworks = await _adminService.GetPendingArtworksAsync();
        return Ok(artworks);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> SystemStatistics()
    {
        var stats = await _adminService.GetSystemStatsAsync();
        return Ok(stats);
    }
}
