# UNBOX IT! — Tài liệu Thiết kế Game (GDD v2 — Kho Hàng Vô Tận)

## 1. Tổng quan & Ý tưởng cốt lõi

- **Tên dự án:** UNBOX IT! — Kho Hàng Vô Tận (1987)
- **Thể loại:** First-Person Unboxing, Physics Survival-Lite, Incremental Tools, Single-Player
- **Nhân vật người chơi:** Một **Robot công nghiệp kiểm kê ca đêm** (góc nhìn thứ nhất với **cánh tay cơ khí đa khớp** chi tiết: pít-tông thủy lực, khớp cầu, ngón kẹp 3 chấu và dải đèn LED báo trạng thái giáp/pin).
- **Bối cảnh & Mục tiêu:** Cửa thoát kho bị khóa chặt. Trước mặt bạn là **biển thùng hàng nhỏ & vừa chất chồng dày đặc tưởng chừng không bao giờ hết**. Nhiệm vụ của bạn là khui các thùng hàng, né tránh & xử lý **mối nguy hiểm ẩn trong thùng**, bán phế liệu/cổ vật qua **Cỗ Máy Ép Thủy Lực** để mua **công cụ chuyên dụng có cơ chế riêng**, tìm đủ **3 Mảnh Chìa Khóa Vàng** ghép thành **Chìa Khóa Thoát Kho** và mở cửa ra ngoài.
- **Không gian tối giản, tương tác thực:** Loại bỏ hoàn toàn đồ trang trí vô ích không tương tác được; chỉ giữ lại không gian kho gọn gàng, biển thùng trưng bày/tương tác, Cỗ Máy Ép, Quầy Mua Sáng kèm Băng Chuyền Giao Hàng, Trạm Sạc Giáp, Trạm Radar và Cửa Thoát Kho.

---

## 2. Vòng lặp lối chơi & Yếu tố Nguy Hiểm (Core Loop + Tension)

1. **Chọn thùng & Đặt lên Bàn Khui Hàng:** Các thùng hàng được xếp chồng **vuông vắn, thẳng hàng** thành khối gọn gàng. Người chơi có thể soi trước bằng **Máy Quét X-Quang `[3]`**, rồi nhấn **`[E]`** (hoặc bưng bằng `Chuột Phải`) để đặt hộp ngay ngắn lên **Bàn Khui & Kiểm Kê** có đèn chiếu sáng ngay giữa kho.
2. **Rọc niêm phong → Mở 2 cánh nắp xem bên trong (KHÔNG đập vỡ nát hộp!):**
   - **Thùng Carton & Hàng Cổ Dễ Vỡ:** Rọc lớp **băng dính nâu dán trên đỉnh nắp** bằng Tay Robot `[1]` hoặc Dao Rọc `[2]` (thưởng x1.5).
   - **Kiện Gỗ Đóng Đinh:** Nạy thanh nẹp gỗ trên nắp bằng **Xà Beng Trợ Lực `[4]`**.
   - **Hòm Khóa Sắt Niêm Phong:** Cắt ổ khóa thép trên nắp bằng **Máy Cắt Plasma `[6]`**.
   - Ngay khi rọc xong niêm phong, **2 cánh nắp bật mở 118° sang hai bên trên bản lề thật**, để lộ khoang rỗng bên trong chứa **đúng 1 vật phẩm lớn rõ ràng dễ bấm `[E]` lấy gọn** (Cổ vật, Cuộn đồng, Lõi năng lượng hoặc **Mảnh Chìa Khóa Vàng**) — hoàn toàn không vỡ vụn thành mảnh li ti khó nhặt!
   - **Vứt vỏ hộp rỗng sang 1 bên / Đưa vào Máy Ép:** Lấy đồ xong, **vỏ hộp rỗng vẫn giữ nguyên hình dáng mở nắp** để bạn bấm `[E]` vứt gọn sang một bên dọn bàn, hoặc dùng `Chuột Phải` bưng ném thẳng cả hộp rỗng vào **Cỗ Máy Ép Thủy Lực** lấy thêm tiền tái chế!
   - **3 Mối Nguy Hiểm Thật:**
     - **Thùng Bẫy Kíp Nổ:** Đèn đỏ nhấp nháy + tiếng *tít-tít* dồn dập trong 3.2 giây. Người chơi phải né xa, dùng **Găng Từ Tính `[5]`** ném văng đi, hoặc dùng **Máy Cắt Plasma `[6]`** gỡ kíp nổ để ăn thưởng **x3 tiền**!
     - **Thùng Rò Điện:** Phóng hồ quang giật sụt giáp nếu mở ẩu; hóa giải diện rộng bằng **Súng Xung EMP `[7]`**.
     - **Thực Thể Ẩn trong Thùng (Crate Mimic):** Bật tung ra từ thùng dị thường và lao vào Robot! Có thể đập choáng bằng **Xà Beng**, đẩy xa bằng **Găng Từ Tính**, hoặc tiêu diệt ngay bằng **Súng EMP** để nhặt lõi năng lượng thưởng `+$140`.
   - **Hậu quả khi hết Giáp Robot:** Robot bị chập mạch 2 giây, khởi động lại tại **Trạm Sạc**, rơi phế liệu đang cầm trên tay nhưng **giữ nguyên toàn bộ đồ nghề & nâng cấp đã mua**.
3. **Ép phế liệu & Bán cổ vật:** Đưa phế liệu/đồ kiếm được vào **Cỗ Máy Ép Thủy Lực** (buồng nghiền trục răng cưa đôi + pít-tông thủy lực thật) để quy đổi thành tiền.
4. **Mua đồ nghề giao qua băng chuyền & Lắp máy cố định:**
   - **Quầy Mua Sáng:** Màn hình Kiosk phát sáng rực rỡ; bảng mua có **khung 3D quay trực tiếp hoạt ảnh món đồ** cho từng lựa chọn.
   - **Công cụ cầm tay (Giao qua băng chuyền):** Mua xong sẽ chạy thật từ cửa hầm **Băng Chuyền Giao Hàng** tới khay nhận để người chơi ra nhặt `[E]` gắn vào tay Robot.
   - **Cỗ máy & trạm kho (Đặt cố định):** Máy Ép nâng cấp, Trạm Radar Dò Chìa Khóa, Băng Chuyền Gom Rác, Trạm Sạc Giáp đều lắp cố định tại vị trí quy hoạch sẵn, không di chuyển được.
5. **Mở Cửa Thoát & Xem Thời Gian Hoàn Thành:** Gom đủ **3 Mảnh Chìa Khóa** → hợp thành **Chìa Khóa Vàng** → mở **Cửa Thoát Kho**.

---

## 3. Hệ thống Thời gian Âm thầm

- **Trong lúc chơi:** **Không hiển thị** đồng hồ đếm thời gian trên HUD để người chơi tập trung hoàn toàn vào việc khám phá, soi thùng và sinh tồn.
- **Âm thầm ghi nhận:** Hệ thống tự đếm thời gian ẩn từ nhát mở thùng đầu tiên cho đến khi tra Chìa Khóa mở Cửa Thoát.
- **Màn hình Kết thúc Game:** Mới hiển thị nổi bật **Tổng thời gian hoàn thành**, số thùng đã khui, số bẫy đã gỡ, số Thực Thể Ẩn đã hạ và kỷ lục cá nhân.
