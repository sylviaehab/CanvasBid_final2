using CanvasBid.Data.Repositories;
using CanvasBid.Models;
using CanvasBid.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CanvasBid.Services.Implementations;

public class AuctionFinalizerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public AuctionFinalizerService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();
            var artworkRepository = scope.ServiceProvider.GetRequiredService<IArtworkRepository>();
            var bidRepository = scope.ServiceProvider.GetRequiredService<IBidRepository>();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var signalRNotificationService = scope.ServiceProvider.GetRequiredService<SignalRNotificationService>();

            var now = DateTime.UtcNow;

            // 1. Finalize ended auctions
            var endedAuctions = await artworkRepository.GetEndedAuctionsAsync();
            foreach (var artwork in endedAuctions)
            {
                if (artwork.Status != ArtworkStatus.Active && artwork.Status != ArtworkStatus.Approved)
                {
                    continue;
                }

                var highestBid = await bidRepository.GetHighestBidAsync(artwork.Id);
                if (highestBid != null)
                {
                    artwork.WinnerID = highestBid.BidderId;
                    artwork.finalPrice = highestBid.Amount;
                    artwork.Status = ArtworkStatus.Sold;
                    artwork.UpdatedAt = now;

                    await notificationService.SendNotificationAsync(highestBid.BidderId,
                        $"You won '{artwork.Title}' for ${highestBid.Amount:F2}. Please check your purchase details.");

                    await signalRNotificationService.SendAuctionEndNotificationAsync(
                        artwork.Id,
                        highestBid.Bidder.UserName);
                }
                else
                {
                    artwork.Status = ArtworkStatus.Expired;
                    artwork.finalPrice = 0m;
                    artwork.UpdatedAt = now;
                }

                artworkRepository.Update(artwork);
            }

            // 2. Start pending approved auctions
            var artworksToStart = await artworkRepository.GetPendingApprovalAsync(); // This name is confusing, but usually gets all non-active/non-sold
            // Actually, let's just get all Approved and check time
            var allArtworks = await artworkRepository.SearchAsync(null, null, null);
            var approvedToStart = allArtworks.Where(a => a.Status == ArtworkStatus.Approved && a.AuctionStartTime <= now && a.AuctionEndTime > now);
            
            foreach (var artwork in approvedToStart)
            {
                artwork.Status = ArtworkStatus.Active;
                artwork.UpdatedAt = now;
                artworkRepository.Update(artwork);
                
                // Broadcast that an auction is now live
                await signalRNotificationService.SendNewArtworkApprovedAsync(artwork.Id, artwork.Title);
            }

            await artworkRepository.SaveChangesAsync();

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
