using Maskan.API.DTOs.Properties;

namespace Maskan.API.Services
{
    public interface IPropertyService
    {
        Task<IReadOnlyList<PropertyDto>> GetFeaturedAsync(string? currentUserId);
        Task<PropertyPageDto> GetFilteredAsync(PropertyFilterDto filter, string? currentUserId);
        Task<PropertyDto?> GetByIdAsync(int id, string? currentUserId);
        Task<IReadOnlyList<PropertyDto>> GetMyPropertiesAsync(string userId);
        Task<IReadOnlyList<PropertyDto>> GetFavoritesAsync(string userId);
        Task<bool> AddFavoriteAsync(int propertyId, string userId);
        Task RemoveFavoriteAsync(int propertyId, string userId);
        Task<PropertyDto> CreateAsync(CreatePropertyDto dto, string userId);
        Task<PropertyDto?> UpdateAsync(int id, UpdatePropertyDto dto, string userId);
        Task<bool> DeleteAsync(int id, string userId);
    }
}
