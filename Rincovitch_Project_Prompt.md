# Prompt: Tạo Autodesk Revit Add-in Plugin (Mẫu Rincovitch)

## 📋 Tổng Quan Project

Tạo một **Autodesk Revit External Application Add-in** sử dụng C# (.NET), WPF cho UI, và MVVM pattern. Plugin này:

- Đăng ký như một **IExternalApplication** để tạo custom Ribbon Tab/Panel khi Revit khởi động
- Chứa **IExternalCommand** để thực thi logic khi user click button
- Hỗ trợ **multi-version Revit** (2020 → 2026) thông qua conditional compilation
- Sử dụng **WPF Window** với **MVVM pattern** (CommunityToolkit.Mvvm)
- Hỗ trợ **animated GIF icon** trên Ribbon button
- Deploy dưới dạng `.bundle` vào `C:\ProgramData\Autodesk\ApplicationPlugins\`

---

## 🏗️ Cấu Trúc Thư Mục

```
ProjectName/
├── ProjectName.sln                          # Solution file
├── ProjectName/                             # Main project folder
│   ├── ProjectName.csproj                   # Project file (SDK-style, multi-target Revit versions)
│   ├── ProjectName.csproj.user              # User-specific project settings
│   ├── ProjectName.addin                    # Revit Add-in manifest XML
│   ├── ProjectNameApp.cs                    # IExternalApplication - Ribbon UI setup + GIF animator
│   ├── ProjectNameViewModel.cs              # ViewModel (MVVM) - business logic
│   ├── ProjectName_Revit.cs                 # IExternalCommand - entry point khi click button
│   ├── ProjectName_Window.xaml              # WPF Window UI definition
│   ├── ProjectName_Window.xaml.cs           # Code-behind cho WPF Window
│   ├── bin/                                 # Build output
│   └── obj/                                 # Build intermediate files
```

---

## 📦 NuGet Packages Cần Thiết

| Package | Version | Mục đích |
|---------|---------|----------|
| `CommunityToolkit.Mvvm` | `8.4.0` | MVVM pattern (ObservableObject, RelayCommand, source generators) |
| `Microsoft.Xaml.Behaviors.Wpf` | `1.1.135` | XAML Behaviors cho WPF |
| `Newtonsoft.Json` | `13.0.3` | JSON serialization/deserialization |
| `Nice3point.Revit.Api.RevitAPI` | `$(RevitVersion).*` | Revit API reference (auto-match version) |
| `Nice3point.Revit.Api.RevitAPIUI` | `$(RevitVersion).*` | Revit UI API reference |
| `Nice3point.Revit.Api.AdWindows` | `$(RevitVersion).*` | Autodesk Windows (Ribbon manipulation) |
| `Revit.Async` | `2.1.1` | Async operations trong Revit context |
| `System.Management` | `10.0.1` | System management utilities |

---

## 📝 Chi Tiết Từng File

### 1. Solution File (`ProjectName.sln`)

Solution cần khai báo nhiều **Build Configurations** cho từng version Revit:

```
Configurations:
- D2020|Any CPU    (Debug cho Revit 2020)
- D2021|Any CPU    (Debug cho Revit 2021)
- D2022|Any CPU    (Debug cho Revit 2022)
- D2023|Any CPU    (Debug cho Revit 2023)
- D2024|Any CPU    (Debug cho Revit 2024)
- D2025|Any CPU    (Debug cho Revit 2025)
- D2026|Any CPU    (Debug cho Revit 2026)
- R2024|Any CPU    (Release cho Revit 2024)
- R2025|Any CPU    (Release cho Revit 2025)
- Debug|Any CPU    (Debug mặc định)
- Release|Any CPU  (Release mặc định)
```

Convention: `D` = Debug, `R` = Release, theo sau là năm version Revit.

---

### 2. Project File (`ProjectName.csproj`) — CHI TIẾT QUAN TRỌNG

Đây là file cấu hình phức tạp nhất, sử dụng **SDK-style project** với conditional compilation.

#### 2.1. PropertyGroup chung

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Library</OutputType>              <!-- Build thành DLL, không phải EXE -->
    <XamlDebuggingInformation>True</XamlDebuggingInformation>
    <UseWPF>true</UseWPF>                          <!-- Bật WPF support -->
    <UseWindowsForms>true</UseWindowsForms>        <!-- Bật WinForms support (nếu cần) -->
    <LangVersion>latest</LangVersion>              <!-- C# version mới nhất -->
    <ImplicitUsings>true</ImplicitUsings>          <!-- Auto-import common namespaces -->
    <EnableDynamicLoading>true</EnableDynamicLoading> <!-- Hỗ trợ dynamic assembly loading -->
    <Configurations>Debug;Release;D2025;D2024;R2025;R2024;D2022;D2023;D2026;D2021;D2020</Configurations>
    <Platforms>AnyCPU</Platforms>
  </PropertyGroup>
```

