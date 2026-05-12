using CanvasBid.Models;
namespace CanvasBid.Data.Repositories;
using CanvasBid.Data;
using Microsoft.EntityFrameworkCore;
public class ArtworkRepository : Repository<Artwork>, IArtworkRepository
{
    public ArtworkRepository(CanvasBidDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Artwork>> artworksByArtistIdAsync(int artistId)
    {
        return await _dbSet.Where(a=>a.ArtistID==artistId)
        .OrderByDescending(a=>a.CreatedAt).ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> GetActiveAuctionsAsync()
    {
        var now = DateTime.UtcNow;
        return await _dbSet
            .Include(a => a.Artist)
            .Include(a => a.Bids)
            .Where(a => (a.Status == ArtworkStatus.Active || a.Status == ArtworkStatus.Approved)
                && a.AuctionStartTime <= now && a.AuctionEndTime > now)
            .OrderByDescending(a=>a.AuctionEndTime).ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> GetArtworksByCategoryAsync(string category)
    {
        return await _dbSet
            .Include(a => a.Artist)
            .Where(a=>a.Category==category && a.Status==ArtworkStatus.Approved)
            .OrderByDescending(a=>a.CreatedAt).ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> GetArtworksByPriceRangeAsync(decimal minPrice, decimal maxPrice)
    {
        return await _dbSet
            .Include(a => a.Artist)
            .Where(a=>a.StartingPrice>=minPrice && a.StartingPrice<=maxPrice && a.Status==ArtworkStatus.Approved)
            .OrderByDescending(a=>a.CreatedAt).ToListAsync();
    }

    public async Task<Artwork?> GetByIdWithDetailsAsync(int id)
    {
         return await _dbSet
            .Include(a => a.Artist)
            .Include(a => a.Bids)
            .Include(a => a.WatchlistedBy)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<Artwork>> GetEndedAuctionsAsync()
    {
        var now = DateTime.UtcNow;
        // Reduced buffer to 10 seconds to declare winner faster, 
        // while still allowing for minimal network latency.
        var safetyBuffer = now.AddSeconds(-10);
        
        return await _dbSet
            .Include(a => a.Artist)
            .Where(a => a.AuctionEndTime <= safetyBuffer && (a.Status == ArtworkStatus.Active || a.Status == ArtworkStatus.Approved))
            .OrderByDescending(a => a.AuctionEndTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> GetPendingApprovalAsync()
    {
        return await _dbSet
            .Include(a => a.Artist)
            .Where(a => a.Status == ArtworkStatus.Pending)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> GetWithBidsAsync(int artworkId)
    {
            return await _dbSet
                .Where(a => a.Id == artworkId)
                .Include(a => a.Bids)
                .ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> SearchByCategoryAsync(string category)
    {
       return await _dbSet
            .Include(a => a.Artist)
            .Where(a => a.Category.Contains(category) && a.Status == ArtworkStatus.Approved)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> SearchByTitleAsync(string title)
    {
        return await _dbSet
            .Include(a => a.Artist)
            .Where(a => a.Title.Contains(title) && a.Status == ArtworkStatus.Approved)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Artwork>> SearchAsync(string? artistName, string? category, string? tags)
    {
        var query = _dbSet
            .Include(a => a.Artist)
            .Where(a => a.Status == ArtworkStatus.Approved || a.Status == ArtworkStatus.Active)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(artistName))
        {
            query = query.Where(a => a.Artist.UserName.Contains(artistName));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(a => a.Category.Contains(category));
        }

        if (!string.IsNullOrWhiteSpace(tags))
        {
            query = query.Where(a => a.Tags.Contains(tags));
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }
}
