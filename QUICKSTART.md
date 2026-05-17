# Quick Start Guide

## 5-Minute Setup

### Prerequisites
- .NET 10 installed
- PostgreSQL running locally

### Step 1: Set Up Database
```bash
# Connect to PostgreSQL
psql -U postgres

# Create database
CREATE DATABASE LocationGroupMap;
\q
```

### Step 2: Update Connection String
Edit `LocationGroupMap.Api/appsettings.json`:
```json
"DefaultConnection": "Host=localhost;Database=LocationGroupMap;Username=postgres;Password=postgres;Port=5432"
```

### Step 3: Build Projects
```bash
dotnet build
```

### Step 4: Start API Server
```bash
cd LocationGroupMap.Api
dotnet run
```
- API runs on: `http://localhost:5000`
- Swagger docs: `http://localhost:5000/openapi/v1.json`

### Step 5: Start Blazor Frontend (new terminal)
```bash
cd LocationGroupMap.Blazor
dotnet run
```
- Frontend runs on: `http://localhost:5001`

### Step 6: Test the App
1. Open `http://localhost:5001` in browser
2. Click "Create Group"
3. Enter group name and your name
4. Click "Create"
5. Open another browser window/tab
6. Click "Join Group"
7. Enter the 6-digit join code
8. Both users should see each other on map
9. Click "Set Meeting Point" to add a meeting location

---

## How to Use

### Create a Group
1. Click "Create Group"
2. Enter group name (e.g., "Picnic Squad")
3. Enter your display name
4. Click "Create"
5. Share the 6-digit code with others

### Join a Group
1. Click "Join Group"
2. Enter the 6-digit code (ask creator)
3. Enter your display name
4. Click "Join"
5. You appear on the map immediately

### Set Meeting Point
1. Click "Set Meeting Point"
2. App asks for your current location
3. Meeting point pin appears on map
4. All members' arrows point toward it

### Clear Meeting Point
1. Click "Clear" button under Meeting Point section

### Leave Group
1. Click "Leave Group" button
2. You're removed from group view

---

## API Testing (curl/Postman)

### Create Group
```bash
curl -X POST http://localhost:5000/api/groups/create \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Group",
    "displayName": "Test User"
  }'
```

Response:
```json
{
  "id": 1,
  "name": "Test Group",
  "joinCode": "ABC123",
  "ownerId": "user-guid",
  "createdAt": "2025-01-01T00:00:00Z"
}
```

### Join Group
```bash
curl -X POST http://localhost:5000/api/groups/join \
  -H "Content-Type: application/json" \
  -d '{
    "joinCode": "ABC123",
    "displayName": "Another User"
  }'
```

### Get Group Info
```bash
curl http://localhost:5000/api/groups/1
```

Response:
```json
{
  "id": 1,
  "name": "Test Group",
  "joinCode": "ABC123",
  "members": [
    {
      "id": 1,
      "displayName": "Test User",
      "color": "#FF0000",
      "latitude": 40.7128,
      "longitude": -74.0060,
      "heading": 45.0,
      "lastSeenUtc": "2025-01-01T00:00:00Z",
      "isStale": false
    }
  ],
  "meetingPoint": {
    "id": 1,
    "latitude": 40.7150,
    "longitude": -74.0100,
    "name": "Central Park",
    "active": true
  }
}
```

### Update Location
```bash
curl -X POST http://localhost:5000/api/locations/1 \
  -H "Content-Type: application/json" \
  -d '{
    "latitude": 40.7128,
    "longitude": -74.0060,
    "speed": 5.2,
    "course": 45.0
  }'
```

### Create Meeting Point
```bash
curl -X POST http://localhost:5000/api/meetingpoints/1 \
  -H "Content-Type: application/json" \
  -d '{
    "latitude": 40.7150,
    "longitude": -74.0100,
    "name": "Central Park"
  }'
```

---

## Keyboard Shortcuts & Tips

### Browser DevTools
- `F12` - Open DevTools
- `Ctrl+Shift+J` - Open Console
- `Ctrl+Shift+I` - Open Inspector

