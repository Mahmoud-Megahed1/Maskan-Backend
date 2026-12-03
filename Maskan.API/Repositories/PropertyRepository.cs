using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;
using Maskan.API.DTOs.Properties;
using Maskan.API.Entities;

namespace Maskan.API.Repositories
{
    public class PropertyRepository : Repository<Property>, IPropertyRepository
    {
        public PropertyRepository(ApplicationDbContext context) : base(context)
        {
        }

        private IQueryable<Property> BuildDetailedQuery()
        {
            return _context.Properties
                .AsNoTrackingWithIdentityResolution()
                .AsSplitQuery()
                .Include(p => p.District).ThenInclude(d => d.City)
                .Include(p => p.Owner)
                .Include(p => p.PropertyImages)
                .Include(p => p.PropertyAmenities).ThenInclude(pa => pa.Amenity)
                .Include(p => p.Favorites);
        }

        public async Task<(IReadOnlyList<Property> Items, int TotalCount)> GetFilteredAsync(PropertyFilterDto filter)
        {
            var query = BuildDetailedQuery().Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var terms = filter.Query
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(t => !t.Equals("egypt", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (terms.Count > 0)
                {
                    var primaryRaw = terms[0];
                    var primaryLower = primaryRaw.ToLower();
                    var secondaryRaw = terms.Count > 1 ? terms[1] : primaryRaw;
                    var secondaryLower = secondaryRaw.ToLower();

                    query = query.Where(p =>
                        p.Title.ToLower().Contains(primaryLower) ||
                        p.Description.ToLower().Contains(primaryLower) ||
                        p.District.DistrictNameAr.Contains(primaryRaw) ||
                        p.District.DistrictNameEn.ToLower().Contains(primaryLower) ||
                        p.District.City.CityNameAr.Contains(primaryRaw) ||
                        p.District.City.CityNameEn.ToLower().Contains(primaryLower) ||
                        p.District.DistrictNameEn.ToLower().Contains(secondaryLower) ||
                        p.District.City.CityNameEn.ToLower().Contains(secondaryLower));
                }
            }

            if (!string.IsNullOrWhiteSpace(filter.ListingType))
                query = query.Where(p => p.ListingType.ToLower() == filter.ListingType.Trim().ToLower());
            if (!string.IsNullOrWhiteSpace(filter.PropertyType))
                query = query.Where(p => p.PropertyType.ToLower() == filter.PropertyType.Trim().ToLower());
            if (!string.IsNullOrWhiteSpace(filter.Category))
                query = query.Where(p => p.Category.ToLower() == filter.Category.Trim().ToLower());
            if (filter.MinPrice.HasValue)
                query = query.Where(p => p.Price >= filter.MinPrice.Value);
            if (filter.MaxPrice.HasValue)
                query = query.Where(p => p.Price <= filter.MaxPrice.Value);
            if (filter.Bedrooms is > 0)
                query = query.Where(p => p.Bedrooms >= filter.Bedrooms.Value);

            var totalCount = await query.CountAsync();
            var page = filter.Page < 1 ? 1 : filter.Page;
            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<IReadOnlyList<Property>> GetFeaturedAsync(int count = 6)
            => await BuildDetailedQuery()
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .Take(count)
                .ToListAsync();

        public async Task<Property?> GetByIdWithDetailsAsync(int id)
            => await BuildDetailedQuery()
                .FirstOrDefaultAsync(p => p.PropertyId == id && p.IsActive);

        public async Task<Property?> GetTrackedByIdAsync(int id)
            => await _context.Properties
                .Include(p => p.PropertyImages)
                .Include(p => p.PropertyAmenities)
                .FirstOrDefaultAsync(p => p.PropertyId == id && p.IsActive);

        public async Task<IReadOnlyList<Property>> GetByOwnerIdAsync(string ownerId)
            => await BuildDetailedQuery()
                .Where(p => p.OwnerId == ownerId && p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

        public async Task<IReadOnlyList<Property>> GetFavoritesByUserIdAsync(string userId)
            => await BuildDetailedQuery()
                .Where(p => p.IsActive && p.Favorites.Any(f => f.UserId == userId))
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

        public async Task<District?> FindDistrictByLocationAsync(string locationText)
        {
            var raw = locationText.Trim();
            var q = raw.ToLower();
            if (!string.IsNullOrEmpty(q))
            {
                var firstPart = q.Split(',')[0].Trim();
                var rawFirst = raw.Split(',')[0].Trim();
                var matched = await _context.Districts
                    .AsNoTracking()
                    .Include(d => d.City)
                    .FirstOrDefaultAsync(d =>
                        d.DistrictNameAr.Contains(rawFirst) ||
                        d.DistrictNameEn.ToLower().Contains(firstPart) ||
                        d.City.CityNameAr.Contains(rawFirst) ||
                        d.City.CityNameEn.ToLower().Contains(firstPart));
                if (matched != null) return matched;
            }
            return await _context.Districts.AsNoTracking().FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<Amenity>> GetAmenitiesByNamesAsync(IEnumerable<string> names)
        {
            var list = names.ToList();
            if (list.Count == 0) return [];
            return await _context.Amenities
                .AsNoTracking()
                .Where(a => list.Contains(a.NameEn) || list.Contains(a.NameAr))
                .ToListAsync();
        }
    }
}
