using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Maskan.API.DTOs.Properties;
using Maskan.API.DTOs.Valuation;
using Maskan.API.Entities;
using Maskan.API.Repositories;

namespace Maskan.API.Services
{
    public class PropertyService : IPropertyService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;
        private readonly IValuationService _valuationService;

        public PropertyService(IUnitOfWork unitOfWork, IFileService fileService, IValuationService valuationService)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
            _valuationService = valuationService;
        }

        public async Task<IReadOnlyList<PropertyDto>> GetFeaturedAsync(string? currentUserId)
        {
            var properties = await _unitOfWork.Properties.GetFeaturedAsync();
            return await BuildDtosWithFavoritesAsync(properties, currentUserId);
        }

        public async Task<PropertyPageDto> GetFilteredAsync(PropertyFilterDto filter, string? currentUserId)
        {
            var (items, totalCount) = await _unitOfWork.Properties.GetFilteredAsync(filter);
            return new PropertyPageDto
            {
                Items = await BuildDtosWithFavoritesAsync(items, currentUserId),
                Total = totalCount
            };
        }

        public async Task<PropertyDto?> GetByIdAsync(int id, string? currentUserId)
        {
            var property = await _unitOfWork.Properties.GetByIdWithDetailsAsync(id);
            if (property == null) return null;
            var isSaved = !string.IsNullOrEmpty(currentUserId)
                && (await _unitOfWork.Properties.GetFavoritePropertyIdsAsync(currentUserId, [property.PropertyId])).Contains(property.PropertyId);
            return MapToDto(property, isSaved);
        }

        public async Task<IReadOnlyList<PropertyDto>> GetMyPropertiesAsync(string userId)
        {
            var properties = await _unitOfWork.Properties.GetByOwnerIdAsync(userId);
            return await BuildDtosWithFavoritesAsync(properties, userId);
        }

        public async Task<IReadOnlyList<PropertyDto>> GetFavoritesAsync(string userId)
        {
            var properties = await _unitOfWork.Properties.GetFavoritesByUserIdAsync(userId);
            return properties.Select(p => MapToDto(p, isSaved: true)).ToList();
        }

        public async Task<bool> AddFavoriteAsync(int propertyId, string userId)
        {
            var exists = await _unitOfWork.Properties.AnyAsync(p => p.PropertyId == propertyId && p.IsActive);
            if (!exists) return false;

            var favRepo = _unitOfWork.Repository<Favorite>();
            var alreadySaved = await favRepo.AnyAsync(f => f.PropertyId == propertyId && f.UserId == userId);
            if (!alreadySaved)
            {
                try
                {
                    await favRepo.AddAsync(new Favorite { PropertyId = propertyId, UserId = userId });
                    await _unitOfWork.CompleteAsync();
                }
                catch (DbUpdateException)
                {
                    var confirmed = await favRepo.AnyAsync(f => f.PropertyId == propertyId && f.UserId == userId);
                    if (!confirmed) throw;
                }
            }
            return true;
        }

        public async Task RemoveFavoriteAsync(int propertyId, string userId)
        {
            await _unitOfWork.Properties.RemoveFavoriteAsync(propertyId, userId);
        }

        public async Task<PropertyDto> CreateAsync(CreatePropertyDto dto, string userId)
        {
            var district = await ResolveDistrictAsync(dto);
            var property = new Property
            {
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                PropertyType = dto.Type.Trim(),
                ListingType = dto.ListingType.Trim().ToLower(),
                Category = dto.Category.Trim().ToLower(),
                Price = dto.Price,
                Area = dto.Area,
                Bedrooms = dto.Beds,
                Bathrooms = dto.Baths,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                DistrictId = district.DistrictId,
                OwnerId = userId,
                CreatedAt = DateTime.UtcNow
            };

            var amenityNames = ParseAmenityNames(dto.Amenities);
            var matchedAmenities = await _unitOfWork.Properties.GetAmenitiesByNamesAsync(amenityNames);
            var canonicalAmenities = matchedAmenities.Count > 0
                ? matchedAmenities.Select(a => a.NameEn).ToList()
                : amenityNames;

            var savedFiles = new List<string>();
            try
            {
                await AttachValuationAsync(property, district, canonicalAmenities);
                await AppendImagesAsync(property, dto.Images, savedFiles);
                AttachMatchedAmenities(property, matchedAmenities);

                await _unitOfWork.Properties.AddAsync(property);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                CleanupFiles(savedFiles);
                throw;
            }

            var created = await _unitOfWork.Properties.GetByIdWithDetailsAsync(property.PropertyId);
            return MapToDto(created!, isSaved: false);
        }

        public async Task<PropertyDto?> UpdateAsync(int id, UpdatePropertyDto dto, string userId)
        {
            var property = await _unitOfWork.Properties.GetTrackedByIdAsync(id);
            if (property == null) return null;

            if (property.OwnerId != userId)
                throw new UnauthorizedAccessException("You do not have permission to modify this property.");

            var district = await ResolveDistrictAsync(dto);
            property.DistrictId = district.DistrictId;
            property.Title = dto.Title.Trim();
            property.Description = dto.Description.Trim();
            property.PropertyType = dto.Type.Trim();
            property.ListingType = dto.ListingType.Trim().ToLower();
            property.Category = dto.Category.Trim().ToLower();
            property.Price = dto.Price;
            property.Area = dto.Area;
            property.Bedrooms = dto.Beds;
            property.Bathrooms = dto.Baths;
            property.Latitude = dto.Latitude;
            property.Longitude = dto.Longitude;

            var obsoleteFiles = CollectRemovedImagePaths(property, dto.KeepImages);
            var newlySavedFiles = new List<string>();

            try
            {
                await AppendImagesAsync(property, dto.Images, newlySavedFiles);
                if (property.PropertyImages.Count > 0 && !property.PropertyImages.Any(i => i.IsPrimary))
                    property.PropertyImages.First().IsPrimary = true;

                var amenityNames = ParseAmenityNames(dto.Amenities);
                var matchedAmenities = await _unitOfWork.Properties.GetAmenitiesByNamesAsync(amenityNames);
                var canonicalAmenities = matchedAmenities.Count > 0
                    ? matchedAmenities.Select(a => a.NameEn).ToList()
                    : amenityNames;

                SyncMatchedAmenities(property, matchedAmenities);
                await AttachValuationAsync(property, district, canonicalAmenities);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                CleanupFiles(newlySavedFiles);
                throw;
            }

            CleanupFiles(obsoleteFiles);

            return await GetByIdAsync(id, userId);
        }

        public async Task<bool> DeleteAsync(int id, string userId)
        {
            var property = await _unitOfWork.Properties.GetTrackedByIdAsync(id);
            if (property == null) return false;

            if (property.OwnerId != userId)
                throw new UnauthorizedAccessException("You do not have permission to delete this property.");

            property.IsActive = false;
            await _unitOfWork.CompleteAsync();
            return true;
        }

        private async Task<List<PropertyDto>> BuildDtosWithFavoritesAsync(IReadOnlyList<Property> properties, string? currentUserId)
        {
            if (properties.Count == 0) return [];
            var savedIds = !string.IsNullOrEmpty(currentUserId)
                ? await _unitOfWork.Properties.GetFavoritePropertyIdsAsync(currentUserId, properties.Select(p => p.PropertyId))
                : [];
            return properties.Select(p => MapToDto(p, savedIds.Contains(p.PropertyId))).ToList();
        }

        private async Task AttachValuationAsync(Property property, District district, List<string> amenityNames)
        {
            var valuation = await _valuationService.PredictAsync(new ValuationRequestDto
            {
                City = string.IsNullOrWhiteSpace(district.City?.CityNameEn) ? "Cairo" : district.City.CityNameEn,
                District = string.IsNullOrWhiteSpace(district.DistrictNameEn) ? "New Cairo - El Lotus" : district.DistrictNameEn,
                PropertyType = property.PropertyType,
                ListingType = property.ListingType,
                Area = (double)property.Area,
                Bedrooms = property.Bedrooms,
                Bathrooms = property.Bathrooms,
                Finishing = property.Finishing,
                AskingPrice = (double)property.Price,
                Amenities = amenityNames
            });

            property.EstimatedFairPrice = valuation.EstimatedFairPrice;
            property.DealRating = valuation.DealRating;
        }

        private async Task AppendImagesAsync(Property property, IEnumerable<IFormFile> files, List<string> savedPaths)
        {
            var needsPrimary = !property.PropertyImages.Any(i => i.IsPrimary);
            foreach (var file in files)
            {
                var fileUrl = await _fileService.SaveImageAsync(file, "properties");
                savedPaths.Add(fileUrl);
                property.PropertyImages.Add(new PropertyImage
                {
                    FileName = fileUrl,
                    IsPrimary = needsPrimary
                });
                needsPrimary = false;
            }
        }

        private void CleanupFiles(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                _fileService.DeleteFile(path);
            }
        }

        private static List<string> CollectRemovedImagePaths(Property property, string? keepImagesJson)
        {
            var removed = new List<string>();
            if (string.IsNullOrWhiteSpace(keepImagesJson)) return removed;

            List<string> keptList;
            try
            {
                keptList = JsonSerializer.Deserialize<List<string>>(keepImagesJson) ?? [];
            }
            catch (JsonException)
            {
                throw new ArgumentException("Invalid keepImages format.");
            }

            var keptPaths = keptList
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(NormalizeImagePath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var img in property.PropertyImages.ToList())
            {
                if (!keptPaths.Contains(NormalizeImagePath(img.FileName)))
                {
                    removed.Add(img.FileName);
                    property.PropertyImages.Remove(img);
                }
            }

            return removed;
        }

        private static string NormalizeImagePath(string url)
            => Uri.TryCreate(url.Trim(), UriKind.Absolute, out var abs) ? abs.AbsolutePath : url.Trim();

        private async Task<District> ResolveDistrictAsync(CreatePropertyDto dto)
        {
            if (dto.DistrictId.HasValue)
            {
                if (dto.DistrictId.Value <= 0)
                    throw new ArgumentException("Selected district does not exist");

                var explicitDistrict = await _unitOfWork.Properties.GetDistrictWithCityByIdAsync(dto.DistrictId.Value);
                if (explicitDistrict == null)
                    throw new ArgumentException("Selected district does not exist");

                return explicitDistrict;
            }

            return await _unitOfWork.Properties.FindDistrictByLocationAsync(dto.Location)
                ?? throw new InvalidOperationException("No districts available in database.");
        }

        private static List<string> ParseAmenityNames(string? amenitiesJson)
        {
            if (string.IsNullOrWhiteSpace(amenitiesJson)) return [];
            try
            {
                return JsonSerializer.Deserialize<List<string>>(amenitiesJson) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static void AttachMatchedAmenities(Property property, IReadOnlyList<Amenity> matched)
        {
            foreach (var amenity in matched)
            {
                property.PropertyAmenities.Add(new PropertyAmenity
                {
                    AmenityId = amenity.AmenityId
                });
            }
        }

        private static void SyncMatchedAmenities(Property property, IReadOnlyList<Amenity> matched)
        {
            var targetIds = matched.Select(a => a.AmenityId).ToHashSet();

            foreach (var existing in property.PropertyAmenities.Where(pa => !targetIds.Contains(pa.AmenityId)).ToList())
            {
                property.PropertyAmenities.Remove(existing);
            }

            var currentIds = property.PropertyAmenities.Select(pa => pa.AmenityId).ToHashSet();
            foreach (var id in targetIds.Where(id => !currentIds.Contains(id)))
            {
                property.PropertyAmenities.Add(new PropertyAmenity
                {
                    AmenityId = id
                });
            }
        }

        private static PropertyDto MapToDto(Property p, bool isSaved) => new()
        {
            Id = p.PropertyId.ToString(),
            Title = p.Title,
            Type = p.PropertyType,
            ListingType = p.ListingType,
            Category = p.Category,
            Location = p.District != null ? $"{p.District.DistrictNameEn}, {p.District.City?.CityNameEn}" : string.Empty,
            Price = p.Price,
            Beds = p.Bedrooms,
            Baths = p.Bathrooms,
            Area = p.Area,
            Description = p.Description,
            Amenities = p.PropertyAmenities.Where(pa => pa.Amenity != null).Select(pa => pa.Amenity.NameEn).ToList(),
            Images = p.PropertyImages.OrderByDescending(i => i.IsPrimary).Select(i => i.FileName).ToList(),
            Latitude = p.Latitude,
            Longitude = p.Longitude,
            IsSaved = isSaved,
            EstimatedFairPrice = p.EstimatedFairPrice > 0 ? p.EstimatedFairPrice : null,
            DealRating = p.DealRating,
            CreatedAt = p.CreatedAt,
            Agent = new AgentDto
            {
                Id = p.OwnerId,
                Name = p.Owner?.FullName ?? "Maskan Agent",
                Avatar = p.Owner?.AvatarFileName,
                Phone = p.Owner?.PhoneNumber ?? string.Empty
            }
        };
    }
}
