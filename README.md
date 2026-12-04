# MacNest VM

MacNest VM chạy máy ảo macOS trên Windows x64. Ứng dụng có giao diện Liquid Glass, đồ họa Reims vGPU và chia sẻ tệp qua MacVM Tools.

[Tải bộ cài và gói mã nguồn trên GitHub Releases](https://github.com/WildAsian/MacNest-VM/releases)

Bản chính thức MacNest VM 1.1.5 dành cho cấu hình đã chạy thử Tahoe, gồm AMD Ryzen 9 6900HS với Radeon RX 6700S và Radeon tích hợp. Intel, AMD đời cũ và GPU NVIDIA/Intel chưa được kiểm thử trên máy thật.

**Author: WildAsian**

### Giao diện và QEMU

- Góc trên có nút **VI / EN** và menu màu **Tự động / Sáng / Tối**. Tự động theo màu ứng dụng của Windows.
- Trong menu màu, **Hiệu ứng Liquid Glass** bật kính trong cho các lớp giao diện MacNest VM. Viền kính lấy mẫu nền trong ứng dụng, còn chữ và biểu tượng thao tác giữ độ tương phản. Tùy chọn được lưu riêng với chế độ màu.
- Trong **Cài đặt → Đường dẫn QEMU**, MacNest VM dùng QEMU đã cài sẵn nếu có. **Mở thư mục** hiện tệp đang dùng trong Explorer. **Chọn QEMU** chọn thư mục có `qemu-system-x86_64.exe` và `qemu-img.exe`. Muốn dùng Reims vGPU và Metal, đường dẫn phải trỏ tới bản QEMU hỗ trợ Reims.
- Đường dẫn mặc định là `%USERPROFILE%\.local\share\reims-ctl\qemu\current\bin\qemu-system-x86_64.exe`.


---

## Installation and progress monitoring
- **4 macOS Install Sources in `3. Create VM & macOS` (plus Advanced Tuning):**
  1. **Online Recovery (~1 GB)** — default Apple Recovery download.
  2. **Full Offline Installer (13–20 GB)** — resumable download on Windows, cached in `~\.local\share\reims-ctl\installers\` so you can reuse or copy it across PCs.
  3. **Local Installer File (`.dmg` zlib / `.img` / `.iso`)** — browse to a pre-downloaded macOS installer and skip downloading.
  4. **Pre-installed macOS Disk (`.qcow2` / `.img`)** — import an existing macOS disk (`copy` or `in-place`) and boot straight to Desktop in under a minute.
- **Live ProgressBar & Install Monitor:**
  - Parses real-time `%` progress from `reims-ctl` during macOS download, DMG conversion, and disk copy.
  - While macOS Recovery is installing inside QEMU, monitors live `disk.qcow2` growth (+MB/s), CPU%, I/O throughput, and logs a 60-second heartbeat so you always know it is progressing and not frozen.
- **Auto Network Re-enable on Eject:** VMs installed offline (`--network false`) automatically re-enable networking and upgrade to NVMe once you click **Eject Installer**.

---

## English Overview

### What you get
- **All-in-one offline installer (`MacNest-VM-1.1.5-Setup.exe`):** Includes the pre-patched QEMU + Reims-vGPU engine (no MSYS2, Rust, or manual building required) with a `VN | EN` language toggle.
- **Real GPU Acceleration (Metal via Vulkan):** Supports Metal-accelerated graphics apps such as **Photoshop, Blender, Cinema 4D (C4D)**, etc., plus crisp **HiDPI Retina** display scaling.
- **Flexible macOS Sources:** Download Online Recovery, download resumable Full Offline installers, browse for a local `.dmg`/`.img` installer, or import a pre-installed `.qcow2` disk.
- **Two-way Integration (`MacVM Tools`):** Copy/paste text, images, and files between Windows and macOS (`Ctrl+C` ↔ `Cmd+V`), plus automatic folder sync (`C:\MacVM-Share` ↔ `~/MacVM-Share`) and WebDAV.
- **Hardware Auto-Detection:** Automatically detects CPU, RAM, GPU, and display resolution on first launch for optimal settings.
- *(Note: Multi-monitor is disabled in MacNest VM 1.1.5; single-display mode is enforced for stability.)*

### Requirements & Performance
- **GPU:** Vulkan-capable GPU (AMD / NVIDIA / Intel) with up-to-date drivers.
- **CPU & RAM:** Windows Hypervisor Platform (**WHPX**) enabled (the installer can enable it automatically).
- **Storage:** SSD / NVMe recommended (remember to click **Eject Installer** after macOS setup completes to unlock full NVMe speed).
- **Internet:** Required only if downloading macOS from Apple's servers (can be skipped by using a local offline installer or pre-installed disk).

### Support / Issues
- If you encounter any errors, please open an **Issue** and attach/copy the log output.

---

## Giới thiệu Tiếng Việt

### Tính năng chính
- **Bộ cài 1 file duy nhất (`MacNest-VM-1.1.5-Setup.exe`):** Đóng gói sẵn toàn bộ Engine đã vá (offline, không cần MSYS2/Rust hay tự build), có nút chuyển ngôn ngữ **`VN | EN`** khi cài.
- **4 nguồn cài macOS linh hoạt:** Tải Online Recovery (~1 GB), tải **Full Offline Installer có Resume (13–20 GB)**, **chọn đường dẫn file bộ cài có sẵn (`.dmg`/`.img`)**, hoặc **nhập thẳng ổ cứng `.qcow2` đã cài sẵn** để vào Desktop trong 1 phút.
- **Thanh ProgressBar & Theo dõi cài đặt trực tiếp (Live Monitor):** Hiện đúng `%` lúc tải / chuyển đổi DMG / copy ổ; khi đang cài trong macOS Recovery thì tự đo dung lượng `disk.qcow2` tăng thực tế (+MB/s), CPU%, tốc độ I/O và ghi nhịp tim vào log mỗi phút để chắc chắn không bị treo.
- **Tăng tốc đồ họa thật (Metal qua Vulkan):** Chạy mượt giao diện macOS, hỗ trợ **HiDPI Retina (1:1)** và các phần mềm đồ họa nặng cần Metal như **Photoshop, Blender, Cinema 4D (C4D)**...
- **Trao đổi dữ liệu 2 chiều (`MacVM Tools`):** Copy/paste chữ, ảnh, file qua lại giữa Windows và macOS (`Ctrl+C ↔ Cmd+V`), tự đồng bộ thư mục `C:\MacVM-Share ↔ ~/MacVM-Share` và hỗ trợ WebDAV.
- *(Lưu ý: Bản 1.1.5 cố định chạy 1 màn hình để đảm bảo ổn định nhất.)*

### Hướng dẫn nhanh
1. Tải `MacNest-VM-1.1.5-Setup.exe` từ [GitHub Releases](https://github.com/WildAsian/MacNest-VM/releases/tag/v1.1.5).
2. Chạy **`MacNest-VM-1.1.5-Setup.exe`** → bấm **Cài đặt ngay** (khởi động lại Windows 1 lần nếu mới bật WHPX).
3. Mở **MacNest VM** → bấm **3. Tạo VM & Tải macOS** (chọn tải mới hoặc chọn file macOS có sẵn) → **Khởi động macOS**.
4. Sau khi cài xong, vào tab **Tinh chỉnh Nâng cao** bấm **Tháo đĩa cài (Eject)** để mở tốc độ NVMe (và tự bật lại mạng nếu cài offline).
5. Trong macOS, mở đĩa `MACVM_SETUP` ngoài Desktop → bấm đúp `Install MacVM Tools.terminal` (1 lần duy nhất).

---

## Repository Structure & Build from Source

```text
├── src/           # C# WinForms app (MacVMStudio, HostInfo, ClipBridge, MacVMDrop) + Tools ISO builder
├── installer/     # Bilingual VN/EN self-extracting Windows GUI installer (SetupWizard.cs + app.ico)
├── guest/         # macOS guest agent scripts (two-way clipboard & C:\MacVM-Share sync)
├── scripts/       # PowerShell engine helper & uninstaller scripts
├── patches/       # Unified diffs applied to upstream metal2vulkan, reims-vgpu, and QEMU
├── docs/          # Quickstart text & engine build manifest
└── build.ps1      # One-command build using built-in Windows .NET Framework 4.x csc.exe
```

### Build the Windows GUI & Installer (no Visual Studio needed)
```powershell
git clone https://github.com/WildAsian/MacNest-VM.git
cd MacNest-VM
.\build.ps1
```
Compiled executables (`MacVMStudio.exe`, `MacVMDrop.exe`, `SetupStub.exe`) are output to `dist/`.  
Pre-compiled binaries and the offline patched QEMU + Reims-vGPU engine are distributed in [**Releases**](https://github.com/WildAsian/MacNest-VM/releases) (excluded from Git to keep the repository lightweight).

### Bản dựng Glass cho Windows x64

```powershell
.\build.ps1 -ReleaseArchive C:\Downloads\MacVMStudio-by-HauTranVN-v2.3-Full.zip
```

Tham số `-ReleaseArchive` dùng ZIP v2.3 làm đầu vào dựng engine. Dùng Python 3.11 trở lên để đóng gói. Script kiểm tra SHA-256 của ZIP và bộ cài v2.3, sau đó tạo `dist\MacVMStudio-Glass-Setup.exe` với giao diện mới, engine Reims/QEMU và MacVM Tools. Khi nâng cấp, trình cài đặt giữ lại `macvm-studio.cfg` hiện có.

| Nhu cầu | Tùy chọn |
| --- | --- |
| Cài macOS dành cho Intel | Tải Recovery hoặc bộ cài offline cho Big Sur 11, Monterey 12, Ventura 13, Sonoma 14, Sequoia 15 hoặc Tahoe 26, tùy bản Apple còn cung cấp. |
| Chọn GPU trên Windows | Danh sách lấy từ `reims-ctl gpus`. Có thể chọn GPU rời hoặc tích hợp nếu Reims liệt kê thiết bị. Dùng **Doctor** để kiểm tra WHPX và Vulkan. |
| Dùng VM khi Vulkan gặp lỗi | Chọn **VMware SVGA · hiển thị cơ bản** trong hộp thoại tạo VM. Với VM đã có, tắt VM rồi chọn chế độ trong **Tinh chỉnh nâng cao** và bấm **Áp dụng**. Đồ họa 3D qua Metal cần chế độ **Reims vGPU** và bộ driver tương thích. |
| Độ phân giải và tỉ lệ khung hình | Trong **Tinh chỉnh nâng cao**, chọn kích thước có sẵn hoặc nhập rộng × cao, ví dụ `3440x1440` hoặc `1440x2560`. Reims dùng kích thước này cho cửa sổ và giữ tỉ lệ khi thu nhỏ để vừa màn hình. Các chế độ hiển thị bên trong macOS phụ thuộc driver đồ họa của máy ảo. |
| Cài từ ảnh hoặc ổ đĩa sẵn có | Dùng ảnh bộ cài Intel hoặc ổ đĩa đã cài macOS Intel. Khả năng boot còn tùy EFI, bộ điều khiển ổ đĩa và phiên bản macOS. |

Hiệu năng và khả năng chạy ứng dụng phụ thuộc CPU, driver Vulkan, phiên bản macOS và API ứng dụng dùng. Apple phát hành Tahoe 26 là phiên bản macOS cuối dành cho Intel, còn macOS 27 yêu cầu Apple silicon. [Ghi chú phát hành Tahoe của Apple](https://developer.apple.com/documentation/macos-release-notes/macos-26_4-release-notes) · [Thiết bị tương thích macOS 27](https://support.apple.com/en-us/127255)

Kiểm thử phần cứng của bản Glass hiện giới hạn ở máy Windows dùng AMD Ryzen 9 6900HS, Radeon RX 6700S và Radeon tích hợp. CPU Intel, CPU AMD đời cũ và GPU NVIDIA hoặc Intel chưa được kiểm thử trên máy thật. Bài kiểm thử GPU trong `tests/compatibility.ps1` dùng dữ liệu giả lập cho NVIDIA và Intel.

Trong **Tinh chỉnh nâng cao**, bật tùy chọn bắt bàn phím và chuột Reims nếu muốn chuyển phím tắt vào macOS. Tùy chọn có hiệu lực ở lần khởi động VM tiếp theo. Trong cửa sổ Reims, bấm vào màn hình VM để bắt bàn phím và chuột, rồi dùng **Ctrl+Alt+Win** để nhả.

Trên Windows, Reims dùng thiết bị phát và thu mặc định qua DirectSound. macOS nhận các thiết bị ảo cho đồ họa, bàn phím, chuột, mạng Ethernet, ổ đĩa và âm thanh. Bản engine Windows hiện dùng một màn hình và chưa chuyển tiếp trực tiếp USB vật lý, webcam hoặc bộ điều khiển Bluetooth vào macOS. Khả năng tương thích của thiết bị host như tai nghe USB hoặc Bluetooth phụ thuộc vào việc Windows nhận thiết bị đó làm đầu vào hoặc đầu ra mặc định.

---

## Credits & Acknowledgements

This project builds upon and bundles work from the following open-source projects and authors:
- **[reims-vgpu](https://github.com/steelbrain/reims-vgpu) & [metal2vulkan](https://github.com/steelbrain/metal2vulkan)** by **[@steelbrain](https://github.com/steelbrain)** — Reims virtual GPU, `reims-ctl`, and Metal-to-Vulkan translation layer.
- **[QEMU](https://www.qemu.org/)** — Open-source machine emulator and virtualizer.
- **[OpenCore](https://github.com/acidanthera/OpenCorePkg), [Lilu](https://github.com/acidanthera/Lilu), & [RestrictEvents](https://github.com/acidanthera/RestrictEvents)** by **Acidanthera** — macOS bootloader and kernel extensions.
- **[SDL3](https://github.com/libsdl-org/SDL)** — Cross-platform windowing and input layer.
