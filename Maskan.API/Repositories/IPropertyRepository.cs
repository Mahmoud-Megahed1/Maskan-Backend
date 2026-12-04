using Maskan.API.DTOs.Properties;
using Maskan.API.Entities;

namespace Maskan.API.Repositories
{
    public interface IPropertyRepository : IRepository<Property>
    {
        Task<IReadOnlyList<Property>> GetFeaturedAsync(int count = 6);
        Task<(IReadOnlyList<Property> Items, int TotalCount)> GetFilteredAsync(PropertyFilterDto filter);
        Task<Property?> GetByIdWithDetailsAsync(int id);
        Task<Property?> GetTrackedByIdAsync(int id);
        Task<IReadOnlyList<Property>> GetByOwnerIdAsync(string ownerId);
        Task<IReadOnlyList<Property>> GetFavoritesByUserIdAsync(string userId);
        Task<HashSet<int>> GetFavoritePropertyIdsAsync(string userId, IEnumerable<int> propertyIds);
        Task RemoveFavoriteAsync(int propertyId, string userId);
        Task<District?> GetDistrictWithCityByIdAsync(int districtId);
        Task<District?> FindDistrictByLocationAsync(string locationText);
        Task<IReadOnlyList<Amenity>> GetAmenitiesByNamesAsync(IEnumerable<string> names);
    }
}
