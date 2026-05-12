using AutoMapper;
using CanvasBid.Data.Repositories;
using CanvasBid.DTOS.ArtworkDtos;
using CanvasBid.Models;
using CanvasBid.Services.Implementations;

namespace CanvasBid.Services;

public class ArtworkService : IArtworkService
{
    private readonly IArtworkRepository _artworkRepository;
    private readonly IUserRepository _userRepository;
    private readonly IMapper _mapper;
    private readonly SignalRNotificationService _signalRNotificationService;

    public ArtworkService(
        IArtworkRepository artworkRepository, 
        IUserRepository userRepository, 
        IMapper mapper,
        SignalRNotificationService signalRNotificationService)
    {
        _artworkRepository = artworkRepository;
        _userRepository = userRepository;
        _mapper = mapper;
        _signalRNotificationService = signalRNotificationService;
    }

    public async Task<ArtworkDto?> GetArtworkByIdAsync(int id)
    {
        var artwork = await _artworkRepository.GetByIdWithDetailsAsync(id);
        return artwork == null ? null : _mapper.Map<ArtworkDto>(artwork);
    }

    public async Task<IEnumerable<ArtworkDto>> GetAllArtworksAsync()
    {
        var artworks = await _artworkRepository.SearchAsync(null, null, null);
        return _mapper.Map<IEnumerable<ArtworkDto>>(artworks);
    }

    public async Task<IEnumerable<ArtworkDto>> SearchArtworksAsync(string? artistName, string? category, string? tags)
    {
        var artworks = await _artworkRepository.SearchAsync(artistName, category, tags);
        return _mapper.Map<IEnumerable<ArtworkDto>>(artworks);
    }

    public async Task<ArtworkDto> CreateArtworkAsync(CreateArtworkDto createDto, int artistId)
    {
        var artist = await _userRepository.GetByIdAsync(artistId);
        if (artist == null || artist.Role != UserRole.Artist || !artist.IsActive)
        {
            throw new InvalidOperationException("Invalid artist account");
        }

        var artwork = _mapper.Map<Artwork>(createDto);
        artwork.ArtistID = artistId;
        artwork.Status = ArtworkStatus.Pending;
        artwork.CreatedAt = DateTime.UtcNow;

        await _artworkRepository.AddAsync(artwork);
        await _artworkRepository.SaveChangesAsync();

        return _mapper.Map<ArtworkDto>(artwork);
    }

    public async Task<bool> UpdateArtworkAsync(int artworkId, int artistId, UpdateArtworkDto updateDto)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null || artwork.ArtistID != artistId)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(updateDto.Title)) artwork.Title = updateDto.Title;
        if (!string.IsNullOrWhiteSpace(updateDto.Description)) artwork.Description = updateDto.Description;
        if (!string.IsNullOrWhiteSpace(updateDto.Category)) artwork.Category = updateDto.Category;
        if (!string.IsNullOrWhiteSpace(updateDto.Tags)) artwork.Tags = updateDto.Tags;
        if (!string.IsNullOrWhiteSpace(updateDto.ImageUrl)) artwork.ImageUrl = updateDto.ImageUrl;
        if (updateDto.InitialPrice.HasValue) artwork.StartingPrice = updateDto.InitialPrice.Value;
        if (updateDto.BuyNowPrice.HasValue) artwork.BuyNowPrice = updateDto.BuyNowPrice.Value;
        if (updateDto.AuctionStartTime.HasValue) artwork.AuctionStartTime = updateDto.AuctionStartTime.Value;
        if (updateDto.AuctionEndTime.HasValue) artwork.AuctionEndTime = updateDto.AuctionEndTime.Value;

        artwork.UpdatedAt = DateTime.UtcNow;
        _artworkRepository.Update(artwork);
        await _artworkRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteArtworkAsync(int artworkId, int artistId)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null || artwork.ArtistID != artistId)
        {
            return false;
        }

        _artworkRepository.Delete(artwork);
        await _artworkRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExtendAuctionEndTimeAsync(int artworkId, int artistId, DateTime newEndTime)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null || artwork.ArtistID != artistId)
        {
            return false;
        }

        if (newEndTime <= DateTime.UtcNow)
        {
            return false;
        }

        artwork.AuctionEndTime = newEndTime;
        artwork.UpdatedAt = DateTime.UtcNow;

        // If it was expired, re-activate it
        if (artwork.Status == ArtworkStatus.Expired)
        {
            artwork.Status = ArtworkStatus.Active;
        }

        _artworkRepository.Update(artwork);
        await _artworkRepository.SaveChangesAsync();
        
        await _signalRNotificationService.SendAuctionExtendedAsync(artwork.Id, artwork.AuctionEndTime);
        
        return true;
    }

    public async Task<IEnumerable<ArtworkDto>> GetPendingArtworksAsync()
    {
        var artworks = await _artworkRepository.GetPendingApprovalAsync();
        return _mapper.Map<IEnumerable<ArtworkDto>>(artworks);
    }

    public async Task<bool> UpdateArtworkStatusAsync(int artworkId, ArtworkStatus status)
    {
        var artwork = await _artworkRepository.GetByIdAsync(artworkId);
        if (artwork == null)
        {
            return false;
        }

        var oldStatus = artwork.Status;
        artwork.Status = status;
        var now = DateTime.UtcNow;

        if (status == ArtworkStatus.Approved && artwork.AuctionStartTime <= now && artwork.AuctionEndTime > now)
        {
            artwork.Status = ArtworkStatus.Active;
        }

        if (artwork.AuctionEndTime <= now && (status == ArtworkStatus.Approved || status == ArtworkStatus.Active))
        {
            artwork.Status = ArtworkStatus.Expired;
        }

        artwork.UpdatedAt = DateTime.UtcNow;
        _artworkRepository.Update(artwork);
        await _artworkRepository.SaveChangesAsync();

        if (status == ArtworkStatus.Approved || artwork.Status == ArtworkStatus.Active)
        {
            await _signalRNotificationService.SendNewArtworkApprovedAsync(artwork.Id, artwork.Title);
        }

        return true;
    }
}
