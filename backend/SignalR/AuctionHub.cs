using Microsoft.AspNetCore.SignalR;
using CanvasBid.Data.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace CanvasBid.SignalR;

public class AuctionHub : Hub
{
    private readonly IBidRepository _bidRepository;
    private readonly IArtworkRepository _artworkRepository;

    public AuctionHub(IBidRepository bidRepository, IArtworkRepository artworkRepository)
    {
        _bidRepository = bidRepository;
        _artworkRepository = artworkRepository;
    }

    /// <summary>
    /// User joins an auction room
    /// </summary>
    public async Task JoinAuction(int auctionId)
    {
        try
        {
            var groupName = $"auction_{auctionId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Notify others that user joined
            await Clients.Group(groupName)
                .SendAsync("UserJoined", new
                {
                    message = $"User joined the auction",
                    timestamp = DateTime.UtcNow,
                    activeUsers = await GetActiveUsersCountAsync(auctionId)
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to join auction: {ex.Message}");
        }
    }

    /// <summary>
    /// User leaves an auction room
    /// </summary>
    public async Task LeaveAuction(int auctionId)
    {
        try
        {
            var groupName = $"auction_{auctionId}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            // Notify others that user left
            await Clients.Group(groupName)
                .SendAsync("UserLeft", new
                {
                    message = $"User left the auction",
                    timestamp = DateTime.UtcNow,
                    activeUsers = await GetActiveUsersCountAsync(auctionId)
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to leave auction: {ex.Message}");
        }
    }

    /// <summary>
    /// New bid placed on artwork
    /// </summary>
    public async Task PlaceBid(int auctionId, int bidderId, decimal amount, string bidderName)
    {
        try
        {
            var groupName = $"auction_{auctionId}";

            // Get bid count
            var bidCount = await _bidRepository.GetBidCountAsync(auctionId);

            // Broadcast bid to all users in the auction
            await Clients.Group(groupName)
                .SendAsync("NewBidPlaced", new
                {
                    auctionId = auctionId,
                    bidderId = bidderId,
                    bidderName = bidderName,
                    amount = amount,
                    bidTime = DateTime.UtcNow,
                    totalBids = bidCount + 1,
                    message = $"{bidderName} bid ${amount:F2}"
                });

            // Notify outbid user
            await Clients.All
                .SendAsync("BidUpdate", new
                {
                    auctionId = auctionId,
                    currentBid = amount,
                    highestBidder = bidderName
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to place bid: {ex.Message}");
        }
    }

    /// <summary>
    /// Auction is about to end (countdown)
    /// </summary>
    public async Task AuctionCountdown(int auctionId, int secondsRemaining)
    {
        try
        {
            var groupName = $"auction_{auctionId}";

            await Clients.Group(groupName)
                .SendAsync("AuctionEnding", new
                {
                    auctionId = auctionId,
                    secondsRemaining = secondsRemaining,
                    message = secondsRemaining > 60
                        ? $"Auction ends in {secondsRemaining / 60} minutes"
                        : $"Auction ends in {secondsRemaining} seconds"
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Countdown error: {ex.Message}");
        }
    }

    /// <summary>
    /// Auction has ended
    /// </summary>
    public async Task AuctionEnded(int auctionId, int? winnerId, string? winnerName, decimal finalPrice)
    {
        try
        {
            var groupName = $"auction_{auctionId}";

            await Clients.Group(groupName)
                .SendAsync("AuctionClosed", new
                {
                    auctionId = auctionId,
                    winnerId = winnerId,
                    winnerName = winnerName,
                    finalPrice = finalPrice,
                    message = $"Auction ended! Winner: {winnerName} at ${finalPrice:F2}"
                });

            // Remove group (auction is over)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Auction closure error: {ex.Message}");
        }
    }

    /// <summary>
    /// Send message in auction chat
    /// </summary>
    public async Task SendMessage(int auctionId, string userName, string message)
    {
        try
        {
            // Strict check: Only Buyers can send messages
            if (!Context.User.IsInRole("Buyer"))
            {
                await Clients.Caller.SendAsync("Error", "Only buyers are allowed to participate in the chat.");
                return;
            }

            var groupName = $"auction_{auctionId}";

            await Clients.Group(groupName)
                .SendAsync("ReceiveMessage", new
                {
                    userName = userName,
                    message = message,
                    timestamp = DateTime.UtcNow
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Message send failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Get auction status/details
    /// </summary>
    public async Task GetAuctionStatus(int auctionId)
    {
        try
        {
            var artwork = await _artworkRepository.GetByIdWithDetailsAsync(auctionId);

            if (artwork == null)
            {
                await Clients.Caller.SendAsync("Error", "Auction not found");
                return;
            }

            var highestBid = await _bidRepository.GetHighestBidAsync(auctionId);
            var bidCount = artwork.Bids.Count;

            await Clients.Caller
                .SendAsync("AuctionStatus", new
                {
                    auctionId = artwork.Id,
                    title = artwork.Title,
                    currentBid = highestBid?.Amount ?? artwork.StartingPrice,
                    initialPrice = artwork.StartingPrice,
                    buyNowPrice = (decimal?)null,
                    bidCount = bidCount,
                    auctionStartTime = artwork.AuctionStartTime,
                    auctionEndTime = artwork.AuctionEndTime,
                    status = artwork.Status.ToString()
                });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to get status: {ex.Message}");
        }
    }

    /// <summary>
    /// User disconnects
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await Clients.All
            .SendAsync("UserDisconnected", new
            {
                message = "User disconnected",
                timestamp = DateTime.UtcNow
            });

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Helper: Get active users in auction
    /// </summary>
    private async Task<int> GetActiveUsersCountAsync(int auctionId)
    {
        var groupName = $"auction_{auctionId}";
        // This is a simplified approach - in production, you'd track this properly
        return 1; // Placeholder
    }
}