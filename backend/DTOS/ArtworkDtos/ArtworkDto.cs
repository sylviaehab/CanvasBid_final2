using CanvasBid.Models;

namespace CanvasBid.DTOS.ArtworkDtos
{
public class ArtworkDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal InitialPrice { get; set; }
    public decimal CurrentBid { get; set; } // Added for real-time browse updates
    public decimal BuyNowPrice { get; set; }
    public DateTime AuctionStartTime { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public ArtworkStatus Status { get; set; }
    public int ArtistId { get; set; }
    public string ArtistName { get; set; } = string.Empty;
    public int WinnerId { get; set; }
    public decimal FinalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
}
