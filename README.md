<p align="center">
  <img src="docs/sonicbar-logo.png" width="128" alt="Logo SonicBar">
</p>

<h1 align="center">SonicBar</h1>

<p align="center">
  Biến taskbar Windows thành thanh nhạc: tiến trình bài hát, visualizer và lời karaoke ngay dưới các icon.
</p>

<p align="center">
  <a href="https://github.com/nguyenvanbinhk62/SonicBar/tree/main/release"><b>⬇ Tải SonicBar</b></a>
  · Windows 10 (2004 trở lên) / Windows 11, 64-bit
  · <a href="#english">English</a>
</p>

---

## Cài đặt

1. Vào [Releases](https://github.com/nguyenvanbinhk62/SonicBar/tree/main/release), tải **`SonicBar.exe`** (chỉ khoảng 50 KB).
2. Chạy file đó. Lần đầu, SonicBar tự tải bản mới nhất từ GitHub (~80 MB), **kiểm tra mã SHA-256**,
   cài vào `%LOCALAPPDATA%\SonicBar\app` rồi mở app.
3. Từ lần sau, mở `SonicBar.exe` là chạy ngay. Khi GitHub có bản mới hơn, nó tự cập nhật trước khi mở.

- Không cần quyền admin, không cần cài .NET: launcher dùng .NET Framework 4.8 có sẵn trong Windows,
  còn app đã gói sẵn .NET 10.
- Không có mạng thì launcher vẫn mở bản đã cài trên máy.
- App chưa có chữ ký số, nên lần đầu Windows SmartScreen có thể cảnh báo: bấm **More info → Run anyway**.
- Cài đặt, lời bài hát đã tải và nhật ký nằm ở `%LOCALAPPDATA%\SonicBar`. Muốn gỡ: thoát app
  (`SonicBar.exe --exit`) rồi xóa thư mục đó.

## Tính năng

<p align="center">
  <img src="docs/outfits.jpg" width="720" alt="Thanh taskbar với kiểu Cực quang, cái mặt và các icon Windows">
</p>

- **Thanh tiến trình trải hết taskbar**, nằm dưới các icon, lấy màu từ ảnh bìa bài hát. 14 kiểu: Cực quang,
  Lưới màu, Sợi tơ, Ánh kim, Ánh đèn mờ, Mực loang, Dải màu ảnh bìa, Điện ảnh, Ống neon, Chất lỏng, Phổ âm,
  Dạng sóng, Ô LED, Cổ điển. Chạy theo 4 hướng, hoặc chỉ chạy ở khoảng trống giữa các icon.
- **Visualizer** (6 kiểu) và **dải LED RGB** (10 hiệu ứng) nhảy theo âm thanh thật đang phát ra loa
  (WASAPI loopback, xử lý ngay trong máy, không gửi đi đâu).
- **Skin tự làm** bằng một file `.hlsl` nhỏ (pixel shader), kèm được hình động Lottie, SVG hoặc ảnh. Có sẵn
  4 skin mẫu. Xem [hướng dẫn làm skin](docs/skins.md): trong đó có sẵn câu lệnh để nhờ AI viết giúp.
- **Lời bài hát đồng bộ** từ [LRCLIB](https://lrclib.net), tô màu karaoke từng chữ, 8 hiệu ứng đổi dòng,
  8 kiểu hiện lời trên taskbar (tin nhắn, karaoke 9X, đĩa than, biển neon, bảng LED…). Lời đã tải được
  lưu thành `.lrc` để lần sau khỏi cần mạng.
- **Trình phát mini** cạnh khay hệ thống: ảnh bìa và nút ⏮ ⏯ ⏭ với 7 kiểu nút.
- **Bắt mọi app phát nhạc** qua Windows Media Session: Spotify, YouTube trong trình duyệt, Media Player,
  Apple Music… VLC thì bật **Đọc VLC** trong Cài đặt → Chung.
- **Taskbar ở đâu cũng chạy** (dưới, trên, trái, phải) và hỗ trợ nhiều màn hình.
- **Trung tâm điều khiển** (Win + A): thông báo, âm lượng, thiết bị phát, Wi-Fi, Bluetooth.
- **Một cái mặt sống trên taskbar**: hát theo nhạc, ngủ gật về đêm, canh giờ Pomodoro.
- **Tổng kết năm âm nhạc**: top bài hát, nghệ sĩ ruột, giờ nghe nhiều nhất, gói thành một tấm ảnh.
- **Giao diện tiếng Việt và tiếng Anh**, 10 phông chữ miễn phí đủ dấu tiếng Việt.

<p align="center">
  <img src="docs/karaoke.jpg" width="49%" alt="Lời bài hát karaoke chạy trên taskbar">
  <img src="docs/control-center.jpg" width="49%" alt="Trung tâm điều khiển: thông báo, cài đặt nhanh, âm lượng, đầu ra âm thanh">
</p>

### Kết nối mạng

SonicBar chỉ kết nối tới:

| Địa chỉ | Để làm gì |
| --- | --- |
| `github.com/nguyenvanbinhk62/SonicBar` | Kiểm tra và tải bản mới |
| `lrclib.net`, `music.163.com` | Tìm lời bài hát |
| `itunes.apple.com` | Thông tin bài hát (album, năm, thể loại) |
| `127.0.0.1` | Đọc VLC trên chính máy bạn (chỉ khi bật **Đọc VLC**) |

Không quảng cáo, không thu thập dữ liệu, không có mã định danh thiết bị.

### Dòng lệnh

```powershell
SonicBar.exe --demo       # bài hát mẫu có sẵn lời, không cần trình phát nào
SonicBar.exe --settings   # mở cài đặt (cả khi app đang chạy)
SonicBar.exe --welcome    # mở lại phần hướng dẫn lần đầu
SonicBar.exe --recap      # hiện ngay banner tổng kết năm
SonicBar.exe --exit       # thoát, trả taskbar về như cũ
```

### Hạn chế đã biết

- **Làm trong suốt taskbar Windows 11 gốc** cần module `SonicBar.TaskbarTap.dll` viết bằng C++. Nếu build
  trên máy không có MSVC (Visual Studio Build Tools), module này bị bỏ qua và thanh sẽ phủ mờ lên trên
  taskbar thay vì nằm xuyên bên dưới. Taskbar kiểu Windows 10 / ExplorerPatcher không bị ảnh hưởng.

## Build từ mã nguồn

Cần: Windows 10/11 x64. Có thêm Visual Studio Build Tools (workload *Desktop development with C++*) thì
module taskbar Windows 11 cũng được build.

```powershell
# 1. Cài .NET 10 SDK bản portable vào .tools\dotnet (không cần admin, ~775 MB, không đưa lên Git)
Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile $env:TEMP\dotnet-install.ps1
& $env:TEMP\dotnet-install.ps1 -Channel 10.0 -InstallDir .tools\dotnet -NoPath

# 2. Build
.\build-exe.ps1
```

Kết quả nằm trong `build\`:

| File | Dùng để |
| --- | --- |
| `build\SonicBar\SonicBar.exe` | Launcher phát cho người dùng |
| `release\SonicBar-<phiên bản>-win-x64.zip` | Gói app đầy đủ (nằm ngay trong repo, không phải `build\`) |
| `release\SonicBar-<phiên bản>-win-x64.zip.sha256` | Mã kiểm tra của gói |

### Phát hành bản mới

1. Đổi `<Version>` trong [src/SonicBar/SonicBar.csproj](src/SonicBar/SonicBar.csproj), rồi chạy `.\build-exe.ps1`.
   Script tự xóa gói cũ trong `release\` và tạo gói mới.
2. Commit và push thư mục `release\` (cả file `.zip` và `.sha256`) lên nhánh `main` bằng GitHub Desktop hoặc git.
   Launcher đọc thư mục `release` trên nhánh `main`, lấy gói có phiên bản cao nhất theo tên
   `SonicBar-x.y.z-win-x64.zip` và chỉ cài khi mã SHA-256 khớp với file `.sha256` đi kèm.
3. Gói zip phải nhỏ hơn 100 MB (giới hạn mỗi file của GitHub). Không upload qua trình duyệt vì web chỉ nhận file đến 25 MB.

### Cấu trúc mã nguồn

```
src/SonicBar/              App chính (C#, WPF, .NET 10)
src/SonicBar.Launcher/     Launcher tải và cập nhật từ GitHub (.NET Framework 4.8)
src/SonicBar.TaskbarTap/   Module C++ làm trong suốt taskbar Windows 11
skins/                     4 skin mẫu (.hlsl), được gói vào app
docs/                      Hướng dẫn làm skin, cách lấy nhật ký, ảnh minh họa
build-exe.ps1              Script build
```

## Bản quyền

SonicBar phát triển từ dự án mã nguồn mở **MusicBar** của tác giả Truc, phát hành theo giấy phép MIT.
Giấy phép và dòng ghi công gốc được giữ nguyên trong [LICENSE](LICENSE). Phông chữ và thư viện bên thứ
ba (SkiaSharp, Svg.Skia, Vortice…) giữ giấy phép riêng của chúng, kèm theo trong `src/SonicBar/Assets/*/licenses`.

---

<a id="english"></a>

## English

**SonicBar** turns the Windows taskbar into a music bar: a song progress bar under the icons, visualizers,
an RGB LED strip, synced karaoke lyrics and a mini player next to the tray. It works with any app that
reports to Windows Media Session (Spotify, browsers, Media Player…) and with VLC.

**Install:** download `SonicBar.exe` (~50 KB) from [Releases](https://github.com/nguyenvanbinhk62/SonicBar/tree/main/release)
and run it. On first run it downloads the latest release from GitHub, verifies its SHA-256, installs it to
`%LOCALAPPDATA%\SonicBar\app` and starts it; later runs update it when a newer release is out.
Windows 10 2004+ or Windows 11, 64-bit. No admin rights, no .NET install needed.

**Network:** SonicBar only talks to this GitHub repository (updates), LRCLIB / NetEase (lyrics),
iTunes (track info) and VLC on `127.0.0.1`. No ads, no tracking.

**Build:** see *Build từ mã nguồn* above: install the .NET 10 SDK into `.tools\dotnet`, then run `.\build-exe.ps1`.

**License:** MIT. SonicBar is based on the open-source MusicBar by Truc; the original copyright notice is kept in [LICENSE](LICENSE).
