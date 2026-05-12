using AutoMapper;
using CanvasBid.Data.Repositories;
using CanvasBid.DTOS.ArtworkDtos;
using CanvasBid.DTOS.UserDtos;
using CanvasBid.DTOS.AdminDtos;
using CanvasBid.Models;

namespace CanvasBid.Services;

public class AdminService : IAdminService
{
    private readonly IUserRepository _userRepository;
    private readonly IArtworkRepository _artworkRepository;
    private readonly IBidRepository _bidRepository;
    private readonly IMapper _mapper;

    public AdminService(
        IUserRepository userRepository, 
        IArtworkRepository artworkRepository, 
        IBidRepository bidRepository,
        IMapper mapper)
    {
        _userRepository = userRepository;
        _artworkRepository = artworkRepository;
        _bidRepository = bidRepository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<UserResponseDto>> GetPendingArtistsAsync()
    {
        var artists = await _userRepository.GetArtistsAsync();
        var pending = artists.Where(a => !a.IsActive);
        return _mapper.Map<IEnumerable<UserResponseDto>>(pending);
    }

    public async Task<IEnumerable<ArtworkDto>> GetPendingArtworksAsync()
    {
        var artworks = await _artworkRepository.GetPendingApprovalAsync();
        return _mapper.Map<IEnumerable<ArtworkDto>>(artworks);
    }

    public async Task<bool> ApproveArtistAsync(int artistId)
    {
        var artist = await _userRepository.GetByIdAsync(artistId);
        if (artist == null || artist.Role != UserRole.Artist)
        {
            return false;
        }

        artist.IsActive = true;
        artist.UpdatedAt = DateTime.UtcNow;
        _userRepository.Update(artist);
        await _userRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RejectArtistAsync(int artistId)
    {
        var artist = await _userRepository.GetByIdAsync(artistId);
        if (artist == null || artist.Role != UserRole.Artist)
        {
            return false;
        }

        artist.IsActive = false;
        artist.UpdatedAt = DateTime.UtcNow;
        _userRepository.Update(artist);
        await _userRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ApproveArtworkAsync(int artworkId)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null)
        {
            return false;
        }

        artwork.Status = ArtworkStatus.Approved;
        var now = DateTime.UtcNow;
        if (artwork.AuctionStartTime <= now && artwork.AuctionEndTime > now)
        {
            artwork.Status = ArtworkStatus.Active;
        }

        artwork.UpdatedAt = DateTime.UtcNow;
        _artworkRepository.Update(artwork);
        await _artworkRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RejectArtworkAsync(int artworkId)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null)
        {
            return false;
        }

        artwork.Status = ArtworkStatus.Rejected;
        artwork.UpdatedAt = DateTime.UtcNow;
        _artworkRepository.Update(artwork);
        await _artworkRepository.SaveChangesAsync();
        return true;
    }

    public async Task<SystemStatsDto> GetSystemStatsAsync()
    {
        var allUsers = await _userRepository.GetAllAsync();
        var allArtworks = await _artworkRepository.GetAllAsync();
        // Since we don't have a direct count in IBidRepository, we'll get all and count
        // or add a count method. For now, let's assume we can get all.
        var allBids = await _bidRepository.GetAllAsync();

        return new SystemStatsDto
        {
            TotalUsers = allUsers.Count(),
            TotalArtists = allUsers.Count(u => u.Role == UserRole.Artist),
            TotalBuyers = allUsers.Count(u => u.Role == UserRole.Buyer),
            TotalArtworks = allArtworks.Count(),
            TotalBids = allBids.Count()
        };
    }
}
