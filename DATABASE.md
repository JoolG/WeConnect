# Database Schema

## Overview

The application uses PostgreSQL with Entity Framework Core. Migrations are auto-applied on startup.

## Tables

### Groups
Represents a group that members can join.

| Column | Type | Notes |
|--------|------|-------|
| `id` | int (PK) | Primary key, auto-increment |
| `name` | varchar(100) | Group name (required) |
| `join_code` | varchar(10) | Unique 6-char code (e.g., "ABC123") |
| `owner_id` | varchar(128) | User ID of group creator |
| `created_at` | timestamp | UTC creation time |

**Indexes**
- `join_code` (UNIQUE)

**Example**
```sql
INSERT INTO Groups (name, join_code, owner_id, created_at) 
VALUES ('Team A', 'ABC123', 'user-1', NOW());
```

---

### GroupMembers
Tracks members in each group.

| Column | Type | Notes |
|--------|------|-------|
| `id` | int (PK) | Primary key, auto-increment |
| `group_id` | int (FK) | Foreign key to Groups |
| `user_id` | varchar(128) | Unique user identifier |
| `display_name` | varchar(100) | User's display name |
| `color` | varchar(7) | Hex color (e.g., "#FF0000") |
| `last_latitude` | double | Latest latitude |
| `last_longitude` | double | Latest longitude |
| `heading` | double | Direction in degrees (0-360) |
| `last_seen_utc` | timestamp | Last location update time |
| `joined_at` | timestamp | When member joined group |

**Indexes**
- `(group_id, user_id)` (UNIQUE)
- `group_id` (for filtering members by group)

**Example**
```sql
INSERT INTO GroupMembers 
(group_id, user_id, display_name, color, last_latitude, last_longitude, last_seen_utc, joined_at)
VALUES (1, 'user-1', 'Alice', '#FF0000', 40.7128, -74.0060, NOW(), NOW());
```

---

### MeetingPoints
Stores meeting points set by group members.

| Column | Type | Notes |
|--------|------|-------|
| `id` | int (PK) | Primary key, auto-increment |
| `group_id` | int (FK) | Foreign key to Groups |
| `latitude` | double | Meeting point latitude |
| `longitude` | double | Meeting point longitude |
| `name` | varchar(100) | Custom name (e.g., "Central Park") |
| `created_by` | varchar(128) | User ID who created it |
| `active` | bool | Whether this is the current meeting point |
| `created_at` | timestamp | UTC creation time |

**Indexes**
- `group_id` (for filtering by group)
- `(group_id, active)` (for finding active meeting point)

**Example**
```sql
INSERT INTO MeetingPoints 
(group_id, latitude, longitude, name, created_by, active, created_at)
VALUES (1, 40.7850, -73.9735, 'Central Park', 'user-1', true, NOW());
```

---

### LocationUpdates
Historical record of all location updates (for future features).

| Column | Type | Notes |
|--------|------|-------|
| `id` | int (PK) | Primary key, auto-increment |
| `member_id` | int (FK) | Foreign key to GroupMembers |
| `latitude` | double | Latitude at this timestamp |
| `longitude` | double | Longitude at this timestamp |
| `speed` | double | Speed in m/s (nullable) |
| `course` | double | Direction in degrees (nullable) |
| `timestamp` | timestamp | When location was recorded |

**Indexes**
- `(member_id, timestamp DESC)` (for querying location history)

**Example**
```sql
INSERT INTO LocationUpdates 
(member_id, latitude, longitude, speed, course, timestamp)
VALUES (1, 40.7128, -74.0060, 5.2, 45.0, NOW());
```

---

## Schema Relationships

```
Groups (1) ──── (Many) GroupMembers
  │                        │
  │                        └──── LocationUpdates
  │
  └──── (1) MeetingPoints (Active)
```

---

## Data Retention

Current implementation stores all data indefinitely. Consider adding:

```sql
-- Delete old location updates (older than 30 days)
DELETE FROM LocationUpdates 
WHERE timestamp < NOW() - INTERVAL '30 days';

-- Archive groups inactive for 90 days
UPDATE Groups 
SET archived = true 
WHERE last_member_activity < NOW() - INTERVAL '90 days';
```

---

## Sample Queries

### Find all members in a group
```sql
SELECT * FROM GroupMembers 
WHERE group_id = 1 
ORDER BY last_seen_utc DESC;
```

### Find stale members (no update for >30 seconds)
```sql
SELECT * FROM GroupMembers 
WHERE group_id = 1 
AND (NOW() AT TIME ZONE 'UTC' - last_seen_utc) > INTERVAL '30 seconds';
```

### Get active meeting point for a group
```sql
SELECT * FROM MeetingPoints 
WHERE group_id = 1 
AND active = true 
LIMIT 1;
```

### Get location history for a member (last 24 hours)
```sql
SELECT * FROM LocationUpdates 
WHERE member_id = 1 
AND timestamp > NOW() - INTERVAL '24 hours'
ORDER BY timestamp DESC;
```

### Find groups by join code
```sql
SELECT * FROM Groups 
WHERE join_code = 'ABC123';
```

### Calculate group center (centroid)
```sql
SELECT 
  group_id,
  AVG(last_latitude) as center_lat,
  AVG(last_longitude) as center_lon
FROM GroupMembers 
WHERE group_id = 1 
AND last_latitude IS NOT NULL
GROUP BY group_id;
```

### Find members near a point (simple distance)
```sql
SELECT *,
  SQRT(
    POWER(last_latitude - 40.7128, 2) + 
    POWER(last_longitude - (-74.0060), 2)
  ) as distance
FROM GroupMembers 
WHERE group_id = 1
ORDER BY distance
LIMIT 5;
```

