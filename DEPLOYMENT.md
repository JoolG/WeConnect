# Deployment Guide

## Cross-Platform Deployment Strategies

### Scenario 1: Web Browser Only
Easiest deployment - works everywhere from day one.

#### Azure App Service
1. Publish API and Blazor as separate App Services
2. Update Blazor CORS/API URL to point to API App Service
3. Use Azure SQL Database instead of PostgreSQL (or keep PostgreSQL on Azure VM)

```bash
# Build for production
dotnet publish LocationGroupMap.Api -c Release
dotnet publish LocationGroupMap.Blazor -c Release

# Deploy using Azure CLI
az webapp deployment source config-zip --resource-group MyGroup --name MyAppName --src "publish.zip"
```

#### Docker Deployment
```dockerfile
# Dockerfile.Api
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY LocationGroupMap.Api/bin/Release/net10.0/publish/ .
EXPOSE 80
ENTRYPOINT ["dotnet", "LocationGroupMap.Api.dll"]
```

```bash
docker build -f Dockerfile.Api -t locationgroupmap:latest .
docker run -p 5000:80 -e ConnectionStrings__DefaultConnection="Host=db;Database=LocationGroupMap;Username=postgres;Password=postgres" locationgroupmap
```

### Scenario 2: Android via PWA (Recommended for MVP)

Android users can install as a native-like app from the browser without Play Store submission.

#### Steps

1. **Create PWA Manifest** (`LocationGroupMap.Blazor/wwwroot/manifest.json`):
```json
{
  "name": "Location Group Map",
  "short_name": "GroupMap",
  "start_url": "/",
  "display": "standalone",
  "background_color": "#ffffff",
  "theme_color": "#007bff",
  "orientation": "portrait",
  "scope": "/",
  "icons": [
    {
      "src": "/icon-192x192.png",
      "sizes": "192x192",
      "type": "image/png",
      "purpose": "any"
    },
    {
      "src": "/icon-512x512.png",
      "sizes": "512x512",
      "type": "image/png",
      "purpose": "any"
    }
  ],
  "screenshots": [
    {
      "src": "/screenshot-540x720.png",
      "sizes": "540x720",
      "type": "image/png",
      "form_factor": "narrow"
    }
  ]
}
```

2. **Reference Manifest in index.html**:
```html
<link rel="manifest" href="manifest.json" />
```

3. **Create Service Worker** (`LocationGroupMap.Blazor/wwwroot/service-worker.js`):
```javascript
const CACHE_NAME = 'locationgroupmap-v1';
const urlsToCache = [
  '/',
  '/index.html',
  '/css/app.css',
  '/js/map-interop.js',
  '/offline.html'
];

self.addEventListener('install', event => {
  event.waitUntil(
    caches.open(CACHE_NAME).then(cache => cache.addAll(urlsToCache))
  );
  self.skipWaiting();
});

self.addEventListener('fetch', event => {
  if (event.request.method !== 'GET') return;
  event.respondWith(
    caches.match(event.request).then(response => {
      return response || fetch(event.request).catch(() => {
        return caches.match('/offline.html');
      });
    })
  );
});
```

4. **Deploy to HTTPS** (required for PWA):
   - Use Azure App Service with free SSL
   - Or use Let's Encrypt with Nginx/Apache
   - Or use Cloudflare free tier

5. **Users Install**:
   - Navigate to app URL in Chrome/Edge
   - Browser shows "Install app" prompt
   - Users click to install
   - App appears on home screen

### Scenario 3: iOS via PWA

iOS (Safari) supports PWA with limitations:
- No Push Notifications
- Limited offline support
- No background sync

#### Setup for iOS:
```html
<!-- Add to index.html -->
<meta name="apple-mobile-web-app-capable" content="yes" />
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent" />
<meta name="apple-mobile-web-app-title" content="GroupMap" />
<link rel="apple-touch-icon" href="/apple-touch-icon.png" />
```

Users then:
1. Open app URL in Safari
2. Tap Share > Add to Home Screen
3. App installs

### Scenario 4: Native iOS/Android Apps (Future)

For production releases, build native wrappers:

#### Android - Cordova/Capacitor
```bash
npx cap init LocationGroupMap
npx cap add android
# Add Blazor WASM as web content
```

#### iOS - Xamarin.Forms or Native Swift
Build native iOS app that embeds web view of Blazor app.

---

## Production Checklist

