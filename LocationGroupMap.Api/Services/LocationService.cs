using LocationGroupMap.Api.Data;
using LocationGroupMap.Shared;
using Microsoft.EntityFrameworkCore;

namespace LocationGroupMap.Api.Services;

public class LocationService
{
    private readonly AppDbContext _db;

    public LocationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task UpdateLocationAsync(int memberId, double latitude, double longitude, double? speed, double? course)
    {
        var member = await _db.GroupMembers.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null)
            return;

        member.LastLatitude = latitude;
        member.LastLongitude = longitude;
        member.Heading = course;
        member.LastSeenUtc = DateTime.UtcNow;

        var locationUpdate = new LocationUpdate
        {
            MemberId = memberId,
            Latitude = latitude,
            Longitude = longitude,
            Speed = speed,
            Course = course,
            Timestamp = DateTime.UtcNow
        };

        _db.LocationUpdates.Add(locationUpdate);
        await _db.SaveChangesAsync();
    }

    public async Task<LocationUpdate?> GetLatestLocationAsync(int memberId)
    {
        return await _db.LocationUpdates
            .Where(l => l.MemberId == memberId)
            .OrderByDescending(l => l.Timestamp)
            .FirstOrDefaultAsync();
    }

    public double CalculateBearing(double lat1, double lon1, double lat2, double lon2)
    {
        var lat1Rad = lat1 * Math.PI / 180;
        var lat2Rad = lat2 * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;

        var y = Math.Sin(dLon) * Math.Cos(lat2Rad);
        var x = Math.Cos(lat1Rad) * Math.Sin(lat2Rad) -
                Math.Sin(lat1Rad) * Math.Cos(lat2Rad) * Math.Cos(dLon);

        var bearing = Math.Atan2(y, x) * 180 / Math.PI;
        return (bearing + 360) % 360;
    }
}
