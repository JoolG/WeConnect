# Development Guide

## Project Structure Overview

```
LocationGroupMap/
├── LocationGroupMap.Api/                    # ASP.NET Core Web API
│   ├── Controllers/
│   │   ├── GroupsController.cs             # Group CRUD endpoints
│   │   ├── LocationsController.cs          # Location update endpoint
│   │   └── MeetingPointsController.cs      # Meeting point endpoints
│   ├── Hubs/
│   │   └── LocationHub.cs                  # SignalR real-time hub
│   ├── Services/
│   │   ├── GroupService.cs                 # Business logic for groups
│   │   ├── LocationService.cs              # Location calculations
│   │   └── JoinCodeGenerator.cs            # 6-char code generation
│   ├── Data/
│   │   ├── AppDbContext.cs                 # EF Core DbContext
│   │   └── Migrations/                     # Auto-generated migrations
│   ├── Program.cs                          # API configuration & startup
│   └── appsettings.json                    # Configuration
│
├── LocationGroupMap.Blazor/                # Blazor WebAssembly Frontend
│   ├── Pages/
│   │   └── Index.razor                     # Main map page (root route /)
│   ├── Components/
│   │   ├── CreateGroupForm.razor           # Create group dialog
│   │   └── JoinGroupForm.razor             # Join group dialog
│   ├── Layout/
│   │   └── MainLayout.razor                # Master layout
│   ├── wwwroot/
│   │   ├── index.html                      # Entry point (includes Leaflet)
│   │   ├── css/
│   │   │   ├── app.css                     # App styles
│   │   │   └── bootstrap.min.css           # Bootstrap framework
│   │   └── js/
│   │       └── map-interop.js              # JS interop for Leaflet
│   ├── _Imports.razor                      # Global using statements
│   └── App.razor                           # Root component
│
├── LocationGroupMap.Shared/                # Shared Data Models
│   └── Models.cs                           # All DTOs and entities
│
└── global.json                             # .NET version pinning
```

---

## How to Add a New Feature

### Example: Add "Rename Group" Feature

#### 1. **Update Database Model** (`LocationGroupMap.Shared/Models.cs`)
Add any new fields to the `Group` entity if needed.

#### 2. **Update DbContext** (`LocationGroupMap.Api/Data/AppDbContext.cs`)
No changes needed for existing models, but add new migrations:
```bash
dotnet ef migrations add AddGroupRenameFeature
```

#### 3. **Add Business Logic** (`LocationGroupMap.Api/Services/GroupService.cs`)
```csharp
public async Task RenameGroupAsync(int groupId, string newName, string userId)
{
    var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == groupId);
    if (group == null)
        throw new InvalidOperationException("Group not found");
    
    if (group.OwnerId != userId)
        throw new UnauthorizedAccessException("Only owner can rename");
    
    group.Name = newName;
    await _db.SaveChangesAsync();
}
```

#### 4. **Add API Endpoint** (`LocationGroupMap.Api/Controllers/GroupsController.cs`)
```csharp
[HttpPost("{groupId}/rename")]
public async Task<ActionResult> RenameGroup(int groupId, [FromBody] RenameGroupRequest request)
{
    try
    {
        var userId = User.FindFirst("sub")?.Value ?? Guid.NewGuid().ToString();
        await _groupService.RenameGroupAsync(groupId, request.NewName, userId);
        return Ok();
    }
    catch (UnauthorizedAccessException)
    {
        return Forbid();
    }
}
```

#### 5. **Add Request DTO** (`LocationGroupMap.Shared/Models.cs`)
```csharp
public class RenameGroupRequest
{
    public string NewName { get; set; } = string.Empty;
}
```

#### 6. **Update Blazor UI** (`LocationGroupMap.Blazor/Pages/Index.razor`)
```razor
<button class="btn btn-secondary btn-sm" @onclick="() => ShowRenameGroup = true">
    Rename
</button>

@if (ShowRenameGroup)
{
    <div class="alert alert-info p-2">
        <input type="text" class="form-control mb-2" @bind="NewGroupName" placeholder="New group name" />
        <div class="btn-group btn-group-sm w-100">
            <button class="btn btn-primary" @onclick="RenameGroup">Rename</button>
            <button class="btn btn-secondary" @onclick="() => ShowRenameGroup = false">Cancel</button>
        </div>
    </div>
}

@code {
    private string NewGroupName = "";
    private bool ShowRenameGroup = false;

    private async Task RenameGroup()
    {
        await Http.PostAsJsonAsync($"api/groups/{CurrentGroupId}/rename", 
            new { newName = NewGroupName });
        await LoadGroupInfo();
        ShowRenameGroup = false;
    }
}
```

