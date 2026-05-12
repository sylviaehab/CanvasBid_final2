using CanvasBid.DTOS.BidDtos;
using CanvasBid.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CanvasBid.Controllers;

[ApiController]
[Route("api/bids")]
public class BidController : ControllerBase
{
    private readonly IBidService _bidService;

    public BidController(IBidService bidService)
    {
        _bidService = bidService;
    }

    [HttpPost]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> PlaceBid([FromBody] CreateBidDto bidDto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var result = await _bidService.PlaceBidAsync(bidDto, int.Parse(userId));
        if (!result.success)
        {
            return BadRequest(new { message = result.message });
        }

        return Ok(new { message = result.message });
    }

    [HttpGet("artwork/{artworkId}")]
    public async Task<IActionResult> GetBidHistory(int artworkId)
    {
        var history = await _bidService.GetBidHistoryAsync(artworkId);
        if (history == null)
        {
            return NotFound(new { message = "Artwork not found" });
        }

        return Ok(history);
    }

    [HttpGet("highest/{artworkId}")]
    public async Task<IActionResult> GetHighestBid(int artworkId)
    {
        var highestBid = await _bidService.GetHighestBidAsync(artworkId);
        return Ok(new { highestBid });
    }
}