---

## Spatial Queries (with PostGIS Extension)

For production, consider adding PostGIS for advanced spatial queries:

```sql
-- Install PostGIS
CREATE EXTENSION postgis;

-- Add geometry column
ALTER TABLE GroupMembers 
ADD COLUMN location geometry(POINT, 4326);

-- Update geometry from lat/lon
UPDATE GroupMembers 
SET location = ST_SetSRID(ST_MakePoint(last_longitude, last_latitude), 4326);

-- Find members within 500 meters of meeting point
SELECT gm.* 
FROM GroupMembers gm
JOIN MeetingPoints mp ON gm.group_id = mp.group_id
WHERE mp.active = true
AND ST_DWithin(
  gm.location::geography,
  ST_SetSRID(ST_MakePoint(mp.longitude, mp.latitude), 4326)::geography,
  500  -- 500 meters
);

-- Calculate distance between members (in meters)
SELECT 
  gm1.display_name,
  gm2.display_name,
  ST_Distance(
    gm1.location::geography,
    gm2.location::geography
  ) as distance_meters
FROM GroupMembers gm1
JOIN GroupMembers gm2 ON gm1.group_id = gm2.group_id
WHERE gm1.id < gm2.id
AND gm1.group_id = 1;
```

---

## Performance Optimization

### Indexes to Add

```sql
-- If not auto-created by EF Core
CREATE INDEX idx_group_members_group_id 
ON GroupMembers(group_id);

CREATE INDEX idx_meeting_points_group_id 
ON MeetingPoints(group_id);

CREATE INDEX idx_location_updates_member_id 
ON LocationUpdates(member_id);

-- For stale checking
CREATE INDEX idx_group_members_last_seen 
ON GroupMembers(last_seen_utc);

-- For location history queries
CREATE INDEX idx_location_updates_timestamp 
ON LocationUpdates(timestamp DESC);
```

### Query Statistics

```sql
-- Enable query analysis
ANALYZE;

-- View table sizes
SELECT 
  schemaname,
  tablename,
  pg_size_pretty(pg_total_relation_size(tablename)) as size
FROM pg_catalog.pg_tables 
WHERE schemaname != 'pg_catalog' 
AND schemaname != 'information_schema';

-- Find slow queries
SELECT * FROM pg_stat_statements 
ORDER BY mean_exec_time DESC 
LIMIT 10;
```

---

## Backup & Recovery

### Backup
```bash
# Full backup
pg_dump LocationGroupMap > backup.sql

# Compressed backup
pg_dump LocationGroupMap | gzip > backup.sql.gz

# Directory format (for parallel restore)
pg_dump -Fd LocationGroupMap -f backup_dir
```

### Restore
```bash
# From SQL file
psql LocationGroupMap < backup.sql

# From compressed backup
gunzip -c backup.sql.gz | psql LocationGroupMap

# From directory format
pg_restore -Fd backup_dir -d LocationGroupMap
```

---

## Migration History

EF Core tracks migrations in `__EFMigrationsHistory` table:

```sql
SELECT * FROM __EFMigrationsHistory;
```

### View Current Schema Version
```csharp
// In Program.cs
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
var migrations = db.Database.GetMigrations();
var applied = db.Database.GetAppliedMigrations();
Console.WriteLine($"Total migrations: {migrations.Count()}");
Console.WriteLine($"Applied: {applied.Count()}");
```

---

## Troubleshooting

### Check Table Existence
```sql
SELECT * FROM information_schema.tables 
WHERE table_name IN ('Groups', 'GroupMembers', 'MeetingPoints', 'LocationUpdates');
```

### Check Constraints
```sql
SELECT * FROM information_schema.table_constraints 
WHERE table_name IN ('Groups', 'GroupMembers', 'MeetingPoints', 'LocationUpdates');
```

### Check Indexes
```sql
SELECT tablename, indexname, indexdef 
FROM pg_indexes 
WHERE tablename IN ('groups', 'groupmembers', 'meetingpoints', 'locationupdates');
```

### Reset Database (Development Only)
```bash
# Drop all tables and recreate
dotnet ef database drop --force
dotnet ef database update
```

---

## Future Enhancements

### Proposed Schema Changes

**Add User Profiles**
```sql
CREATE TABLE Users (
  id SERIAL PRIMARY KEY,
  auth_id VARCHAR(128) UNIQUE,
  email VARCHAR(255) UNIQUE,
  profile_picture_url VARCHAR(512),
  created_at TIMESTAMP DEFAULT NOW()
);

ALTER TABLE Groups ADD COLUMN owner_id INT REFERENCES Users(id);
ALTER TABLE GroupMembers ADD COLUMN user_id INT REFERENCES Users(id);
```

**Add Chat Messages**
```sql
CREATE TABLE Messages (
  id SERIAL PRIMARY KEY,
  group_id INT REFERENCES Groups(id),
  member_id INT REFERENCES GroupMembers(id),
  content TEXT NOT NULL,
  created_at TIMESTAMP DEFAULT NOW()
);
```

**Add Notifications**
```sql
CREATE TABLE Notifications (
  id SERIAL PRIMARY KEY,
  group_id INT REFERENCES Groups(id),
  member_id INT REFERENCES GroupMembers(id),
  type VARCHAR(50),  -- 'member_joined', 'meeting_set', etc.
  read BOOLEAN DEFAULT false,
  created_at TIMESTAMP DEFAULT NOW()
);
```

---

## Documentation

For more information:
- Entity Framework Core: https://learn.microsoft.com/en-us/ef/core/
- PostgreSQL: https://www.postgresql.org/docs/
- PostGIS: https://postgis.net/documentation/