#### 7. **Test**
- Build: `dotnet build`
- Test in browser
- Test with API (curl/Postman)

---

## Common Tasks

### Add API Endpoint

1. Create method in Service (e.g., `GroupService.cs`)
2. Create method in Controller (e.g., `GroupsController.cs`)
3. Create Request/Response DTOs in `Shared/Models.cs`
4. Add Blazor component or update existing page
5. Test in browser and with curl

### Update Database Schema

1. Modify entity in `Shared/Models.cs`
2. Update `OnModelCreating` in `AppDbContext.cs` if needed
3. Create migration:
   ```bash
   cd LocationGroupMap.Api
   dotnet ef migrations add DescriptiveName
   ```
4. Migrations run automatically on API startup

### Add Real-time Feature

1. Add method to `LocationHub.cs`
2. Call `Clients.Group()` to broadcast
3. In Blazor, add handler in `OnInitializedAsync()`:
   ```csharp
   hubConnection.On<DataType>("MethodName", HandleData);
   ```

### Add Form Validation

**Blazor Component**
```razor
<input type="text" @bind="UserInput" />
@if (!string.IsNullOrWhiteSpace(ValidationError))
{
    <div class="alert alert-danger">@ValidationError</div>
}

@code {
    private async Task Submit()
    {
        if (string.IsNullOrWhiteSpace(UserInput))
        {
            ValidationError = "Input is required";
            return;
        }
        // Process...
    }
}
```

**API Validation**
```csharp
[HttpPost]
public async Task<ActionResult> Create([FromBody] CreateRequest request)
{
    if (string.IsNullOrWhiteSpace(request.Name))
        return BadRequest("Name is required");
    
    if (request.Name.Length > 100)
        return BadRequest("Name too long");
    
    // Process...
}
```

---

## Debugging

### API Debugging

**Enable detailed logging**
```json
// appsettings.Development.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore": "Debug"
    }
  }
}
```

**Debug in VS Code**
```bash
# Start with debugger
dotnet run --configuration Debug

# Set breakpoints and attach VSCode debugger
```

**Console Output**
```csharp
Console.WriteLine($"Debug: {variable}");
_logger.LogDebug("Message: {value}", variable);
```

### Blazor Debugging

**Browser DevTools Console**
```javascript
// Check SignalR connection
console.log(window.signalRConnection?.state);

// Check map state
console.log(window.mapModule.maps);

// Trigger location update manually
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

**Blazor Developer Extension** (Chrome)
- Inspect component hierarchy
- Modify component state
- Inspect performance

### Database Debugging

**Direct SQL Queries**
```bash
psql -U postgres -d LocationGroupMap

# View groups
SELECT * FROM Groups;

# View members
SELECT * FROM GroupMembers;

# View location updates
SELECT * FROM LocationUpdates ORDER BY timestamp DESC LIMIT 10;
```

**EF Core SQL Logging**
```csharp
// In Program.cs
options.LogTo(Console.WriteLine);

