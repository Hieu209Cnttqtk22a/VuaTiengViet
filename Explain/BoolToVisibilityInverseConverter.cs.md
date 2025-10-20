# BoolToVisibilityInverseConverter.cs

## Mục đích
Converter WPF thực hiện chuyển đổi ngược từ `bool` sang `Visibility`:
- Khi giá trị `true` → `Visibility.Collapsed` (ẩn hoàn toàn)
- Khi giá trị `false` → `Visibility.Visible` (hiển thị)

Đây là đảo ngược của hành vi mặc định `BooleanToVisibilityConverter` của WPF.

## Namespace và Inheritance
```csharp
namespace VuaTiengViet.Utils
[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityInverseConverter : IValueConverter
```

## Interface Implementation

### 1. Phương thức `Convert`
```csharp
public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
{
    if (value is bool b)
        return b ? Visibility.Collapsed : Visibility.Visible;
    return Visibility.Visible;
}
```

**Logic hoạt động:**
- Kiểm tra `value` có phải kiểu `bool` không
- Nếu `true` → trả về `Visibility.Collapsed` (element bị ẩn và không chiếm không gian)
- Nếu `false` → trả về `Visibility.Visible` (element hiển thị bình thường)
- Nếu không phải `bool` → mặc định trả về `Visibility.Visible` (safe fallback)

### 2. Phương thức `ConvertBack`
```csharp
public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
{
    if (value is Visibility v)
        return v != Visibility.Visible;
    return false;
}
```

**Logic hoạt động:**
- Chuyển đổi ngược từ `Visibility` về `bool`
- `Visibility.Visible` → `false`
- Bất kỳ giá trị khác (`Collapsed`, `Hidden`) → `true`
- Nếu không phải `Visibility` → mặc định `false`

## Nơi được sử dụng

### 1. Đăng ký Global trong `App.xaml`
```xml
<Application.Resources>
    <utils:BoolToVisibilityInverseConverter x:Key="BoolToVisibilityInverse"/>
</Application.Resources>
```

### 2. Sử dụng cụ thể trong Views

#### A. `Vong2.xaml` - Game Character Pool
```xml
<!-- Hiển thị ký tự trong pool khi chưa được chọn (IsTaken = false) -->
<TextBlock Text="{Binding Value}" 
           Visibility="{Binding IsTaken, Converter={StaticResource BoolToVisibilityInverse}}"/>
```
**Mục đích:** Trong game vòng 2, khi người chơi chọn một ký tự từ pool thì ký tự đó biến mất (`IsTaken = true` → `Collapsed`).

#### B. `LoginWindow.xaml` - Tái sử dụng local
```xml
<Window.Resources>
    <utils:BoolToVisibilityInverseConverter x:Key="BoolToVisibilityInverseConverter"/>
</Window.Resources>
```

#### C. `RecoveryPassword.xaml` - Tái sử dụng local
```xml
<Window.Resources>
    <utils:BoolToVisibilityInverseConverter x:Key="BoolToVisibilityInverseConverter"/>
</Window.Resources>
```

## Các trường hợp sử dụng điển hình

### 1. **Hide when Complete/Done**
```xml
<!-- Ẩn nút "Send OTP" khi email đã được xác minh -->
<Button Content="Gửi OTP" 
        Visibility="{Binding IsEmailVerified, Converter={StaticResource BoolToVisibilityInverse}}"/>
```

### 2. **Show Placeholder when Empty**
```xml
<!-- Hiển thị placeholder khi chưa có dữ liệu -->
<TextBlock Text="Chưa có dữ liệu" 
           Visibility="{Binding HasData, Converter={StaticResource BoolToVisibilityInverse}}"/>
```

### 3. **Gaming UI States**
```xml
<!-- Hiển thị element khi game chưa bắt đầu -->
<StackPanel Visibility="{Binding IsGameStarted, Converter={StaticResource BoolToVisibilityInverse}}">
    <TextBlock Text="Nhấn để bắt đầu"/>
</StackPanel>
```

## So sánh với Converters khác

| Converter | Input: true | Input: false | Use Case |
|-----------|-------------|--------------|----------|
| `BooleanToVisibilityConverter` (WPF) | Visible | Collapsed | Hiện khi true |
| `BoolToVisibilityInverseConverter` | Collapsed | Visible | Hiện khi false |
| `BoolInverseConverter` | false | true | Đảo logic bool |

## Lưu ý triển khai

### 1. **Thread Safety**
- Converter không có state → an toàn cho multi-threading
- Có thể dùng chung instance trong toàn ứng dụng

### 2. **Performance**
- Pattern matching (`value is bool b`) hiệu quả hơn casting truyền thống
- Không có allocations không cần thiết

### 3. **Error Handling**
- Graceful fallback: giá trị không hợp lệ → `Visibility.Visible` / `false`
- Không throw exceptions

### 4. **XAML Best Practices**
```xml
<!-- ✅ Tốt: Sử dụng StaticResource cho performance -->
Visibility="{Binding IsCompleted, Converter={StaticResource BoolToVisibilityInverse}}"

<!-- ❌ Tránh: Tạo instance mới mỗi lần -->
Visibility="{Binding IsCompleted, Converter={x:Static utils:BoolToVisibilityInverseConverter}}"
```

## Dependencies
- `System.Windows` (Core WPF)
- `System.Windows.Data` (IValueConverter interface)
- `System.Globalization` (CultureInfo parameter)