#### 2.2. Conditional Compilation cho Multi-Version Revit

Sử dụng `<Choose>` / `<When>` để chọn `TargetFramework` và `DefineConstants` dựa trên Configuration:

```xml
  <Choose>
    <!-- Revit 2020: .NET Framework 4.7 -->
    <When Condition="$(Configuration.Contains('20'))">
      <PropertyGroup>
        <DefineConstants>R20</DefineConstants>
        <RevitVersion>2020</RevitVersion>
        <TargetFramework>net47</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2021: .NET Framework 4.8 -->
    <When Condition="$(Configuration.Contains('21'))">
      <PropertyGroup>
        <DefineConstants>R21</DefineConstants>
        <RevitVersion>2021</RevitVersion>
        <TargetFramework>net48</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2022: .NET Framework 4.8 -->
    <When Condition="$(Configuration.Contains('22'))">
      <PropertyGroup>
        <DefineConstants>R22</DefineConstants>
        <RevitVersion>2022</RevitVersion>
        <TargetFramework>net48</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2023: .NET Framework 4.8 -->
    <When Condition="$(Configuration.Contains('23'))">
      <PropertyGroup>
        <DefineConstants>R23</DefineConstants>
        <RevitVersion>2023</RevitVersion>
        <TargetFramework>net48</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2024: .NET Framework 4.8 -->
    <When Condition="$(Configuration.Contains('24'))">
      <PropertyGroup>
        <DefineConstants>R24</DefineConstants>
        <RevitVersion>2024</RevitVersion>
        <TargetFramework>net48</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2025: .NET 8.0 (breaking change từ Autodesk) -->
    <When Condition="$(Configuration.Contains('25'))">
      <PropertyGroup>
        <DefineConstants>R25</DefineConstants>
        <RevitVersion>2025</RevitVersion>
        <TargetFramework>net80-windows</TargetFramework>
      </PropertyGroup>
    </When>

    <!-- Revit 2026: .NET 8.0 -->
    <When Condition="$(Configuration.Contains('26'))">
      <PropertyGroup>
        <DefineConstants>R26</DefineConstants>
        <RevitVersion>2026</RevitVersion>
        <TargetFramework>net80-windows</TargetFramework>
      </PropertyGroup>
    </When>
  </Choose>
```

> [!IMPORTANT]
> **Revit 2020-2024** dùng `.NET Framework 4.7/4.8`, trong khi **Revit 2025+** chuyển sang `.NET 8.0`.
> Điều này ảnh hưởng đến API availability và NuGet compatibility.

#### 2.3. Debug vs Release PropertyGroup

```xml
  <!-- Debug configurations (tên bắt đầu bằng 'D') -->
  <PropertyGroup Condition="$(Configuration.Contains('D'))">
    <PlatformTarget>AnyCPU</PlatformTarget>
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>bin\Debug\$(RevitVersion)</OutputPath>
    <DefineConstants>DEBUG;TRACE;D$(RevitVersion)</DefineConstants>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
  </PropertyGroup>

  <!-- Release configurations (tên bắt đầu bằng 'R') -->
  <PropertyGroup Condition="$(Configuration.Contains('R'))">
    <PlatformTarget>AnyCPU</PlatformTarget>
    <OutputPath>bin\Release\$(RevitVersion)</OutputPath>
    <DefineConstants>TRACE;R$(RevitVersion)</DefineConstants>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
  </PropertyGroup>
```

#### 2.4. NuGet Package References

```xml
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
    <PackageReference Include="Microsoft.Xaml.Behaviors.Wpf" Version="1.1.135" />
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPI" Version="$(RevitVersion).*" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPIUI" Version="$(RevitVersion).*" />
    <PackageReference Include="Nice3point.Revit.Api.AdWindows" Version="$(RevitVersion).*" />
    <PackageReference Include="Revit.Async" Version="2.1.1" />
    <PackageReference Include="System.Management" Version="10.0.1" />
  </ItemGroup>
```

