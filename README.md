# Aether Blade - Trò chơi Nhập vai Hành động 3D (Unity)

**Đồ án Tốt nghiệp Đại học**  
- **Trường:** Trường Đại học Kiến trúc Hà Nội - Khoa Công nghệ Thông tin  
- **Đề tài:** Xây dựng trò chơi nhập vai hành động 3D "Aether Blade" trên nền tảng Unity  
- **Sinh viên thực hiện:** Vũ Văn Hùng (Lớp `22CN3`, MSV `2255010098`)  
- **Giảng viên hướng dẫn:** Th.S Vũ Trường Giang  
- **Nền tảng phát triển:** Unity `2021.2.7f1` (C#) - Windows 64-bit  

---

## Tải bản chạy độc lập (Windows 64-bit - Không cần cài Unity)

> **[Tải Aether Blade v1.0 (Windows 64-bit .zip)](https://github.com/hungdepzaihhh/RPGProject/releases/latest/download/AetherBlade_Win64_v1.0.zip)**  
> Hoặc xem toàn bộ danh sách phát hành tại: [GitHub Releases](https://github.com/hungdepzaihhh/RPGProject/releases/latest)

### Hướng dẫn chạy nhanh
1. Tải tệp `AetherBlade_Win64_v1.0.zip` từ mục **Releases**.
2. Giải nén toàn bộ thư mục ra máy (giữ nguyên cả `AetherBlade.exe`, `AetherBlade_Data/`, `MonoBleedingEdge/` và `UnityPlayer.dll` trong cùng thư mục).
3. Chạy tệp **`AetherBlade.exe`** để vào game (mặc định Full HD `1920x1080`, đồ họa Rất Cao).

---

## Tổng quan dự án

**Aether Blade** là trò chơi nhập vai hành động 3D (ARPG) góc nhìn thứ ba kết hợp điều khiển kiểu MOBA lấy bối cảnh thế giới mở **đảo Vaelor**. Người chơi trải qua cốt truyện **5 hồi**:

1. **Hồi 1 - Khởi đầu Vaelor:** Tạo nhân vật (6 mẫu nam/nữ, hỗ trợ gõ tên tiếng Việt), nhận Kiếm ngắn mặc định và gặp Thợ Rèn, Pháp Sư theo biểu tượng nhiệm vụ `! / ?` trên đầu NPC.
2. **Hồi 2 - Hai Cổ Thư:** Tiêu diệt Xương khô và Orc-Lợn để mở phong ấn **Sách Phép Thuật** và **Sách Giả Kim**.
3. **Hồi 3 - Săn Boss Nhện:** Chinh phục **Boss Nhện Khổng Lồ (280 HP)** ở ruộng phía Tây để thu nhận **Lõi Nhện Aether**.
4. **Hồi 4 - Rèn Aether Blade:** Mang 2 Sách Phép, Lõi Nhện Aether và `1.500` Vàng về Lò Rèn chế tác thánh kiếm bậc 6 **Aether Blade** (đầy Stamina có thể tung sóng kiếm năng lượng tầm xa).
5. **Hồi 5 - Hạ Rồng Xanh Cổ Đại:** Phá kết giới tiến vào Đấu trường Tây Bắc, vượt qua Pháp Sư Hắc Ám và đánh bại **Rồng Xanh Cổ Đại (560 HP)** để chiến thắng.

### Các tính năng kỹ thuật nổi bật
- **Điều khiển MOBA & Tầm nhìn 3D:** Chuột phải di chuyển với tốc độ xoay nhanh (`1.800 độ/giây`), chuột trái khóa/hủy mục tiêu, phím `Shift` lộn né đòn có `0,50s` I-Frames; shader `Custom/InvisibleCanopy` tự ẩn tán cây cao che khuất nhân vật.
- **Chiến đấu & Combat Juice:** Chuỗi cận chiến 3 nhịp (`Hit 1 -> ComboHit2 -> ComboHit3`), ưu tiên mục tiêu đã khóa, `CombatJuiceManager` tạo rung camera hậu Cinemachine, chữ sát thương nổi 3D và hệ thống lên cấp 1-10.
- **Trang bị, Giả kim thuật & Ma pháp:** 6 bậc vũ khí, 2 cấp độ áo giáp chống mua trùng, túi đồ 16 ô (17 loại vật phẩm), 6 dược phẩm hoán đổi an toàn trên Hotbar `1-8` và 4 phép chiến đấu có hồi chiêu (`Lốc Xoáy`, `Xoáy Lửa`, `Cầu Lửa`, `Siêu Tân Tinh`).
- **AI 3 tầng:** 5 loại quái thường (Xương khô, Xương nhỏ, Orc-Lợn, Kỵ sĩ Sói, Pháp Sư Hắc Ám đánh xa) có hồi sinh `15s` + rời vùng; Boss Nhện `280 HP` (4 chiêu) và Boss Rồng Xanh `560 HP` (5 chiêu, 2 giai đoạn, bầu trời động và 6 chậu đuốc đá).
- **Bản đồ, Âm thanh, Việt hóa & Lưu trữ:** Bản đồ toàn cảnh đồng bộ MiniMap (13 bãi spawn, 3 công trình tách mái), âm thanh Cross-Fade 2 kênh (8 trạng thái gồm 3 nhạc Boss), Việt hóa bằng phông `Philosopher-Bold` và lưu/tải `57` trường JSON (`save.dat`).

---

## Phím điều khiển

| Phím / Chuột | Chức năng |
|---|---|
| **Chuột phải** | Di chuyển đến vị trí chỉ định / tự tiếp cận và tấn công thường khi bấm vào kẻ địch |
| **Chuột trái** | Khóa mục tiêu kẻ địch / bấm xuống đất để hủy chọn mục tiêu |
| **W** | Đánh thường cận chiến (liên hoàn 3 nhịp) / tung sóng năng lượng *Aether Blade* khi đầy Stamina |
| **Shift** | Lộn né đòn về hướng con trỏ chuột (có I-Frames, tốn 35% Stamina) |
| **Phím số `1` - `8`** | Sử dụng nhanh phép chiến đấu và dược phẩm đã gán trên Hotbar |
| **Q / E** | Xoay góc nhìn camera trái / phải |
| **Phím `I` / biểu tượng Sách** | Mở Túi đồ (`Inventory`), Nhiệm vụ (`Deeds`), Chỉ số (`Stats`) và Bản đồ (`Map`) |
| **Phím `Esc` / biểu tượng Bánh răng** | Mở bảng Cài đặt âm thanh và quay về Menu chính |

---

## Cấu trúc mã nguồn

```text
RPGProject/
├── Assets/
│   ├── Scripts/          # Toàn bộ tập lệnh C# runtime (điều khiển, chiến đấu, AI, UI, lưu/tải JSON)
│   ├── Scenes/           # 3 Scene chính: MainMenu.unity, PlayerChoose.unity, Terrain1.unity
│   ├── MainPrefabs/      # Prefab nhân vật, quái vật, Boss, hiệu ứng chiến đấu và bệ lưu
│   ├── Shaders/          # Custom/InvisibleCanopy & PlayerSilhouette
│   ├── UI graphics/      # Giao diện, biểu tượng, logo 3D Aether Blade và phông Philosopher-Bold
│   └── ...               # Mô hình 3D, hoạt ảnh, địa hình và âm thanh đang sử dụng
├── Packages/             # Cấu hình gói Unity (Cinemachine, ProBuilder, Input, TextMeshPro...)
└── ProjectSettings/      # Thiết lập dự án, Build Settings, GraphicsSettings và QualitySettings
```

### Mở dự án trong Unity Editor (dành cho kiểm tra mã nguồn)
1. Cài đặt **Unity `2021.2.7f1`** thông qua Unity Hub.
2. Clone kho mã nguồn này và chọn **Open Project** trỏ vào thư mục `RPGProject`.
3. Mở Scene khởi chạy tại `Assets/Scenes/MainMenu.unity` và nhấn **Play**.
