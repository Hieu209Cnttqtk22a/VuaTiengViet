# PlayerDataStore.cs

## Mục đích
Service quản lý dữ liệu tiến độ chơi game của người dùng trong VuaTiengViet. Chịu trách nhiệm:
- Lưu trữ và truy xuất thông tin game progress từ SQLite database
- Quản lý điểm số theo từng độ khó (Easy/Normal/Hard)
- Theo dõi coins và thống kê người chơi
- Đồng bộ dữ liệu giữa authentication và player profile
- Hỗ trợ leaderboard và achievement system

## Namespace và Dependencies
```csharp
namespace VuaTiengViet.Services
using Microsoft.Data.Sqlite;
using VuaTiengViet.DomainModels;
using System.Text.Json;
```

## Cấu trúc Class

### Properties và Configuration
```csharp
public string FilePath { get; }  // Legacy JSON path (backward compatibility)

private static readonly JsonSerializerOptions Opt = new()
{
    WriteIndented = true,
    PropertyNameCaseInsensitive = true,
    AllowTrailingCommas = true,
    ReadCommentHandling = JsonCommentHandling.Skip
};
```

### Constructor
```csharp
public PlayerDataStore(string? customPath = null)
```

**Chức năng:**
- Thiết lập đường dẫn legacy JSON file cho backward compatibility
- Gọi `SqliteMigration.EnsureDatabase()` để đảm bảo database schema
- Kiểm tra số lượng records hiện tại (không auto-seed data)
- Khởi tạo connection string cho SQLite operations

**Database Check:**
```sql
SELECT COUNT(1) FROM PlayerData
```
- Kiểm tra database có dữ liệu hay không
- Không tự động tạo dummy data (khác với AuthStore)

## Core Data Operations

### 1. LoadAll() - Đọc tất cả player data
```csharp
public List<PlayerData> LoadAll()
```

**SQL Query:**
```sql
SELECT Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc 
FROM PlayerData
```

**Data Mapping Process:**
```csharp
outList.Add(new PlayerData
{
    Email = rdr.IsDBNull(0) ? "" : rdr.GetString(0),
    Username = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
    Coins = rdr.IsDBNull(2) ? 0 : rdr.GetInt32(2),
    HighestScore = rdr.IsDBNull(3) ? 0 : rdr.GetInt32(3),
    HighestScoreEasy = rdr.IsDBNull(4) ? 0 : rdr.GetInt32(4),
    HighestScoreNormal = rdr.IsDBNull(5) ? 0 : rdr.GetInt32(5),
    HighestScoreHard = rdr.IsDBNull(6) ? 0 : rdr.GetInt32(6),
    CreatedUtc = rdr.IsDBNull(7) ? DateTime.MinValue : DateTime.Parse(rdr.GetString(7)),
    UpdatedUtc = rdr.IsDBNull(8) ? DateTime.MinValue : DateTime.Parse(rdr.GetString(8))
});
```

**Đặc điểm:**
- NULL-safe mapping cho tất cả columns
- DateTime parsing từ ISO format strings
- Exception safety: return empty list nếu có lỗi
- Hỗ trợ cả legacy và new score columns

### 2. SaveAll(List<PlayerData>) - Ghi đè toàn bộ data
```csharp
public void SaveAll(List<PlayerData> list)
```

**Transaction Strategy:**
```sql
-- Trong transaction:
DELETE FROM PlayerData;
INSERT INTO PlayerData (Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc) 
VALUES ($e,$u,$c,$h,$he,$hn,$hh,$cu,$uu);
-- Repeat INSERT cho mỗi player
```

**Parameter Binding:**
```csharp
pe.Value = p.Email ?? "";
pu.Value = p.Username ?? "";
pc.Value = p.Coins;
ph.Value = p.HighestScore;
phe.Value = p.HighestScoreEasy;
phn.Value = p.HighestScoreNormal;
phh.Value = p.HighestScoreHard;
pcu.Value = p.CreatedUtc.ToString("o");  // ISO 8601 format
puu.Value = p.UpdatedUtc.ToString("o");
```

**Đặc điểm:**
- Atomic operation với transaction
- DELETE + INSERT approach (đơn giản hóa logic)
- Parameterized queries chống SQL injection
- DateTime serialization theo chuẩn ISO 8601

## Player Profile Management

### 3. GetByEmail(string) - Tìm player theo email
```csharp
public PlayerData? GetByEmail(string email)
```

**Logic:**
- Validate input (null/whitespace check)
- Load tất cả data và filter bằng LINQ
- Case-insensitive email comparison
- Return null nếu không tìm thấy