> [!TIP]
> `$(RevitVersion).*` cho phép NuGet tự chọn phiên bản package phù hợp với version Revit đang build.

#### 2.5. Debug Launch Settings

```xml
  <PropertyGroup>
    <StartAction>Program</StartAction>
    <StartProgram>C:\Program Files\Autodesk\Revit $(RevitVersion)\Revit.exe</StartProgram>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>
```

#### 2.6. Post-Build Copy Targets

```xml
  <!-- Copy output sau khi Build -->
  <Target Name="CopyBuildOutput" AfterTargets="Build">
    <!-- Xóa output cũ trong thư mục Installer bundle -->
    <RemoveDir Directories="$(MSBuildProjectDirectory)\..\ProjectNameInstaller\ProjectName.bundle\Contents\$(RevitVersion)" />
    <ItemGroup>
      <AllOutputFiles Include="$(TargetDir)**\*.*" />
      <AllOutputFiles Remove="$(TargetDir)runtimes\win-x86\**\*.*" /> <!-- Loại bỏ x86 -->
    </ItemGroup>
    <!-- Uncomment để auto-copy vào ApplicationPlugins -->
    <!--<Copy SourceFiles="@(AllOutputFiles)" 
          DestinationFolder="C:\ProgramData\Autodesk\ApplicationPlugins\ProjectName.bundle\Contents\$(RevitVersion)\" 
          SkipUnchangedFiles="false" />-->
  </Target>
```

---

### 3. Add-in Manifest (`ProjectName.addin`)

File XML khai báo plugin cho Revit. Đặt tại:
`C:\ProgramData\Autodesk\Revit\Addins\{RevitVersion}\ProjectName.addin`

```xml
<?xml version="1.0" encoding="utf-8" standalone="no"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>ProjectName</Name>
    <Assembly>ProjectName.dll</Assembly>
    <FullClassName>ProjectNameTools.ProjectNameApp</FullClassName>
    <AddInId>XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX</AddInId>  <!-- GUID duy nhất -->
    <Text>ProjectName</Text>
    <VisibilityMode>AlwaysVisible</VisibilityMode>
    <LanguageType>Unknown</LanguageType>
    <VendorId>YourCompany</VendorId>
    <VendorDescription>https://yourcompany.com/</VendorDescription>
  </AddIn>
</RevitAddIns>
```

> [!IMPORTANT]
> - `Type="Application"` → dùng cho `IExternalApplication` (khởi tạo Ribbon UI)
> - `Type="Command"` → dùng cho `IExternalCommand` (nhưng ở project này, command được gọi từ Application)
> - `<AddInId>` phải là **GUID duy nhất** — dùng `Guid.NewGuid()` để tạo

---

### 4. IExternalApplication (`ProjectNameApp.cs`) — CORE FILE

Đây là file chính, chịu trách nhiệm:

#### 4.1. Kiến trúc tổng quan

```
ProjectNameApp : IExternalApplication
├── OnStartup()           → Khởi tạo khi Revit mở
│   ├── AssemblyResolve   → Đăng ký resolver cho DLL dependencies
│   └── AddRibbonPanel()  → Tạo Ribbon UI
├── OnShutdown()          → Dọn dẹp khi Revit đóng
├── AddRibbonPanel()      → Tạo Tab, Panel, Button
├── create_pushdata()     → Helper tạo PushButtonData (không icon)
├── create_pushdata_Image() → Helper tạo PushButtonData (có icon PNG)
├── create_pushdata_pull()  → Helper tạo PushButtonData cho PulldownButton
├── add_items()           → Helper tạo PulldownButtonData
└── ResizeBitmap()        → Resize BitmapSource về kích thước mong muốn
```

#### 4.2. Assembly Resolver Pattern

```csharp
// Đăng ký resolver để load DLL từ thư mục plugin
AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;

private static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
{
    string assemblyName = new AssemblyName(args.Name).Name;
    string assemblyFullName = Path.Combine(pathDll, assemblyName + ".dll");

    if (File.Exists(assemblyFullName))
    {
        try
        {
            return Assembly.LoadFrom(assemblyFullName);
        }
        catch
        {
            // Fallback: đọc bytes rồi load
            byte[] assemblyBytes = File.ReadAllBytes(assemblyFullName);
            return Assembly.Load(assemblyBytes);
        }
    }
    return null;
}
```