### Security
- [ ] Enable HTTPS (SSL/TLS certificate)
- [ ] Implement proper authentication (Azure AD, OAuth2)
- [ ] Add rate limiting to API endpoints
- [ ] Use CORS judiciously (not allow *origin)
- [ ] Implement user roles/permissions
- [ ] Add request validation

### Performance
- [ ] Enable gzip compression on API
- [ ] Cache static Blazor assets
- [ ] Use CDN for Leaflet JS/CSS
- [ ] Optimize database queries (add indexes)
- [ ] Implement location update batching

### Reliability
- [ ] Set up database backups (daily)
- [ ] Monitor API uptime (Application Insights)
- [ ] Set up logging (Serilog or Azure Monitor)
- [ ] Test failover procedures
- [ ] Use connection pooling for database

### Scalability
- [ ] Use Azure SignalR Service (instead of in-process)
- [ ] Implement horizontal scaling (load balancer)
- [ ] Use Redis for caching/sessions
- [ ] Monitor resource usage

---

## Environment-Specific Configuration

### Development (`appsettings.Development.json`)
```json
{
  "Logging": { "LogLevel": { "Default": "Debug" } },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=LocationGroupMap;Username=postgres;Password=postgres"
  },
  "AllowedHosts": "*"
}
```

### Staging (`appsettings.Staging.json`)
```json
{
  "Logging": { "LogLevel": { "Default": "Information" } },
  "ConnectionStrings": {
    "DefaultConnection": "Host=staging-db.azure.com;Database=LocationGroupMapStaging;Username=admin;Password=***"
  },
  "AllowedHosts": "staging.example.com"
}
```

### Production (`appsettings.Production.json`)
```json
{
  "Logging": { "LogLevel": { "Default": "Warning" } },
  "ConnectionStrings": {
    "DefaultConnection": "Host=prod-db.azure.com;Database=LocationGroupMap;Username=admin;Password=***"
  },
  "AllowedHosts": "app.example.com",
  "Https": { "Required": true }
}
```

---

## Monitoring & Analytics

### Application Insights (Azure)
```csharp
// In Program.cs
builder.Services.AddApplicationInsightsTelemetry();
builder.Services.AddLogging(logging =>
{
    logging.AddApplicationInsights();
});
```

### Key Metrics to Monitor
- API response time
- SignalR connection count
- Database query performance
- Location update lag
- Error rates

### Alerts
- API down (response time > 5s)
- Database connection failures
- SignalR disconnections > 10%
- Error rate > 1%

---

## Rollback Procedures

### Blue-Green Deployment
1. Deploy new version to "Green" environment
2. Run tests on Green
3. Switch load balancer to Green
4. Keep "Blue" running for quick rollback

### Database Migration Rollback
```sql
-- Keep migration history
SELECT * FROM __EFMigrationsHistory;

-- Rollback to previous migration
dotnet ef database update PreviousMigrationName
```

---

## Costs Estimate (Monthly)

| Component | Service | Cost |
|-----------|---------|------|
| API | Azure App Service (B1) | $12 |
| Frontend | Azure App Service (B1) | $12 |
| Database | PostgreSQL (Basic) | $25 |
| SignalR | Standard tier | $1 per unit |
| Storage | Azure Storage (100GB) | $2.30 |
| CDN | Cloudflare (free tier) | Free |
| **Total** | | ~$50-100 |

For personal/small team use, adjust tiers down (free tier available for small projects).

---

## Sample CI/CD Pipeline (GitHub Actions)

```yaml
name: Deploy

on:
  push:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v2
      - uses: actions/setup-dotnet@v1
        with:
          dotnet-version: '10.0.x'
      
      - run: dotnet build
      - run: dotnet test
      - run: dotnet publish -c Release
      
      - name: Deploy to Azure
        uses: azure/webapps-deploy@v2
        with:
          app-name: LocationGroupMapApi
          publish-profile: ${{ secrets.AZURE_PUBLISH_PROFILE }}
          package: './LocationGroupMap.Api/bin/Release/net10.0/publish'
```

---

## Support & Troubleshooting

### Common Issues

**SignalR "Failed to connect"**
- Check firewall allows WebSocket
- Verify API endpoint is correct
- Enable detailed logging

**Geolocation "Permission Denied"**
- Must use HTTPS in production
- User must grant permission
- Add retry with fallback

**Map blank/not loading**
- Check browser console
- Verify Leaflet CDN is accessible
- Check for CSP (Content Security Policy) violations

**Database connection timeout**
- Check connection string
- Verify firewall rules
- Increase timeout value
- Check database logs
