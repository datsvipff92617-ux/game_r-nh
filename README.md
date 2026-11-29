# UNBOX IT! — Kho Hàng Vô Tận (1987)

Game góc nhìn thứ nhất 3D xây dựng trên **Unity 6 (`6000.4.8f1`, URP, New Input System)** lấy bối cảnh ca đêm trong nhà kho niêm phong khổng lồ chứa **30.000 chiếc hộp hàng tương tác vật lý thật** (`50 cột × 60 hàng sâu × 10 tầng`).

## Tính năng nổi bật
- **Rèm Sắt Mở Màn & Biển 30.000 Hộp Hàng Tương Tác Thật:** Bấm Trụ Nút Đỏ `[E]` kéo rèm sắt khổng lồ hé lộ đại dương 30.000 hộp hàng (GPU Instancing + 3D DDA Raycast + trọng lực đổ sụp thật khi rút hộp tầng dưới; Chiếc Chìa Khóa Vàng giấu sâu ở hàng 12–25).
- **Kéo Hộp Vào Bàn Là Mở Luôn (Auto-Dock):** Giữ `[Chuột Trái]` cầm hộp/đồ (thả để đặt, bấm `[Chuột Phải]` lúc đang cầm để NÉM); kéo lại gần Bàn Khui Hàng để tự động đặt và mở ngay góc nhìn cận cảnh.
- **7 Công Cụ Cân Bằng Khác Biệt (`[1..7]`):** Tay Robot (cậy mép + kéo rít), Dao Rọc (rọc 1 đường siêu tốc thưởng `x1.5–x2`), Máy Quét X-Quang (soi xuyên 30.000 hộp & đọc ruột hộp trên bàn), Xà Beng (1 click nạy tung nắp + đập Quái), Găng Từ Tính (tự hút đồ + tự phóng vỏ rỗng sang Máy Ép + kéo hộp từ xa), Máy Cắt Plasma (đốt sạch không rác + tự gỡ Bom `x3` tiền), Súng EMP (xả an toàn Rò Điện & Quái Mimic).
- **Tự Động Hóa Nhà Kho:**
  - **Máy Tự Động Bóc Vỏ Hộp** (đặt cố định bên trái bàn, tự bóc & báo Chìa Khóa Vàng).
  - **Băng Chuyền Tự Do Người Chơi Tự Đặt (`[G]`)** hỗ trợ Auto-Snap, xoay `[R]`, đoạn bằng / đoạn dốc `[T]`, tháo lắp miễn phí `[RMB]`.
  - **Đội Robot Trợ Lý Tự Hành:** Robot Bốc Vác (tự rút hộp từ biển 30K, nạp Máy Bóc / Băng Chuyền & dọn rác sang Máy Ép) và Robot Bóc Hộp Săn Chìa Khóa (tự bóc hộ & bắn cột sáng vàng khi tìm thấy Chìa Khóa Vàng).
- **Quầy Cửa Hàng 3D Preview & Băng Chuyền Giao Hàng:** Xem hoạt ảnh 3D trực tiếp từng món và nhận công cụ chạy thật ra từ băng chuyền.
- **Bảng Công Cụ Test QA (`[F1]` / `[F2]`):** Mở bảng test nhanh tiền, công cụ, cỗ máy, thả bẫy và dịch chuyển.

## Mở & Chạy Dự Án
1. Mở thư mục này bằng **Unity Hub (Unity `6000.4.8f1` trở lên)**.
2. Mở Scene `Assets/Scenes/UnboxIt_Main.unity` (hoặc chạy menu **`Unbox It → 1. Tạo & Mở Scene Hoàn Chỉnh`**).
3. Nhấn **Play** để trải nghiệm!

## Tài liệu thiết kế
Xem thư mục `Docs/` (`00_PROJECT_STATE.md`, `GDD_UnboxIt.md`, `unbox_it_game_design_doc.md`).
