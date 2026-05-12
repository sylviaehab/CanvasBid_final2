using AutoMapper;
using CanvasBid.Models;

using CanvasBid.DTOS.UserDtos;
using CanvasBid.DTOS.ArtworkDtos;
using CanvasBid.DTOS.BidDtos;
using CanvasBid.DTOS.NotificationDtos;
using CanvasBid.DTOS.WatchlistDtos;

namespace CanvasBid.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        
        CreateMap<RegisterUserDto, User>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Username))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => MapUserRole(src.Role)))
            .ForMember(dest => dest.Password, opt => opt.MapFrom(src => src.Password));
        CreateMap<User, UserResponseDto>()
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.UserName))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role.ToString()));

       
        CreateMap<CreateArtworkDto, Artwork>()
            .ForMember(dest => dest.StartingPrice, opt => opt.MapFrom(src => src.InitialPrice))
            .ForMember(dest => dest.BuyNowPrice, opt => opt.MapFrom(src => src.BuyNowPrice > 0 ? src.BuyNowPrice : (decimal?)null));
        CreateMap<UpdateArtworkDto, Artwork>();
        CreateMap<Artwork, ArtworkDto>()
            .ForMember(dest => dest.ArtistId, opt => opt.MapFrom(src => src.ArtistID))
            .ForMember(dest => dest.ArtistName, opt => opt.MapFrom(src => src.Artist.UserName))
            .ForMember(dest => dest.InitialPrice, opt => opt.MapFrom(src => src.StartingPrice))
            .ForMember(dest => dest.CurrentBid, opt => opt.MapFrom(src => src.Bids.Any() ? src.Bids.Max(b => b.Amount) : src.StartingPrice))
            .ForMember(dest => dest.BuyNowPrice, opt => opt.MapFrom(src => src.BuyNowPrice ?? 0m))
            .ForMember(dest => dest.FinalPrice, opt => opt.MapFrom(src => src.finalPrice))
            .ForMember(dest => dest.WinnerId, opt => opt.MapFrom(src => src.WinnerID));

       
        CreateMap<CreateBidDto, Bid>();
        CreateMap<Bid, BidDto>()
            .ForMember(dest => dest.BidderName, opt => opt.MapFrom(src => src.Bidder.UserName));

       
        CreateMap<CreateWatchlistDto, Watchlist>();
        CreateMap<Watchlist, WatchlistItemDto>()
            .ForMember(dest => dest.ArtworkTitle, opt => opt.MapFrom(src => src.artwork.Title));

        // Notification Mappings
        CreateMap<Notification, NotificationDto>()
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.Type.ToString()));
    }

    private static UserRole MapUserRole(string roleString)
    {
        return roleString switch
        {
            "Admin" => UserRole.Admin,
            "Artist" => UserRole.Artist,
            "Buyer" => UserRole.Buyer,
            _ => UserRole.Buyer
        };
    }
}
