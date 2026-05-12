using CanvasBid.DTOS.BidDtos;

namespace CanvasBid.Services;

public interface IBidService
{
    Task<(bool success, string message)> PlaceBidAsync(CreateBidDto bidDto, int bidderId);
    Task<BidHistoryDto?> GetBidHistoryAsync(int artworkId);
    Task<decimal> GetHighestBidAsync(int artworkId);
}
