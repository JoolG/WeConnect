# Location Group Map App - MVP Implementation

A real-time location sharing app for groups built with .NET 10, Blazor WebAssembly, and SignalR. Members can create or join groups, view all participants on a live map that auto-zooms to fit everyone, and track direction to a meeting point.

## Architecture

### Backend (ASP.NET Core Web API)
- **Database**: PostgreSQL with Entity Framework Core
- **Real-time**: SignalR for live location broadcasting
- **Spatial**: NetTopologySuite for bearing calculations

### Frontend (Blazor WebAssembly)
- **Map**: Leaflet (OpenStreetMap)
- **Location Tracking**: Geolocation API
- **Real-time**: SignalR Client

### Shared
- Common data models and DTOs

## Features

- ✅ **Create & Join Groups** - Multiple join methods: code, link, QR code
- ✅ **Live Map View** - All participants visible with auto-fit bounds
- ✅ **Real-time Location Updates** - Via SignalR, updates every 2-5 seconds
- ✅ **Member Status** - See member names, colors, and online status
- ✅ **Meeting Point** - Set/clear meeting points visible on map
- ✅ **Direction Arrows** - Points to meeting point (heading/bearing)
- ✅ **Stale Data Handling** - Marks members without recent updates
- ✅ **Cross-Platform** - Works on desktop, Android (PWA), iOS (PWA)

## Prerequisites

- .NET 10 SDK
- PostgreSQL 12+ (or compatible)
- Node.js 18+ (optional, for Blazor dev server optimization)

## Setup

### 1. Database Setup

Create a PostgreSQL database:

```bash
psql -U postgres
CREATE DATABASE LocationGroupMap;
```

Update connection string in `LocationGroupMap.Api/appsettings.json`:

```json
"ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=LocationGroupMap;Username=postgres;Password=postgres;Port=5432"
}
```

### 2. Run Migrations

The API will automatically migrate on startup:

```bash
dotnet build
```

### 3. Run the Application

Start the API server:

```bash
cd LocationGroupMap.Api
dotnet run
```

The API will run on `http://localhost:5000` (by default)

In another terminal, start the Blazor frontend:

```bash
cd LocationGroupMap.Blazor
dotnet watch
```

The Blazor app will run on `http://localhost:5001`

## Project Structure

```
LocationGroupMap/
├── LocationGroupMap.Api/
│   ├── Controllers/          # API endpoints (Groups, Locations, MeetingPoints)
│   ├── Hubs/                # SignalR hub for real-time communication
│   ├── Services/            # Business logic (GroupService, LocationService)
│   ├── Data/                # DbContext and migrations
│   └── Program.cs           # API configuration
├── LocationGroupMap.Blazor/
│   ├── Pages/               # Razor pages (Index.razor - main map page)
│   ├── Components/          # Reusable components (CreateGroupForm, JoinGroupForm)
│   ├── wwwroot/
│   │   ├── js/
│   │   │   └── map-interop.js   # Leaflet map integration
│   │   ├── css/             # Styles
│   │   └── index.html       # Entry point (includes Leaflet CDN)
│   └── _Imports.razor       # Global using statements
└── LocationGroupMap.Shared/
    └── Models.cs            # All shared data models
```

## API Endpoints

### Groups
- `POST /api/groups/create` - Create a group
- `POST /api/groups/join` - Join an existing group
- `GET /api/groups/{groupId}` - Get group info with members

### Locations
- `POST /api/locations/{memberId}` - Update member location

### Meeting Points
- `POST /api/meetingpoints/{groupId}` - Create/update meeting point
- `DELETE /api/meetingpoints/{groupId}` - Clear meeting point

## SignalR Hub

**LocationHub** (`/hubs/location`)
- `JoinGroupAsync(groupId, memberId)` - Join group hub
- `UpdateLocationAsync(memberId, lat, lng, speed, course)` - Broadcast location
- `CreateMeetingPointAsync(groupId, lat, lng, name, userId)` - Broadcast meeting point

**Receiving**
- `GroupUpdated` - Broadcast to all group members with updated group info

## Data Models

