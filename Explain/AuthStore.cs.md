# AuthStore.cs

## Mục đích
Service chịu trách nhiệm quản lý tài khoản người dùng (authentication) trong game VuaTiengViet. Bao gồm:
- Lưu trữ và truy xuất thông tin đăng nhập từ SQLite database
- Xác thực người dùng (login/authentication)
- Đăng ký tài khoản mới với validation
- Quản lý mật khẩu (cập nhật, kiểm tra)
- Phân quyền admin/user thường

## Namespace và Dependencies
```csharp
namespace VuaTiengViet.Services
using Microsoft.Data.Sqlite;
using VuaTiengViet.DomainModels;
using System.Text.Json;
```

## Cấu trúc Class

### Properties và Constants
```csharp
public string FilePath { get; }  // Legacy JSON path (backward compatibility)

private static readonly JsonSerializerOptions Opt = new()
{
    WriteIndented = true,
    PropertyNameCaseInsensitive = true,
    AllowTrailingCommas = true,
    ReadCommentHandling = JsonCommentHandling.Skip
};

private static readonly StringComparison OrdIgnore = StringComparison.OrdinalIgnoreCase;
```

### Constructor
```csharp
public AuthStore(string? customPath = null)
```

**Chức năng:**
- Thiết lập đường dẫn file JSON legacy (cho backward compatibility)
- Gọi `SqliteMigration.EnsureDatabase()` để đảm bảo database và schema tồn tại
- **Không** tự động seed admin account (để tránh tạo tài khoản ngoài ý muốn)

## Core Data Operations

### 1. LoadAll() - Đọc tất cả users
```csharp
public List<AuthUser> LoadAll()
```

**Implementation:**
```sql
SELECT Username,Email,Password,IsAdmin FROM AuthUser
```

**Xử lý:**
- Kết nối SQLite database qua `SqliteMigration.GetDbPath()`
- Map từng row thành `AuthUser` object
- Handle NULL values một cách an toàn
- Convert `IsAdmin` từ INTEGER (0/1) sang boolean
- Return empty list nếu có lỗi (không throw exception)

**Return:** `List<AuthUser>` - Danh sách tất cả users trong database

### 2. SaveAll(List<AuthUser>) - Ghi đè toàn bộ users
```csharp
public void SaveAll(List<AuthUser> users)
```

**Implementation Strategy:**
```sql
-- Trong transaction:
DELETE FROM AuthUser;
INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES (?,?,?,?);
-- Repeat INSERT cho mỗi user
```

**Đặc điểm:**
- Sử dụng Transaction để đảm bảo atomicity
- DELETE + INSERT thay vì UPDATE (đơn giản hóa logic)
- Parameterized queries để tránh SQL injection
- Convert boolean `IsAdmin` thành INTEGER (1/0)

## Authentication Methods

### 3. EmailExists(string) / UsernameExists(string)
```csharp
public bool EmailExists(string email)
public bool UsernameExists(string username)
```

**Logic:**
- Case-insensitive comparison (`StringComparison.OrdinalIgnoreCase`)
- Trim whitespace trước khi so sánh
- Dùng LINQ `Any()` trên kết quả `LoadAll()`

### 4. TryAddUser(AuthUser, out string) - Thêm user với validation
```csharp
public bool TryAddUser(AuthUser user, out string errorCode)
```

**Validation Process:**
1. Load tất cả users hiện tại
2. Trim và normalize email/username
3. Kiểm tra duplicate email (case-insensitive)
4. Kiểm tra duplicate username (case-insensitive)
5. Nếu valid: thêm vào list và gọi `SaveAll()`

**Error Codes:**
- `"Email"` - Email đã tồn tại
- `"Username"` - Username đã tồn tại  
- `""` - Success (no error)

**Return:** `bool` - true nếu thành công

### 5. Register(...) - Wrapper cho đăng ký
```csharp
public bool Register(string username, string email, string password, out string errorCode, bool isAdmin = false)
```

**Chức năng:**
- Tạo `AuthUser` object từ parameters
- Gọi `TryAddUser()` với validation
- Hỗ trợ flag `isAdmin` để tạo admin account

### 6. TryLogin(...) - Xác thực đăng nhập
```csharp
public AuthUser? TryLogin(string userOrEmail, string password, bool requireAdmin = false)
```

**Đặc điểm:**
- **Flexible login:** Chấp nhận cả Email HOẶC Username
- Case-insensitive matching cho identifier
- Exact match cho password (case-sensitive)
- Optional admin requirement check
- Return null nếu không tìm thấy hoặc sai thông tin

**Logic:**
```csharp
return LoadAll().FirstOrDefault(u =>
    (u.Email.Equals(key, OrdIgnore) || u.Username.Equals(key, OrdIgnore)) &&
    u.Password == pass &&
    (!requireAdmin || u.IsAdmin));
```