> [!NOTE]
> Assembly resolver cần thiết vì Revit không tự biết tìm DLL dependencies ở đâu. Resolver chỉ cho Revit biết đường dẫn đến thư mục chứa plugin DLLs.

#### 4.3. Ribbon UI Setup

```csharp
public void AddRibbonPanel(UIControlledApplication application)
{
    // 1. Tạo custom Tab
    application.CreateRibbonTab(tabName);

    // 2. Tạo Panels trong Tab
    RibbonPanel ribbonTool = application.CreateRibbonPanel(tabName, "Tools");
    RibbonPanel ribbonGeneral = application.CreateRibbonPanel(tabName, "General");

    // 3. Tạo PushButton với animated GIF icon
    PushButton pushButton = ribbonTool.AddItem(
        create_pushdata_Image(new List<string>() {
            "ProjectName.dll",           // Tên DLL chứa command
            "Button Display Name",       // Tên hiển thị trên UI
            "Namespace.ClassName",       // FullClassName của IExternalCommand
            "IconFileName.png",          // Tên file icon (PNG)
            "Tooltip description text"   // Tooltip
        })
    ) as PushButton;

    // 4. (Optional) Animated GIF icon
    string gifPath = $@"{pathImage}\IconFileName.gif";
    if (File.Exists(gifPath))
        _animator = new PushButtonGifAnimatorOptimized(pushButton, gifPath);

    // 5. (Optional) Copy panel sang Modify tab
    var tab = ComponentManager.Ribbon.FindTab("Modify");
    if (tab != null)
    {
        var adwPanel = new Autodesk.Windows.RibbonPanel();
        adwPanel.CopyFrom(GetRibbonPanel(ribbonTool));
        tab.Panels.Add(adwPanel);
    }
}
```

#### 4.4. GIF Animation System (Tính năng nâng cao)

Project có một hệ thống decode và animate GIF phức tạp gồm 2 class:

**`PushButtonGifDecoder`** (static class):
- Decode GIF file trên **STA thread riêng** (vì WPF imaging yêu cầu STA)
- Xử lý đúng GIF compositing: frame position, disposal methods (0/1/2/3)
- Scale frames về kích thước icon (32x32 mặc định)
- Freeze tất cả BitmapSource để thread-safe

**`PushButtonGifAnimatorOptimized`** (IDisposable):
- Sử dụng `System.Threading.Timer` để schedule frame updates
- Marshal UI updates về UI thread qua `Dispatcher.BeginInvoke`
- Frame delay lấy từ GIF metadata (`/grctlext/Delay`)
- Hỗ trợ `Pause()`, `Resume()`, `Dispose()`
- Guard reentrancy bằng `Interlocked.Exchange`

```csharp
// Sử dụng:
var animator = new PushButtonGifAnimatorOptimized(pushButton, gifPath, targetSize: 32);

// Khi shutdown:
animator.Dispose();
```

#### 4.5. Đường dẫn quan trọng

```csharp
static string pathCompany = @"C:\ProgramData\Autodesk\ApplicationPlugins\ProjectName.bundle";
static string pathImage = Path.Combine(pathCompany, "Contents", "Resources");
// pathDll = pathCompany\Contents\{RevitVersion}  (set trong get_pathdll_version)
```

---

### 5. IExternalCommand (`ProjectName_Revit.cs`)

Entry point khi user click button. Pattern chuẩn:

```csharp
[Transaction(TransactionMode.Manual)]
public class ProjectName_Revit : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            UIApplication uiapp = commandData.Application;

            // Lấy Revit main window handle để set Owner cho WPF window
            var hwndSource = HwndSource.FromHwnd(uiapp.MainWindowHandle);
            Window? revit = hwndSource.RootVisual as Window;

            // Initialize RevitTask cho async operations
            RevitTask.Initialize(uiapp);

            // Tạo và hiển thị WPF window
            ProjectName_Window window = new ProjectName_Window();
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.Owner = revit;   // Đặt owner = Revit window
            window.Show();          // Show() không blocking, ShowDialog() sẽ blocking

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}\n\n{ex.StackTrace}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return Result.Failed;
        }
    }
}
```

> [!TIP]
> - `RevitTask.Initialize(uiapp)` phải được gọi **trước khi sử dụng** `RevitTask.RunAsync()` trong ViewModel
> - `window.Owner = revit` giúp WPF window luôn nằm **trên** Revit window

---

### 6. ViewModel (`ProjectNameViewModel.cs`)