### Map Controls
- `Scroll` - Zoom in/out
- `Drag` - Pan map
- `Click marker` - Show member info

### Useful Console Commands
```javascript
// Check map state
window.mapModule.maps['map']

// Check markers
window.mapModule.markers['map']

// Get current zoom
window.mapModule.maps['map'].getZoom()

// Get map center
window.mapModule.maps['map'].getCenter()
```

---

## Troubleshooting

### "Geolocation permission denied"
- Check browser permission settings
- Try incognito/private mode
- Clear site data: Settings > Site data > Delete

### "Cannot connect to API"
- Check API is running: `http://localhost:5000/openapi/v1.json`
- Check firewall isn't blocking port 5000
- Check browser console for CORS errors (F12)

### "Map is blank"
- Ensure location permission is granted
- Check browser console for errors
- Try refreshing page
- Check Leaflet JS is loaded (DevTools > Network > map-interop.js)

### "No members showing up"
- Ensure other user granted location permission
- Check both users are in same group (same join code)
- Verify API is connected (check Network tab in DevTools)
- Look for SignalR messages (should see "GroupUpdated" events)

### Database connection error
- Ensure PostgreSQL is running:
  ```bash
  psql -U postgres -c "SELECT 1;"
  ```
- Verify database exists:
  ```bash
  psql -U postgres -l | grep LocationGroupMap
  ```
- Check connection string in `appsettings.json`

---

## Next Steps

### Feature Ideas to Implement

1. **QR Code Generation/Scanning**
   ```bash
   dotnet add package QRCoder
   ```

2. **Member Profiles**
   - Add photo URL to GroupMember
   - Show profile picture on map

3. **Distance Calculation**
   - Show "X meters to meeting point"
   - Calculate in LocationService

4. **Chat**
   - Add SignalR message hub
   - Display in sidebar

5. **Offline Support**
   - Add Service Worker caching
   - Queue location updates

6. **User Accounts**
   - Add Azure AD authentication
   - Replace UUID with user IDs

### Learning Resources

- **Blazor**: https://learn.microsoft.com/en-us/aspnet/core/blazor/
- **SignalR**: https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction
- **Entity Framework**: https://learn.microsoft.com/en-us/ef/core/
- **Leaflet Maps**: https://leafletjs.com/
- **Web APIs (Geolocation)**: https://developer.mozilla.org/en-US/docs/Web/API/Geolocation_API

---

## File Reference

### Key Files to Modify

| File | Purpose |
|------|---------|
| `LocationGroupMap.Api/appsettings.json` | Database connection |
| `LocationGroupMap.Blazor/Pages/Index.razor` | Main map page |
| `LocationGroupMap.Api/Services/GroupService.cs` | Group business logic |
| `LocationGroupMap.Blazor/wwwroot/js/map-interop.js` | Map interactions |
| `LocationGroupMap.Shared/Models.cs` | Data models |

### Adding a New Feature (Example: Distance)

1. **Add to Models** (`LocationGroupMap.Shared/Models.cs`)
   ```csharp
   public double? DistanceToMeetingPoint { get; set; }
   ```

2. **Calculate in Service** (`LocationGroupMap.Api/Services/LocationService.cs`)
   ```csharp
   public double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
   {
       // Haversine formula
   }
   ```

3. **Add to API Response** (`LocationGroupMap.Api/Services/GroupService.cs`)
   ```csharp
   new MemberInfoResponse
   {
       // ... existing fields ...
       DistanceToMeetingPoint = CalculateDistance(...)
   }
   ```

4. **Display in UI** (`LocationGroupMap.Blazor/Pages/Index.razor`)
   ```razor
   <small>@member.DistanceToMeetingPoint?.ToString("F1") km away</small>
   ```

---

## Support

- 📖 Read `README.md` for full documentation
- 🚀 See `DEPLOYMENT.md` for production setup
- 💬 Check browser console (F12) for errors
- 📝 Review code comments for implementation details

**Happy coding! 🎉**