**Performance Note:** Hiện tại load all data - có thể optimize bằng direct SQL query.

### 4. GetOrCreate(string email, string username) - Lấy hoặc tạo player profile
```csharp
public PlayerData GetOrCreate(string email, string username)
```

**Workflow:**

#### A. Existing Player Found
```csharp
var existing = all.FirstOrDefault(p => string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));
if (existing != null)
{
    // Sync username nếu thay đổi
    if (!string.IsNullOrWhiteSpace(username) && existing.Username != username)
    {
        existing.Username = username.Trim();
        existing.UpdatedUtc = DateTime.UtcNow;
        SaveAll(all);
    }
    return existing;
}
```

#### B. Create New Player
```csharp
var pd = new PlayerData
{
    Email = (email ?? "").Trim(),
    Username = (username ?? "").Trim(),
    Coins = 0,                    // Start với 0 coins
    HighestScore = 0,             // Legacy score
    HighestScoreEasy = 0,         // Điểm cao nhất độ dễ
    HighestScoreNormal = 0,       // Điểm cao nhất độ bình thường
    HighestScoreHard = 0,         // Điểm cao nhất độ khó
    CreatedUtc = DateTime.UtcNow,
    UpdatedUtc = DateTime.UtcNow
};
```

#### C. Username Fallback từ AuthStore
```csharp
if (string.IsNullOrWhiteSpace(pd.Username))
{
    try
    {
        var auth = new AuthStore();
        var u = auth.LoadAll().FirstOrDefault(a => 
            string.Equals(a.Email?.Trim(), pd.Email, StringComparison.OrdinalIgnoreCase));
        if (u != null && !string.IsNullOrWhiteSpace(u.Username)) 
            pd.Username = u.Username.Trim();
    }
    catch { /* Ignore auth lookup errors */ }
}
```

**Đặc điểm:**
- Idempotent operation (safe to call multiple times)
- Automatic username sync từ AuthStore
- Default values cho new players
- Transaction safety cho concurrent access

### 5. Upsert(PlayerData) - Cập nhật hoặc thêm mới
```csharp
public void Upsert(PlayerData data)
```

**Logic:**
```csharp
var all = LoadAll();
var idx = all.FindIndex(p => string.Equals(p.Email, data.Email, StringComparison.OrdinalIgnoreCase));
data.UpdatedUtc = DateTime.UtcNow;  // Auto-update timestamp
if (idx >= 0) 
    all[idx] = data;  // Update existing
else 
    all.Add(data);    // Insert new
SaveAll(all);
```

**Đặc điểm:**
- Automatic UpdatedUtc timestamp
- Email-based unique constraint
- Replace entire object (not field-level merge)
- Atomic operation với transaction

## Nơi được sử dụng

### Authentication Flow
- **`LoginViewModel`**: Gọi `GetOrCreate()` sau successful login
- **`AuthShellViewModel`**: Khởi tạo player profile cho new registrations

### Game Sessions
- **`UserMenuViewModel`**: Load player stats và coins
- **`Vong1ViewModel`**: Update scores theo difficulty sau game completion
- **`Vong2ViewModel`**: Save progress và achievements

### Profile Management
- **`ProfileViewModel`**: Display và edit player information
- **Admin UI**: Bulk operations và user management

### Leaderboard System
- **`LeaderBoardViewModel`**: Query top players by score/difficulty

## Game Score Management

### Score Categories
```csharp
public int HighestScore { get; set; }        // Legacy: tổng điểm cao nhất
public int HighestScoreEasy { get; set; }    // Vòng 1 - Độ dễ
public int HighestScoreNormal { get; set; }  // Vòng 1 - Độ bình thường  
public int HighestScoreHard { get; set; }    // Vòng 1 - Độ khó
```

### Score Update Workflow
```csharp
// Trong Vong1ViewModel sau khi complete game:
var player = playerDataStore.GetByEmail(currentUser.Email);
if (finalScore > player.HighestScoreEasy)  // Tùy theo difficulty
{
    player.HighestScoreEasy = finalScore;
    player.Coins += bonusCoins;
    playerDataStore.Upsert(player);
}
```

## Database Schema Integration

### Bảng PlayerData Structure
```sql
CREATE TABLE PlayerData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,                    -- Link với AuthUser.Email
    Username TEXT,                          -- Display name
    Coins INTEGER,                          -- Game currency
    HighestScore INTEGER,                   -- Legacy score
    HighestScoreEasy INTEGER DEFAULT 0,     -- Score per difficulty
    HighestScoreNormal INTEGER DEFAULT 0,
    HighestScoreHard INTEGER DEFAULT 0,
    CreatedUtc TEXT,                        -- ISO datetime
    UpdatedUtc TEXT                         -- ISO datetime
);
```

