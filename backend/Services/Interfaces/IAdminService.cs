namespace CanvasBid.Services;
using CanvasBid.DTOS.ArtworkDtos;
using CanvasBid.DTOS.UserDtos;
using CanvasBid.DTOS.AdminDtos;

public interface IAdminService
{
    Task<IEnumerable<UserResponseDto>> GetPendingArtistsAsync();
    Task<IEnumerable<ArtworkDto>> GetPendingArtworksAsync();
    Task<bool> ApproveArtistAsync(int artistId);
    Task<bool> RejectArtistAsync(int artistId);
    Task<bool> ApproveArtworkAsync(int artworkId);
    Task<bool> RejectArtworkAsync(int artworkId);
    Task<SystemStatsDto> GetSystemStatsAsync();
}
