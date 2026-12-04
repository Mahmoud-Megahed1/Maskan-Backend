using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Maskan.API.DTOs.Valuation;

namespace Maskan.API.Services
{
    public class ValuationService : IValuationService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ValuationService> _logger;

        public ValuationService(IHttpClientFactory httpClientFactory, ILogger<ValuationService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<ValuationResultDto> PredictAsync(ValuationRequestDto request, CancellationToken cancellationToken = default)
        {
            var safeListingType = (request.ListingType ?? "sale").Trim().ToLowerInvariant() == "rent" ? "rent" : "sale";
            var safeArea = Math.Clamp(double.IsFinite(request.Area) ? request.Area : 100, 11, 5000);
            var safeAsking = Math.Clamp(double.IsFinite(request.AskingPrice) ? request.AskingPrice : 1, 1, 1_000_000_000);
            var safeFinishing = string.IsNullOrWhiteSpace(request.Finishing) ? "Lux" : request.Finishing.Trim();

            try
            {
                var client = _httpClientFactory.CreateClient("MaskanAI");
                var payload = new AiPredictRequest
                {
                    City = string.IsNullOrWhiteSpace(request.City) ? "Cairo" : request.City.Trim(),
                    District = string.IsNullOrWhiteSpace(request.District) ? "New Cairo - El Lotus" : request.District.Trim(),
                    PropertyType = string.IsNullOrWhiteSpace(request.PropertyType) ? "Apartment" : request.PropertyType.Trim(),
                    ListingType = safeListingType,
                    Area = safeArea,
                    Bedrooms = Math.Clamp(request.Bedrooms, 0, 30),
                    Bathrooms = Math.Clamp(request.Bathrooms, 0, 30),
                    Finishing = safeFinishing,
                    AskingPrice = safeAsking,
                    Amenities = request.Amenities ?? []
                };

                using var response = await client.PostAsJsonAsync("/predict", payload, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var aiResult = await response.Content.ReadFromJsonAsync<AiPredictResponse>(cancellationToken: cancellationToken);
                    if (aiResult != null && aiResult.EstimatedFairPrice > 0)
                    {
                        return new ValuationResultDto
                        {
                            EstimatedFairPrice = aiResult.EstimatedFairPrice,
                            DealRating = aiResult.DealRating,
                            PricePerSqm = aiResult.PricePerSqm,
                            ConfidenceScore = aiResult.ConfidenceScore
                        };
                    }
                }
                _logger.LogWarning("Maskan.AI returned status {StatusCode}; using local valuation fallback.", (int)response.StatusCode);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Maskan.AI service unreachable; using local valuation fallback.");
            }

            return BuildFallbackValuation(safeListingType, safeFinishing, safeArea, safeAsking, request.Amenities);
        }

        private static ValuationResultDto BuildFallbackValuation(
            string listingType,
            string finishing,
            double areaValue,
            double askingValue,
            List<string>? amenities)
        {
            var isRent = listingType.Equals("rent", StringComparison.OrdinalIgnoreCase);
            var baseRate = isRent ? 280m : 42000m;
            var finishingMult = finishing.ToLowerInvariant() switch
            {
                "core" or "core & shell" or "unfinished" => 0.88m,
                "semi" or "semi-finished" => 0.94m,
                "super lux" => 1.05m,
                "ultra lux" => 1.10m,
                _ => 1.00m
            };
            var uniqueAmenities = (amenities ?? [])
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            var amenityBonus = 1m + Math.Min(uniqueAmenities, 6) * 0.02m;
            var safeArea = (decimal)areaValue;
            var fairPrice = Math.Round(safeArea * baseRate * finishingMult * amenityBonus, 2);
            var asking = (decimal)askingValue;
            var ratio = fairPrice > 0 ? asking / fairPrice : 1m;
            var dealRating = ratio < 0.85m ? "good" : ratio > 1.15m ? "bad" : "fair";

            return new ValuationResultDto
            {
                EstimatedFairPrice = fairPrice,
                DealRating = dealRating,
                PricePerSqm = Math.Round(fairPrice / safeArea, 2),
                ConfidenceScore = 0.45
            };
        }

        private sealed class AiPredictRequest
        {
            [JsonPropertyName("city")]
            public string City { get; set; } = string.Empty;

            [JsonPropertyName("district")]
            public string District { get; set; } = string.Empty;

            [JsonPropertyName("property_type")]
            public string PropertyType { get; set; } = string.Empty;

            [JsonPropertyName("listing_type")]
            public string ListingType { get; set; } = string.Empty;

            [JsonPropertyName("area")]
            public double Area { get; set; }

            [JsonPropertyName("bedrooms")]
            public int Bedrooms { get; set; }

            [JsonPropertyName("bathrooms")]
            public int Bathrooms { get; set; }

            [JsonPropertyName("finishing")]
            public string Finishing { get; set; } = string.Empty;

            [JsonPropertyName("asking_price")]
            public double AskingPrice { get; set; }

            [JsonPropertyName("amenities")]
            public List<string> Amenities { get; set; } = [];
        }

        private sealed class AiPredictResponse
        {
            [JsonPropertyName("estimated_fair_price")]
            public decimal EstimatedFairPrice { get; set; }

            [JsonPropertyName("deal_rating")]
            public string DealRating { get; set; } = "fair";

            [JsonPropertyName("price_per_sqm")]
            public decimal PricePerSqm { get; set; }

            [JsonPropertyName("confidence_score")]
            public double ConfidenceScore { get; set; }
        }
    }
}
