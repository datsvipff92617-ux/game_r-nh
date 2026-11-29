# UNBOX IT! — Tài liệu Thiết kế Game (GDD)

## 1. Tổng quan & Ý tưởng cốt lõi

- **Tên dự án (tạm gọi):** UNBOX IT! (Khui Kiện Hàng Bí Ẩn)
- **Thể loại:** First-Person Incremental, Physics Simulation, Casual, Single-Player *(tập trung bản chơi đơn trước; Co-op để giai đoạn mở rộng sau)*
- **Tham chiếu lối chơi:** Lấy cảm hứng từ nhịp chơi gây nghiện của [Potato Please](https://store.steampowered.com/app/5266240/Potato_Please/) (thao tác vật lý thực tế, thưởng hiệu suất, nâng cấp công cụ) và [CRACK](https://store.steampowered.com/app/4312190/CRACK/) (một vật thể khổng lồ bí ẩn, bí mật hé lộ dần).
- **Câu hook 1 dòng:** Giữa nhà kho bỏ hoang xuất hiện một kiện hàng khổng lồ cao 3 tầng không rõ người gửi, kèm tờ vận đơn rách ghi: *"Mở ra. Đừng hỏi nhiều."* Nhiệm vụ của bạn là bóc sạch từng lớp để xem bên trong có gì.
- **Vai trò người chơi & Lý do mở thùng:** Bạn là **nhân viên trực kho thanh lý ca đêm**. Quy định kho bắt buộc phải kiểm kê xong kiện hàng tồn từ **năm 1987** và đóng dấu **"ĐÃ KHUI XONG"** mới được khóa ca ra về. Vì ngân sách kho bằng 0, bạn phải bán chính vỏ phế liệu bóc ra qua Máy Ép để tự mua đồ nghề và nâng cấp.

## 2. Vòng lặp lối chơi (Core Loop)

Người chơi điều khiển ở góc nhìn thứ nhất, lặp lại 4 bước chính với tốc độ và độ "đã tay" tăng dần theo thời gian:

1. **Bóc & Phá (Thao tác vật lý):** Rọc băng dính, xé màng bọc, bóp xốp nổ, nạy đinh thùng gỗ hoặc cắt dây đai thép trực tiếp trên kiện hàng.
2. **Thu gom phế liệu:** Toàn bộ bìa carton, nilon, gỗ vụn, sắt thép rơi xuống sàn kho. Người chơi tự tay nhặt (hoặc dùng máy hút/băng chuyền ở giai đoạn sau) để đưa vào **Máy Ép Phế Liệu**.
3. **Bán & Nhận thưởng hiệu suất:** Máy ép quy đổi phế liệu thành tiền. Thao tác gọn gàng — như lột nguyên mảng màng bọc không rách hoặc rọc đúng mép băng dính — sẽ cộng thưởng hệ số tiền.
4. **Nâng cấp & Mở tầng mới:** Dùng tiền mua công cụ mạnh hơn để xuyên qua lớp vật liệu cứng hơn phía bên trong, đồng thời đầu tư tự động hóa để rút ngắn thời gian hoàn thành.

## 3. Cấu trúc các tầng bọc (Layer Progression)

Thay vì lặp lại một chất liệu duy nhất, kiện hàng được chia thành nhiều lớp bọc tạo cảm giác bất ngờ và thay đổi nhịp chơi liên tục:

| Tầng | Vật liệu chính | Cảm giác vật lý & Âm thanh (ASMR) | Dụng cụ khuyến nghị |
| :--- | :--- | :--- | :--- |
| **Tầng 1: Lớp Mềm** | Màng bọc thực phẩm, băng dính nâu, bìa carton 5 lớp | Tiếng rọc băng dính *xoẹt*, xé bìa giòn, lột mảng nilon lớn | Móng tay, Dao rọc giấy rỉ sét → Dao rọc giấy cao cấp |
| **Tầng 2: Lớp Đệm** | Xốp nổ (bubble wrap) dày đặc, hạt xốp chống sốc | Tiếng bóp xốp nổ *tách tách* liên hồi, bắn ra tiền thưởng lẻ | Tay không, Con lăn ép xốp nổ, Máy hút bụi công nghiệp |
| **Tầng 3: Lớp Cứng** | Thùng gỗ đóng đinh, dây đai thép, xốp cứng cách nhiệt | Tiếng nạy đinh *két... cạch!*, ván gỗ bật tung, kìm cắt thép kêu *tách* | Xà beng, Kìm cộng lực, Búa nhổ đinh |
| **Tầng 4: Lớp Công Nghiệp** | Tấm tôn hàn, màng niêm phong chịu nhiệt, bê tông mỏng | Tia lửa điện khi cắt tôn, màng nhựa chảy mềm dưới súng khò | Máy cắt góc, Súng khò nhiệt, Khoan đục |
| **Tầng 5: Lớp Lõi Bí Ẩn** | Giấy gói quà sinh nhật cũ, báo năm 1987, cửa két sắt | Tiếng khóa cơ xoay *cạch cạch*, âm thanh rung nhẹ từ bên trong | Bộ phá khóa, Kích thủy lực, Thiết bị chuyên dụng cuối game |

## 4. Hệ thống nâng cấp & Chiến thuật tối ưu (Upgrade Tree)

Để việc đua thời gian (speedrun) có chiều sâu chiến thuật, cây nâng cấp được chia làm **2 nhánh đánh đổi rõ rệt** thay vì nâng cấp một chiều:

| Nhánh nâng cấp | Trọng tâm | Ưu điểm | Nhược điểm |
| :--- | :--- | :--- | :--- |
| **Nhánh A: Phá Thủ Công Tốc Độ Cao** | Dao sắc hơn, xà beng trợ lực, máy cắt công suất lớn, tăng tốc độ di chuyển & leo giàn giáo | Xuyên tầng cực nhanh ngay từ đầu game, phù hợp người chơi thao tác tay tốt | Phế liệu rơi đầy sàn nhanh chóng, phải tự tốn công gom đi bán |
| **Nhánh B: Tự Động Hóa Nhà Kho** | Túi đựng rác cỡ lớn, máy hút phế liệu, băng chuyền nối thẳng vào máy ép, robot dọn sàn | Tiền chảy về liên tục không bị nghẽn sàn, bùng nổ tốc độ ở nửa sau game | Tốn vốn đầu tư sớm, khởi đầu qua Tầng 1–2 chậm hơn |

### Một số nâng cấp phụ trợ (Utility)
- **Giàn giáo nâng hạ / Thang gấp:** Giúp tiếp cận mặt trên của kiện hàng cao 3 tầng nhanh hơn.
- **Đèn soi điểm yếu:** Làm nổi bật các đường nối băng dính hoặc vị trí đinh chốt để bóc nguyên mảng lớn, tối ưu tiền thưởng.
- **Tăng sức chứa Máy Ép Phế Liệu:** Giảm thời gian chờ máy ép hoàn tất mỗi mẻ rác.

## 5. Yếu tố bí ẩn & Hài hước

- **Mẩu giấy ghi chú giữa các lớp:** Càng bóc sâu, người chơi càng nhặt được những tờ ghi chú kỳ quặc nhét xen kẽ (*"Đừng bóc lớp màu đỏ"*, *"Chúc mừng bạn đã đi được nửa đường, quay lại đi"*), tạo động lực tò mò muốn biết thứ nằm ở lõi.
- **Phản ứng từ lõi kiện hàng:** Thỉnh thoảng kiện hàng tự rung nhẹ, phát ra tiếng gõ đáp lại khi người chơi dùng búa, hoặc rơi ra các vật phẩm "lạc quẻ" giúp ghép nối manh mối về nguồn gốc kiện hàng.
- **Điều kiện thắng & 1 Kết thúc duy nhất (Ending):** Không có Game Over ép chơi lại từ đầu; người chơi thắng khi xuyên qua hết 5 tầng bọc và **mở cửa két sắt Tầng 5**. Bên trong lõi là cú "quay xe" hài hước: **một chú đồ chơi lên dây cót đội mũ sinh nhật** (chính là thủ phạm gây tiếng rung và gõ *cộc cộc* suốt game) nằm cạnh tấm thiệp năm 1987 (*"Xin lỗi vì giao hơi trễ!"*) và **chìa khóa cửa kho để tan ca**.
- **Nhịp chốt kết thúc:** Đồng hồ tốc độ tự dừng ngay khoảnh khắc cửa két bật mở, nhưng cho người chơi **5–10 giây** ngắm và tương tác chốt cuối với vật thể trong lõi (chạm món đồ chơi / lấy chìa khóa) trước khi máy in nhiệt in ra *Phiếu Xác Nhận Giao Hàng*.
- **Phạm vi chế độ chơi:** Tập trung hoàn thiện **Chơi đơn (Single-Player)** trước để tối ưu độ mượt vật lý, nhịp tự động hóa và trải nghiệm khám phá. *(Chế độ Co-op 1–4 người được dời sang giai đoạn mở rộng sau khi bản chơi đơn ổn định.)*

## 6. Hệ thống Thời gian hoàn thành & Đua tốc độ (Speedrun)

### Màn hình kết thúc: "Phiếu Xác Nhận Giao Hàng"
Ngay khi lớp bọc cuối cùng mở ra và lõi kiện hàng xuất hiện, máy in nhiệt trong kho tự động in ra một tờ hóa đơn đóng dấu đỏ **"ĐÃ KHUI XONG"** gồm các thông tin:

- **Tổng thời gian hoàn thành:** Hiển thị nổi bật nhất, chính xác tới phần trăm giây (ví dụ `01:18:42.15`).
- **Thời gian tách mốc theo từng tầng (Split Times):** Thống kê thời gian hoàn thành riêng cho từng tầng (Tầng Mềm, Tầng Đệm, Tầng Cứng, Tầng Công Nghiệp, Tầng Lõi) để người chơi nhận ra đoạn nào mình đang chậm.
- **Xếp hạng tốc độ:** Ví dụ *Hỏa Tốc (S+)*, *Giao Nhanh (A)*, *Tiêu Chuẩn (B)*, *Chậm Hơn Bưu Điện (C)*.
- **Chỉ số vui để chia sẻ:** Tổng khối lượng rác đã ép (kg), số hạt xốp nổ đã bóp, số lần làm gãy lưỡi dao, tổng số tiền đã tiêu.

### Cơ chế hỗ trợ chơi lại (Replayability)
- **Đồng hồ tốc độ tùy chọn (Speedrun Timer):** Bật/tắt gọn ở góc màn hình; tự kích hoạt từ nhát rọc đầu tiên và tự khóa khi mở xong lõi.
- **Bảng kỷ lục cá nhân (Personal Best):** Lưu lại thành tích nhanh nhất ngay tại menu chính, kèm mốc so sánh (split delta xanh/đỏ) khi chơi lại.
- **Thành tựu mốc thời gian & thử thách:** Ví dụ phá đảo dưới mốc thời gian mục tiêu, phá đảo không mua robot tự động, hoặc chế độ **Kiện Hàng Ngẫu Nhiên** (xáo trộn thứ tự các lớp vật liệu).

## 7. Gợi ý phạm vi bản thử nghiệm đầu tiên (MVP)

Để kiểm chứng cảm giác "đã tay" trước khi mở rộng toàn bộ game, bản prototype **chơi đơn (Solo, không Co-op)** nên tập trung vào:

1. **Một kiện hàng cỡ vừa** gồm 3 tầng cơ bản: Màng bọc/Băng dính → Bìa carton/Xốp nổ → Thùng gỗ đóng đinh.
2. **Ba dụng cụ chính:** Dao rọc giấy, Xà beng, và 1 Máy hút phế liệu nâng cấp.
3. **Một góc kho tối giản:** Kiện hàng ở giữa, Máy Ép Phế Liệu bên trái, Quầy Mua Nâng Cấp bên phải.
4. **Hoàn thiện sớm đồng hồ bấm giờ & Phiếu Xác Nhận cuối màn:** Giúp người chơi thử nghiệm (playtest) có ngay mục tiêu rõ ràng và động lực chơi lại để tối ưu thời gian.
