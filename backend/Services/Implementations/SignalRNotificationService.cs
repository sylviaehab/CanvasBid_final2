using CanvasBid.SignalR;
using Microsoft.AspNetCore.SignalR;

namespace CanvasBid.Services.Implementations;

public class SignalRNotificationService
{
    private readonly IHubContext<AuctionHub> _hubContext;

    public SignalRNotificationService(IHubContext<AuctionHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendBidUpdateAsync(int artworkId, decimal newBidAmount, string bidderName)
    {
        await _hubContext.Clients.Group($"auction_{artworkId}")
            .SendAsync("NewBidPlaced", new 
            { 
                auctionId = artworkId, 
                amount = newBidAmount, 
                bidderName = bidderName,
                message = $"{bidderName} placed a bid of ${newBidAmount:F2}",
                timestamp = DateTime.UtcNow
            });
    }

    public async Task SendAuctionExtendedAsync(int artworkId, DateTime newEndTime)
    {
        await _hubContext.Clients.Group($"auction_{artworkId}")
            .SendAsync("AuctionExtended", new 
            { 
                auctionId = artworkId, 
                newEndTime = newEndTime,
                message = "The auction has been extended due to recent bidding activity."
            });
    }

    public async Task SendNewArtworkApprovedAsync(int artworkId, string title)
    {
        await _hubContext.Clients.All
            .SendAsync("NewArtworkAvailable", new 
            { 
                artworkId = artworkId, 
                title = title,
                message = $"New artwork '{title}' is now available for bidding!" 
            });
    }

    public async Task SendAuctionEndNotificationAsync(int artworkId, string winnerName)
    {
        await _hubContext.Clients.Group($"auction_{artworkId}")
            .SendAsync("AuctionClosed", new { auctionId = artworkId, winnerName = winnerName });
    }
}
