using AutoMapper;
using CanvasBid.Data.Repositories;
using CanvasBid.DTOS.BidDtos;
using CanvasBid.Models;
using CanvasBid.Services.Implementations;

namespace CanvasBid.Services;

public class BidService : IBidService
{
    private readonly IBidRepository _bidRepository;
    private readonly IArtworkRepository _artworkRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;
    private readonly SignalRNotificationService _signalRNotificationService;
    private readonly IMapper _mapper;

    public BidService(
        IBidRepository bidRepository,
        IArtworkRepository artworkRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        SignalRNotificationService signalRNotificationService,
        IMapper mapper)
    {
        _bidRepository = bidRepository;
        _artworkRepository = artworkRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
        _signalRNotificationService = signalRNotificationService;
        _mapper = mapper;
    }

    public async Task<decimal> GetHighestBidAsync(int artworkId)
    {
        var highestBidAmount = await _bidRepository.GetHighestBidAmountAsync(artworkId);
        if (highestBidAmount > 0)
        {
            return highestBidAmount;
        }

        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        return artwork?.StartingPrice ?? 0m;
    }

    public async Task<BidHistoryDto?> GetBidHistoryAsync(int artworkId)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null)
        {
            return null;
        }

        var bids = await _bidRepository.GetBidHistoryAsync(artworkId);
        var bidDtos = _mapper.Map<List<BidDto>>(bids);

        return new BidHistoryDto
        {
            ArtworkId = artwork.Id,
            ArtworkTitle = artwork.Title,
            Bids = bidDtos
        };
    }

    public async Task<(bool success, string message)> PlaceBidAsync(CreateBidDto bidDto, int bidderId)
    {
        var artwork = await _artworkRepository.GetByIdAsync(bidDto.ArtworkId);
        if (artwork == null)
        {
            return (false, "Artwork not found.");
        }

        if (artwork.Status == ArtworkStatus.Rejected || artwork.Status == ArtworkStatus.Pending)
        {
            return (false, "This artwork is not currently open for bidding.");
        }

        if (artwork.Status == ArtworkStatus.Sold)
        {
            return (false, "The auction has already been completed and the artwork is sold.");
        }

        var now = DateTime.UtcNow;
        if (now < artwork.AuctionStartTime)
        {
            return (false, "The auction hasn't started yet.");
        }

        // Keep a very small grace period (5 seconds) strictly for network latency
        var gracePeriod = TimeSpan.FromSeconds(5);
        if (now >= (artwork.AuctionEndTime + gracePeriod))
        {
            return (false, "The auction has already ended.");
        }

        var isValidBid = await _bidRepository.BidExceedsMinimumAsync(artwork.Id, bidDto.Amount);
        if (!isValidBid)
        {
            var currentHighest = await _bidRepository.GetHighestBidAmountAsync(artwork.Id);
            var minRequired = currentHighest > 0 ? currentHighest + 10 : artwork.StartingPrice + 10;
            return (false, $"Your bid is too low. The minimum required bid is ${minRequired:F2}.");
        }

        var previousHighest = await _bidRepository.GetHighestBidAsync(artwork.Id);
        if (previousHighest != null)
        {
            if (previousHighest.BidderId == bidderId)
            {
                return (false, "You are already the highest bidder.");
            }

            previousHighest.IsOutbid = true;
            _bidRepository.Update(previousHighest);

            await _notificationService.SendNotificationAsync(previousHighest.BidderId,
                $"You have been outbid on '{artwork.Title}'.");
        }

        var bid = new Bid
        {
            ArtworkId = artwork.Id,
            BidderId = bidderId,
            Amount = bidDto.Amount,
            BiddingTime = now,
            IsOutbid = false
        };

        await _bidRepository.AddAsync(bid);

        // --- Extension Logic REMOVED ---
        // We no longer extend the auction time automatically when a bid is placed.
        // ------------------------------

        if (artwork.Status == ArtworkStatus.Approved)
        {
            artwork.Status = ArtworkStatus.Active;
        }
        
        _artworkRepository.Update(artwork);
        await _bidRepository.SaveChangesAsync();

        var bidder = await _userRepository.GetByIdAsync(bidderId);
        var bidderName = bidder?.UserName ?? "Bidder";

        await _signalRNotificationService.SendBidUpdateAsync(artwork.Id, bid.Amount, bidderName);
        
        return (true, "Bid placed successfully.");
    }
}