Sử dụng **CommunityToolkit.Mvvm** với **source generators**:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Async;

namespace ProjectName
{
    public partial class ProjectNameViewModel : ObservableObject
    {
        public ProjectNameViewModel()
        {
            // Initialize properties
        }

        // Source generator tự tạo property InputText với INotifyPropertyChanged
        [ObservableProperty]
        private string _inputText = string.Empty;

        // Source generator tự tạo ICommand CreateColumnCommand
        [RelayCommand]
        private async Task CreateColumn()
        {
            try
            {
                // RevitTask.RunAsync cho phép access Revit API từ non-Revit thread
                await RevitTask.RunAsync((uiapp) =>
                {
                    Document doc = uiapp.ActiveUIDocument.Document;
                    using (var transaction = new Transaction(doc, "Transaction Name"))
                    {
                        transaction.Start();
                        
                        // === REVIT API OPERATIONS Ở ĐÂY ===
                        // Ví dụ: tạo column
                        FamilySymbol columnType = new FilteredElementCollector(doc)
                            .OfClass(typeof(FamilySymbol))
                            .OfCategory(BuiltInCategory.OST_StructuralColumns)
                            .FirstOrDefault() as FamilySymbol;

                        Level level = new FilteredElementCollector(doc)
                            .OfClass(typeof(Level))
                            .FirstOrDefault() as Level;

                        var point = uiapp.ActiveUIDocument.Selection
                            .PickPoint("Select a point");

                        doc.Create.NewFamilyInstance(point, columnType, level,
                            StructuralType.Column);

                        transaction.Commit();
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
```

> [!IMPORTANT]
> **CommunityToolkit.Mvvm Source Generators:**
> - `[ObservableProperty]` trên field `_inputText` → tự sinh property `InputText` với `OnPropertyChanged`
> - `[RelayCommand]` trên method `CreateColumn()` → tự sinh `ICommand CreateColumnCommand`
> - Class **phải** là `partial` để source generator hoạt động

---

### 7. WPF Window XAML (`ProjectName_Window.xaml`)

```xml
<Window
  x:Class="ProjectName.ProjectName_Window"
  xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
  xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
  xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
  xmlns:local="clr-namespace:ProjectName"
  xmlns:i="http://schemas.microsoft.com/xaml/behaviors"
  mc:Ignorable="d"
  Title="Window Title"
  Height="200"
  Width="300"
  Name="window">

  <Canvas x:Name="canvasRoot" Background="White">
    <Grid>
      <!-- Binding tới Command từ ViewModel -->
      <Button
        Command="{Binding ElementName=window, Path=DataContext.CreateColumnCommand}"
        Content="Create Column"
        HorizontalAlignment="Center"
        VerticalAlignment="Center"
        Padding="10,5" />
    </Grid>
  </Canvas>
</Window>
```

> [!NOTE]
> Binding sử dụng `ElementName=window` để reference tới Window's DataContext,
> đảm bảo command binding hoạt động đúng trong mọi visual tree context.

---

### 8. WPF Code-Behind (`ProjectName_Window.xaml.cs`)

```csharp
namespace ProjectName
{
    public partial class ProjectName_Window : Window
    {
        public ProjectNameViewModel VM { get; set; }

        public ProjectName_Window()
        {
            InitializeComponent();
            this.DataContext = VM = new ProjectNameViewModel();
        }
    }
}
```

---

## 🚀 Hướng Dẫn Tạo Project Từ Đầu (Step-by-Step)

### Bước 1: Tạo Solution và Project

1. Mở Visual Studio → **Create New Project**
2. Chọn template: **WPF Class Library** (hoặc Class Library rồi bật WPF sau)
3. Đặt tên project và solution
4. Framework: chọn `.NET 8.0` (sẽ config multi-target sau)

### Bước 2: Cấu hình `.csproj`

1. Mở file `.csproj` và thay nội dung bằng template SDK-style ở mục 2 trên
2. Đảm bảo `OutputType = Library`
3. Thêm `<UseWPF>true</UseWPF>`
4. Thêm `<Choose>` blocks cho từng version Revit cần hỗ trợ
5. Thêm Debug/Release PropertyGroups
6. Thêm NuGet PackageReferences

### Bước 3: Thêm Build Configurations vào Solution

1. Mở **Build → Configuration Manager**
2. Tạo các configurations: `D2024`, `D2025`, `D2026`, `R2024`, `R2025`, v.v.
3. Map mỗi configuration cho project

### Bước 4: Tạo `.addin` manifest

1. Tạo file `ProjectName.addin` như template ở mục 3
2. Generate **GUID mới** cho `<AddInId>`
3. Đảm bảo `<FullClassName>` đúng namespace và class name

### Bước 5: Implement IExternalApplication

1. Tạo `ProjectNameApp.cs`
2. Implement `IExternalApplication` với `OnStartup()` và `OnShutdown()`
3. Thêm `[Transaction]`, `[Regeneration]`, `[Journaling]` attributes
4. Implement `AddRibbonPanel()` để tạo Ribbon UI
5. Implement `AssemblyResolve` handler
6. (Optional) Thêm GIF animation system

### Bước 6: Implement IExternalCommand

1. Tạo `ProjectName_Revit.cs`
2. Implement `IExternalCommand` với `Execute()` method
3. Khởi tạo `RevitTask` và mở WPF window

### Bước 7: Tạo ViewModel

1. Tạo `ProjectNameViewModel.cs`
2. Kế thừa `ObservableObject` từ CommunityToolkit.Mvvm
3. Đánh dấu class là `partial`
4. Dùng `[ObservableProperty]` cho data properties
5. Dùng `[RelayCommand]` cho command methods
6. Wrap Revit API calls trong `RevitTask.RunAsync()`

### Bước 8: Tạo WPF UI

1. Tạo `ProjectName_Window.xaml` và `.xaml.cs`
2. Set `DataContext = new ProjectNameViewModel()`
3. Bind UI elements tới ViewModel properties và commands

### Bước 9: Deploy

1. Build project với configuration phù hợp (vd: `D2026`)
2. Copy output DLLs vào:
   ```
   C:\ProgramData\Autodesk\ApplicationPlugins\ProjectName.bundle\Contents\{RevitVersion}\
   ```
3. Copy `.addin` file vào:
   ```
   C:\ProgramData\Autodesk\Revit\Addins\{RevitVersion}\
   ```
4. Copy resources (icons, GIFs) vào:
   ```
   C:\ProgramData\Autodesk\ApplicationPlugins\ProjectName.bundle\Contents\Resources\
   ```
5. Mở Revit → Plugin sẽ tự load

---

## 🔑 Key Design Patterns & Best Practices

### 1. Multi-Version Support
- Sử dụng `<Choose>/<When>` trong csproj thay vì multi-targeting
- `DefineConstants` (R20, R21, R22, ...) cho phép `#if R25` trong code
- NuGet packages dùng `$(RevitVersion).*` để tự match version

### 2. MVVM Pattern
- **Model**: Revit document objects
- **ViewModel**: `ObservableObject` + `[RelayCommand]` + `RevitTask.RunAsync`
- **View**: WPF XAML với data binding
- Separation of concerns: UI logic tách biệt khỏi Revit API calls

### 3. Async Revit Operations
- Revit API chỉ chạy được trên **Revit main thread**
- `RevitTask.RunAsync()` giải quyết vấn đề này bằng cách queue work lên Revit thread
- Cho phép UI remain responsive trong khi chờ Revit operations

### 4. Assembly Resolution
- Custom `AssemblyResolve` handler để load DLLs từ plugin directory
- Fallback: `LoadFrom` → `Load(bytes)` → return null
- Đảm bảo tất cả NuGet dependencies được resolve đúng

### 5. Ribbon Panel Duplication
- Dùng reflection (`m_RibbonPanel` field) để lấy internal `Autodesk.Windows.RibbonPanel`
- `CopyFrom()` để clone panel sang Modify tab
- Giúp button hiển thị ở cả custom tab lẫn Modify tab

---

## ⚠️ Lưu Ý Quan Trọng

1. **GUID phải duy nhất**: Mỗi add-in cần GUID riêng trong `.addin` file
2. **Namespace consistency**: `FullClassName` trong `.addin` phải khớp chính xác với code
3. **.NET version**: Revit 2025+ dùng .NET 8.0, các version trước dùng .NET Framework 4.8
4. **x64 only**: Revit chỉ chạy trên x64, đảm bảo output là x64 hoặc AnyCPU
5. **STA Threading**: WPF imaging (GIF decode) yêu cầu STA thread
6. **RevitTask.Initialize()** phải gọi trước khi dùng `RunAsync`
7. **Transaction**: Mọi thay đổi Revit model phải nằm trong `Transaction`