### Relationship với AuthUser
- **Logical Foreign Key**: `PlayerData.Email` ↔ `AuthUser.Email`
- **One-to-One**: Mỗi auth user có 1 player profile
- **No Physical Constraint**: Để đơn giản hóa operations

### Migration Support
- Automatic schema evolution qua `SqliteMigration`
- Backward compatibility với JSON legacy data
- Column additions qua ALTER TABLE statements

## Performance Characteristics

### Current Approach: Load-All Pattern
**Pros:**
- Đơn giản và consistent
- Safe cho concurrent operations
- Easy debugging và testing

**Cons:**
- Không scale với nhiều users (>1000)
- Memory usage cao khi load all data
- Slow cho single-record operations

### Optimization Opportunities

#### 1. Direct SQL Queries
```csharp
public PlayerData? GetByEmailOptimized(string email)
{
    using var conn = new SqliteConnection($"Data Source={GetDbPath()}");
    conn.Open();
    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT * FROM PlayerData WHERE LOWER(Email) = LOWER(?)";
    cmd.Parameters.AddWithValue("$1", email);
    // ... single record parsing
}
```

#### 2. Selective Updates
```csharp
public void UpdateScoreOnly(string email, int newScore, string difficulty)
{
    using var conn = new SqliteConnection($"Data Source={GetDbPath()}");
    conn.Open();
    using var cmd = conn.CreateCommand();
    cmd.CommandText = $"UPDATE PlayerData SET HighestScore{difficulty} = ?, UpdatedUtc = ? WHERE LOWER(Email) = LOWER(?)";
    cmd.Parameters.AddWithValue("$1", newScore);
    cmd.Parameters.AddWithValue("$2", DateTime.UtcNow.ToString("o"));
    cmd.Parameters.AddWithValue("$3", email);
    cmd.ExecuteNonQuery();
}
```

#### 3. Indexed Queries
```sql
-- Performance indexes
CREATE INDEX IF NOT EXISTS idx_playerdata_email ON PlayerData(Email);
CREATE INDEX IF NOT EXISTS idx_playerdata_highscore ON PlayerData(HighestScore DESC);
```

## Error Handling Strategy

### Exception Safety
- **LoadAll()**: Catch all → return empty list
- **SaveAll()**: Let database exceptions bubble up
- **GetOrCreate()**: Graceful fallback cho AuthStore lookup

### Data Validation
```csharp
// Safe string handling
Email = (email ?? "").Trim(),
Username = (username ?? "").Trim(),

// Safe parsing
CreatedUtc = rdr.IsDBNull(7) ? DateTime.MinValue : DateTime.Parse(rdr.GetString(7))
```

### Transaction Rollback
- Automatic rollback khi SaveAll() fails
- Consistent state preservation
- No partial updates

## Testing Scenarios

### Unit Tests
```csharp
[Test] public void GetOrCreate_ExistingEmail_ReturnsExisting()
[Test] public void GetOrCreate_NewEmail_CreatesWithDefaults()
[Test] public void Upsert_ExistingPlayer_UpdatesTimestamp()
[Test] public void LoadAll_EmptyDatabase_ReturnsEmptyList()
[Test] public void SaveAll_ValidData_PersistsCorrectly()
```

### Integration Tests
- Database file cleanup
- Concurrent access scenarios
- Migration from JSON legacy data
- Performance với large datasets

## Future Enhancements

### 1. Performance Optimization
- Implement indexed queries
- Add connection pooling
- Optimize single-record operations
- Add caching layer

### 2. Advanced Features
```csharp
// Game statistics
public class PlayerStats
{
    public int TotalGamesPlayed { get; set; }
    public int WinStreak { get; set; }
    public TimeSpan TotalPlayTime { get; set; }
    public Dictionary<string, int> AchievementProgress { get; set; }
}

// Leaderboard optimization
public List<PlayerData> GetTopPlayers(string difficulty, int limit = 10)
public PlayerData GetPlayerRank(string email, string difficulty)
```

### 3. Data Analytics
- Game session tracking
- Performance metrics per difficulty
- Player engagement analytics
- Achievement completion rates

### 4. Backup & Sync
- Cloud backup integration
- Multi-device sync
- Data export/import functionality
- Audit trail cho score changes