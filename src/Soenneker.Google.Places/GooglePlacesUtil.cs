using System;
using System.Collections.Generic;
using System.Linq;
using Soenneker.Google.Places.Abstract;
using System.Threading.Tasks;
using GoogleApi;
using GoogleApi.Entities.Common.Enums;
using GoogleApi.Entities.Places.Common;
using GoogleApi.Entities.Places.Search.Find.Request;
using GoogleApi.Entities.Places.Search.Find.Request.Enums;
using GoogleApi.Entities.Places.Search.Find.Response;
using Microsoft.Extensions.Configuration;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.Task;
using System.Threading;
using Soenneker.Extensions.ValueTask;
using GoogleApi.Entities.Places.Details.Request;
using GoogleApi.Entities.Places.Details.Response;

namespace Soenneker.Google.Places;

/// <inheritdoc cref="IGooglePlacesUtil" />
public sealed class GooglePlacesUtil : IGooglePlacesUtil
{
    private readonly string _apiKey;

    public GooglePlacesUtil(IConfiguration config)
    {
        _apiKey = config.GetStringStrict("Google:Places:ApiKey");
    }

    public async ValueTask<PlaceResult?> GetDetails(string placeId, GoogleApi.Entities.Places.Details.Request.Enums.FieldTypes? additionalFieldTypes = null, CancellationToken cancellationToken = default)
    {
        var request = new PlacesDetailsRequest
        {
            PlaceId = placeId,
            Key = _apiKey,
            Fields = GoogleApi.Entities.Places.Details.Request.Enums.FieldTypes.Name | GoogleApi.Entities.Places.Details.Request.Enums.FieldTypes.Geometry | GoogleApi.Entities.Places.Details.Request.Enums.FieldTypes.Place_Id
        };

        if (additionalFieldTypes != null)
            request.Fields |= additionalFieldTypes.Value;

        PlacesDetailsResponse? response = await GooglePlaces.Details.QueryAsync(request, cancellationToken).NoSync();

        if (response is null)
            throw new InvalidOperationException("Google Places returned no details response.");

        if (response.Status is Status.ZeroResults or Status.NotFound)
            return null;

        if (response.Status is not Status.Ok)
            throw new InvalidOperationException($"Google Places details request failed with status {response.Status}.");

        return response.Result;
    }

    public async ValueTask<List<PlaceResult>> GetPlaces(string address, FieldTypes? additionalFieldTypes = null, CancellationToken cancellationToken = default)
    {
        IEnumerable<PlaceResult> candidates = await Search(address, additionalFieldTypes, cancellationToken).NoSync();
        return candidates.ToList();
    }

    private async ValueTask<IEnumerable<PlaceResult>> Search(string address, FieldTypes? additionalFieldTypes, CancellationToken cancellationToken)
    {
        var request = new PlacesFindSearchRequest
        {
            Key = _apiKey,
            Input = address,
            Type = InputType.TextQuery,
            Fields = FieldTypes.Name | FieldTypes.Geometry | FieldTypes.Place_Id
        };

        if (additionalFieldTypes != null)
            request.Fields |= additionalFieldTypes.Value;

        PlacesFindSearchResponse? response = await GooglePlaces.Search.FindSearch.QueryAsync(request, cancellationToken).NoSync();

        if (response is null)
            throw new InvalidOperationException("Google Places returned no search response.");

        if (response.Status is Status.ZeroResults or Status.NotFound)
            return [];

        if (response.Status is not Status.Ok)
            throw new InvalidOperationException($"Google Places search request failed with status {response.Status}.");

        return response.Candidates;
    }

    public async ValueTask<PlaceResult?> GetPlace(string address, FieldTypes? additionalFieldTypes = null, CancellationToken cancellationToken = default)
    {
        IEnumerable<PlaceResult> places = await Search(address, additionalFieldTypes, cancellationToken).NoSync();

        return places.FirstOrDefault();
    }

    public async ValueTask<string?> GetPlaceId(string address, CancellationToken cancellationToken = default)
    {
        PlaceResult? place = await GetPlace(address, null, cancellationToken).NoSync();

        return place?.PlaceId;
    }
}
