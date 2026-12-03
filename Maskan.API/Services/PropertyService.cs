using System.Text.Json;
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
            return properties.Select(p => MapToDto(p, currentUserId)).ToList();
        }

        public async Task<PropertyPageDto> GetFilteredAsync(PropertyFilterDto filter, string? currentUserId)
        {
            var (items, totalCount) = await _unitOfWork.Properties.GetFilteredAsync(filter);
            return new PropertyPageDto
            {
                Items = items.Select(p => MapToDto(p, currentUserId)).ToList(),
                Total = totalCount
            };
        }

        public async Task<PropertyDto?> GetByIdAsync(int id, string? currentUserId)
        {
            var property = await _unitOfWork.Properties.GetByIdWithDetailsAsync(id);
            return property == null ? null : MapToDto(property, currentUserId);
        }

        public async Task<IReadOnlyList<PropertyDto>> GetMyPropertiesAsync(string userId)
        {
            var properties = await _unitOfWork.Properties.GetByOwnerIdAsync(userId);
            return properties.Select(p => MapToDto(p, userId)).ToList();
        }

        public async Task<IReadOnlyList<PropertyDto>> GetFavoritesAsync(string userId)
        {
            var properties = await _unitOfWork.Properties.GetFavoritesByUserIdAsync(userId);
            return properties.Select(p => MapToDto(p, userId)).ToList();
        }

        public async Task<bool> AddFavoriteAsync(int propertyId, string userId)
        {
            var exists = await _unitOfWork.Properties.AnyAsync(p => p.PropertyId == propertyId && p.IsActive);
            if (!exists) return false;

            var favRepo = _unitOfWork.Repository<Favorite>();
            var alreadySaved = await favRepo.AnyAsync(f => f.PropertyId == propertyId && f.UserId == userId);
            if (!alreadySaved)
            {
                await favRepo.AddAsync(new Favorite { PropertyId = propertyId, UserId = userId });
                await _unitOfWork.CompleteAsync();
            }
            return true;
        }

        public async Task RemoveFavoriteAsync(int propertyId, string userId)
        {
            var favRepo = _unitOfWork.Repository<Favorite>();
            var fav = await favRepo.FindFirstAsync(f => f.PropertyId == propertyId && f.UserId == userId);
            if (fav != null)
            {
                favRepo.Delete(fav);
                await _unitOfWork.CompleteAsync();
            }
        }

        public async Task<PropertyDto> CreateAsync(CreatePropertyDto dto, string userId)
        {
            var districtId = await ResolveDistrictIdAsync(dto);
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
                DistrictId = districtId,
                OwnerId = userId,
                CreatedAt = DateTime.UtcNow
            };

            var amenityNames = ParseAmenityNames(dto.Amenities);
            await AttachValuationAsync(property, dto.Location, amenityNames);
            await AppendImagesAsync(property, dto.Images);
            await AttachAmenitiesAsync(property, amenityNames);

            await _unitOfWork.Properties.AddAsync(property);
            await _unitOfWork.CompleteAsync();
            var created = await _unitOfWork.Properties.GetByIdWithDetailsAsync(property.PropertyId);
            return MapToDto(created!, userId);
        }

        public async Task<PropertyDto?> UpdateAsync(int id, UpdatePropertyDto dto, string userId)
        {
            var property = await _unitOfWork.Properties.GetTrackedByIdAsync(id);
            if (property == null) return null;

            if (property.OwnerId != userId)
                throw new UnauthorizedAccessException("You do not have permission to modify this property.");

            property.DistrictId = await ResolveDistrictIdAsync(dto);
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
            var newlySavedFiles = await AppendImagesAsync(property, dto.Images);
            if (property.PropertyImages.Count > 0 && !property.PropertyImages.Any(i => i.IsPrimary))
                property.PropertyImages.First().IsPrimary = true;

            var amenityNames = ParseAmenityNames(dto.Amenities);
            await SyncAmenitiesAsync(property, amenityNames);
            await AttachValuationAsync(property, dto.Location, amenityNames);

            try
            {
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                foreach (var added in newlySavedFiles)
                {
                    _fileService.DeleteFile(added);
                }
                throw;
            }

            foreach (var oldFile in obsoleteFiles)
            {
                _fileService.DeleteFile(oldFile);
            }

            var updated = await _unitOfWork.Properties.GetByIdWithDetailsAsync(id);
            return MapToDto(updated!, userId);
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

        private async Task AttachValuationAsync(Property property, string locationInput, List<string> amenityNames)
        {
            var parts = (locationInput ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var districtName = parts.Length > 0 ? parts[0] : "New Cairo - El Lotus";
            var cityName = parts.Length > 1 ? parts[1] : "Cairo";

            var valuation = await _valuationService.PredictAsync(new ValuationRequestDto
            {
                City = cityName,
                District = districtName,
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

        private async Task<List<string>> AppendImagesAsync(Property property, IEnumerable<IFormFile> files)
        {
            var savedPaths = new List<string>();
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
            return savedPaths;
        }

        private static List<string> CollectRemovedImagePaths(Property property, string? keepImagesJson)
        {
            var removed = new List<string>();
            if (keepImagesJson == null) return removed;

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

        private async Task<int> ResolveDistrictIdAsync(CreatePropertyDto dto)
        {
            if (dto.DistrictId is > 0)
            {
                var exists = await _unitOfWork.Repository<District>().AnyAsync(d => d.DistrictId == dto.DistrictId.Value);
                if (!exists) throw new ArgumentException("Selected district does not exist");
                return dto.DistrictId.Value;
            }
            var district = await _unitOfWork.Properties.FindDistrictByLocationAsync(dto.Location) ?? throw new InvalidOperationException("No districts available in database.");
            return district.DistrictId;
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

        private async Task AttachAmenitiesAsync(Property property, List<string> names)
        {
            if (names.Count == 0) return;
            var matched = await _unitOfWork.Properties.GetAmenitiesByNamesAsync(names);
            foreach (var amenity in matched)
            {
                property.PropertyAmenities.Add(new PropertyAmenity
                {
                    AmenityId = amenity.AmenityId
                });
            }
        }

        private async Task SyncAmenitiesAsync(Property property, List<string> names)
        {
            var matched = await _unitOfWork.Properties.GetAmenitiesByNamesAsync(names);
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

        private static PropertyDto MapToDto(Property p, string? currentUserId) => new()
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
            IsSaved = !string.IsNullOrEmpty(currentUserId) && p.Favorites.Any(f => f.UserId == currentUserId),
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