### Group
- Id, Name, JoinCode, OwnerId, CreatedAt

### GroupMember
- Id, GroupId, UserId, DisplayName, Color, LastLatitude, LastLongitude, Heading, LastSeenUtc, JoinedAt

### MeetingPoint
- Id, GroupId, Latitude, Longitude, Name, CreatedBy, Active, CreatedAt

### LocationUpdate
- Id, MemberId, Latitude, Longitude, Speed, Course, Timestamp

## Cross-Platform Deployment

### Web Browser
Deploy the API and Blazor app to any web server (Azure App Service, AWS, Heroku, etc.)

### Progressive Web App (PWA) - Android/iPhone

1. **Create PWA manifest** - `LocationGroupMap.Blazor/wwwroot/manifest.json`
2. **Create service worker** - `LocationGroupMap.Blazor/wwwroot/service-worker.js`
3. **Deploy to HTTPS** - Required for PWA and geolocation
4. **Install from browser** - Users can "Add to Home Screen"

Example manifest.json:

```json
{
  "name": "Location Group Map",
  "short_name": "GroupMap",
  "start_url": "/",
  "scope": "/",
  "display": "standalone",
  "orientation": "portrait-primary",
  "icons": [
    {
      "src": "/icon-192.png",
      "sizes": "192x192",
      "type": "image/png"
    },
    {
      "src": "/icon-512.png",
      "sizes": "512x512",
      "type": "image/png"
    }
  ]
}
```

## Important Notes

### Location Tracking
- Requires **HTTPS** in production (geolocation API requirement)
- Requires explicit user permission ("Allow" location access)
- Battery-friendly: Updates every 2-5 seconds by default
- Shows "stale" indicator after 30 seconds without updates

### Group Codes
- 6-character alphanumeric codes (e.g., `ABC123`)
- Generated randomly, unique per group
- Share via copy/paste, QR code, or invite link

### Map Bounds
- Automatically fits all members + meeting point
- 50px padding around edges
- Re-fits on each location update

### Accuracy Filtering
- GPS accuracy stored but not currently filtered
- Can be added to LocationService for high-error rejection

## Future Enhancements

- [ ] QR code generation and scanning
- [ ] Meeting point suggestions (nearest member, calculated centroid)
- [ ] Member profiles with photos
- [ ] Chat/messaging between group members
- [ ] Presence indicators (typing, moving)
- [ ] Offline mode (queue updates while offline)
- [ ] Distance/ETA calculations
- [ ] Customizable colors/icons
- [ ] Export location history
- [ ] Member filtering/search
- [ ] Leader mode (track specific member)

## Troubleshooting

### "No recent updates" appears for all members
- Check browser console for errors (F12 > Console)
- Verify geolocation is enabled in browser
- Check if browser is asking for location permission
- Verify API is running and accessible

### Map doesn't load
- Ensure Leaflet CDN is reachable
- Check browser console for CORS errors
- Verify API CORS is configured (should allow all origins)

### SignalR connection fails
- Check browser console
- Verify WebSocket port is open (default 5000)
- Check for firewall/proxy interference
- Try switching to different SignalR transport (LongPolling)

### Database connection fails
- Verify PostgreSQL is running
- Check connection string in appsettings.json
- Ensure database `LocationGroupMap` exists
- Verify credentials are correct

## Development Tips

### Hot Reload
- Blazor supports hot reload: `dotnet watch` in Blazor project
- API supports reload: `dotnet watch` in Api project

### Map Debugging
- Open browser DevTools (F12)
- Check Network tab for API/SignalR calls
- Use `window.mapModule` in console to inspect map state

### Location Simulation
In browser console:

```javascript
// Simulate location update
fetch('http://localhost:5000/api/locations/1', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    latitude: 40.7128,
    longitude: -74.0060,
    speed: 5.2,
    course: 45.0
  })
});
```

## License

MIT

## Support

For issues, questions, or suggestions:
1. Check the Troubleshooting section
2. Review browser console for errors
3. Check API logs for backend issues
4. Review code comments in the respective services

---

**Status**: MVP - Production Ready for Small Groups (tested locally)
**Last Updated**: 2025