// Or more detailed
options.LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name });
```

---

## Performance Tips

### API Optimization
- Use `.AsNoTracking()` for read-only queries:
  ```csharp
  _db.Groups.AsNoTracking().Where(...)
  ```
- Use projections to load only needed columns:
  ```csharp
  _db.GroupMembers.Select(m => new { m.Id, m.DisplayName })
  ```
- Add indexes for frequent queries (see DATABASE.md)

### Blazor Optimization
- Use `@key` directive to preserve component state:
  ```razor
  @foreach (var member in members)
  {
      <MemberCard @key="member.Id" Member="member" />
  }
  ```
- Lazy load data:
  ```csharp
  protected override async Task OnParametersSetAsync()
  {
      // Load only when needed
  }
  ```
- Use virtualization for large lists:
  ```razor
  <Virtualize Items="members">
      @context.DisplayName
  </Virtualize>
  ```

### Map Optimization
- Debounce location updates (don't update on every geolocation change)
- Use marker clustering for >100 members
- Lazy-load Leaflet plugins only when needed

---

## Testing

### API Testing with HTTP Client

**Create test file** `LocationGroupMap.Api.Tests/GroupServiceTests.cs`
```csharp
[Fact]
public async Task CreateGroup_ShouldGenerateUniqueJoinCode()
{
    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase("test")
        .Options;

    using var context = new AppDbContext(options);
    var service = new GroupService(context, new JoinCodeGenerator());

    var group = await service.CreateGroupAsync("Test Group", "user-1");

    Assert.NotNull(group.JoinCode);
    Assert.Equal(6, group.JoinCode.Length);
}
```

### UI Testing

**Basic smoke test**
1. Load app
2. Create group
3. Join group in another browser
4. Verify both users appear on map
5. Set meeting point
6. Verify arrows point to meeting point

### Load Testing

```bash
# Using Apache Bench
ab -n 1000 -c 10 http://localhost:5000/api/groups/1

# Using k6 for load testing
k6 run script.js
```

---

## Code Style & Standards

### C# Conventions
- Use `async/await` for I/O operations
- Use LINQ for queries
- Use nullable reference types: `string?`
- Follow Microsoft naming conventions (PascalCase for public, camelCase for private)

### Example:
```csharp
public class GroupService
{
    private readonly AppDbContext _db;  // Private field: _camelCase
    private readonly ILogger _logger;

    public async Task<GroupInfoResponse?> GetGroupInfoAsync(int groupId)  // Public method: PascalCase
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == groupId);
        if (group == null)
            return null;

        // ...
    }
}
```

### Blazor Conventions
- Use `@code` block for logic
- Use `@foreach` for lists
- Use `@if` for conditionals
- Extract complex logic to code-behind or separate component

### Example:
```razor
@foreach (var member in CurrentGroup?.Members ?? new())
{
    <div class="member-item">
        <strong>@member.DisplayName</strong>
    </div>
}
```

---

## Git Workflow

### Branching Strategy
```bash
# Create feature branch
git checkout -b feature/rename-group

# Make changes and commit
git add .
git commit -m "feat: add rename group functionality"

# Push and create PR
git push origin feature/rename-group
```

### Commit Message Format
```
feat:      A new feature
fix:       A bug fix
docs:      Documentation changes
style:     Code style (formatting, missing semicolons, etc)
refactor:  Code refactoring
perf:      Performance improvements
test:      Adding or updating tests
chore:     Build, dependency updates, etc

Examples:
- feat: add real-time member tracking
- fix: handle null location data
- docs: update README with deployment steps
```

---

## Troubleshooting Development Issues

### Build Fails: "The type or namespace name 'X' could not be found"
- Ensure project reference is added: `dotnet add [project] reference [reference]`
- Clean and rebuild: `dotnet clean && dotnet build`

### SignalR Connection Fails Locally
- Check API is running on correct port
- Verify firewall isn't blocking
- Check browser console for error message
- Try different SignalR transport in Program.cs

### Database Migration Fails
- Check PostgreSQL is running
- Verify connection string
- Try dropping database and recreating: `DROP DATABASE LocationGroupMap;`
- Run migration: `dotnet ef database update`

### Map Not Rendering
- Verify Leaflet script is loaded (DevTools > Network > leaflet.min.js)
- Check for JavaScript errors in console
- Verify map container has height/width: `#map { width: 100%; height: 100%; }`
- Call `mapModule.initializeMap()` after Blazor renders

---

## Resources

- **Blazor Documentation**: https://learn.microsoft.com/en-us/aspnet/core/blazor/
- **ASP.NET Core**: https://learn.microsoft.com/en-us/aspnet/core/
- **Entity Framework**: https://learn.microsoft.com/en-us/ef/core/
- **SignalR**: https://learn.microsoft.com/en-us/aspnet/core/signalr/
- **Leaflet.js**: https://leafletjs.com/reference.html
- **C# Coding Standards**: https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

---

**Happy developing! 🚀**