### 7. UpdatePassword(...) - Cập nhật mật khẩu
```csharp
public bool UpdatePassword(string email, string newPassword)
```

**Process:**
1. Load all users
2. Tìm user theo email (case-insensitive)
3. Update password field
4. Save toàn bộ danh sách
5. Return success status

## Legacy/Compatibility Methods

### Synchronous Wrappers
```csharp
public bool ExistsEmail(string email) => EmailExists(email);
public bool ExistsUserName(string username) => UsernameExists(username);
public AuthUser? AuthenticateByEmail(string email, string password, bool requireAdmin = false)
```

### Async Wrappers (Task.FromResult)
```csharp
public Task<bool> ExistsEmailAsync(string email)
public Task<bool> ExistsUserNameAsync(string username)  
public Task<AuthUser?> TryLoginAsync(string userOrEmail, string password, bool requireAdmin = false)
public Task<(bool Ok, string Error)> RegisterAsync(string username, string email, string password, bool isAdmin = false)
public Task<bool> UpdatePasswordAsync(string email, string newPassword)
```

**Lưu ý:** Đây là fake async (dùng `Task.FromResult`) để tương thích với code cũ, không thực sự async.

## Nơi được sử dụng

### ViewModels
- **`LoginViewModel`**: `TryLogin()`, `Register()`, `UpdatePassword()`
- **`AuthShellViewModel`**: Authentication flow, user validation
- **`ProfileViewModel`**: Đọc/cập nhật thông tin tài khoản

### Services  
- **`PlayerDataStore`**: Tra cứu username khi tạo `PlayerData` record mới
- **Admin UI**: Quản lý users, reset passwords

### Application Startup
- **`App.xaml.cs`**: Khởi tạo database qua constructor

## Database Schema Integration

### Bảng AuthUser
```sql
CREATE TABLE AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,  
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL  -- 0=user, 1=admin
);
```

### Migration Support
- Tự động migration từ legacy JSON files
- Backward compatibility với file `playerauth.json`
- Schema evolution qua `SqliteMigration.EnsureDatabase()`

## Security Considerations

### ⚠️ Current Limitations
1. **Plain Text Passwords**: Passwords được lưu dưới dạng plain text
2. **No Rate Limiting**: Không có protection chống brute force
3. **No Password Policies**: Không validate độ mạnh password
4. **No Session Management**: Không có token-based authentication

### 🔒 Recommendations
```csharp
// Future: Hash passwords
public string HashPassword(string password) 
{
    return BCrypt.Net.BCrypt.HashPassword(password);
}

public bool VerifyPassword(string password, string hash)
{
    return BCrypt.Net.BCrypt.Verify(password, hash);
}
```

## Error Handling Strategy

### Exception Safety
- **LoadAll()**: Catch all exceptions → return empty list
- **SaveAll()**: Let database exceptions bubble up (caller responsibility)
- **Validation**: Return error codes instead of throwing

### Defensive Programming
```csharp
// Safe string handling
var mail = (user.Email ?? "").Trim();
var name = (user.Username ?? "").Trim();

// Safe nullable checks
Username = rdr.IsDBNull(0) ? "" : rdr.GetString(0),
IsAdmin = rdr.IsDBNull(3) ? false : rdr.GetInt32(3) != 0
```

## Performance Characteristics

### Current Approach: Load-All Pattern
- **Pros**: Đơn giản, consistent state
- **Cons**: Không scale với nhiều users

### Optimization Opportunities
```csharp
// Future: Direct SQL queries
public bool EmailExistsOptimized(string email)
{
    using var conn = new SqliteConnection($"Data Source={GetDbPath()}");
    conn.Open();
    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE LOWER(Email) = LOWER(?)";
    cmd.Parameters.AddWithValue("$1", email);
    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
}
```

## Testing Considerations

### Unit Test Scenarios
```csharp
[Test] public void EmailExists_CaseInsensitive_ReturnsTrue()
[Test] public void TryAddUser_DuplicateEmail_ReturnsFalseWithEmailError()  
[Test] public void TryLogin_ValidEmailAndPassword_ReturnsUser()
[Test] public void TryLogin_InvalidPassword_ReturnsNull()
[Test] public void Register_NewUser_Success()
```

### Integration Testing
- Database transaction rollback
- SQLite file cleanup
- Migration scenarios

## Future Enhancements

### 1. Password Security
- Implement BCrypt/Argon2 hashing
- Password strength validation
- Password history/expiration

### 2. Advanced Authentication  
- JWT token-based auth
- OAuth2/SSO integration
- Multi-factor authentication

### 3. Audit Trail
- Login attempt logging
- Password change history
- Admin action tracking

### 4. Performance
- Indexed queries
- Connection pooling
- Caching layer