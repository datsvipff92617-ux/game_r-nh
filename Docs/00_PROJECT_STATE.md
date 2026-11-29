# PROJECT STATE — UNBOX IT! (Kho Hàng Vô Tận 1987)

- **Cập nhật:** 29/11/2026
- **Giai đoạn hiện tại:** Hoàn tất đợt đại tu lớn **v2 — Kho Hàng Vô Tận** theo yêu cầu trực tiếp của USER: Biển Thùng Hàng Nhỏ vô tận săn 3 Mảnh Chìa Khóa Vàng, 3 Mối Nguy Hiểm thật (Bom kíp nổ, Rò điện, Quái Thùng Mimic), Cánh Tay Robot đa khớp chi tiết, Cỗ Máy Ép Thủy Lực thật, Trạm Mua Sáng + Preview 3D xoay trực tiếp + Băng Chuyền Giao Hàng, Ẩn đồng hồ HUD (chỉ đếm âm thầm), và Dọn sạch toàn bộ đồ trang trí thừa.
- **Engine & Đường dẫn dự án:** Unity `6000.4.8f1` (URP `17.4.0`, Input System `1.19.0`) tại `E:\game_vui_vẻ`.

## Tài liệu chính
- **GDD chính thức (v2):** `docs/GDD_UnboxIt.md`
- **Luật dự án:** `.agents/rules/01_USER_RULES.md`, `.agents/rules/02_TEAM_COLLABORATION.md`

## Các hệ thống đã triển khai thực tế (`E:\game_vui_vẻ\Assets\Scripts\UnboxIt\`)
- **Đồ họa 3D tham số mượt & Vật liệu PBR (`Visuals/`):**
  - `ProceduralMeshFactory.cs`: Sinh mesh vát cạnh (Bevel Box), hình trụ mượt 20 cạnh, phễu vát hình thang, trục nghiền răng cưa, cuộn dây đồng Torus, Chìa Khóa Vàng 3D và bộ dựng công cụ/máy dùng chung cho Tay Robot, Băng Chuyền Giao Hàng & Khung Preview 3D.
  - `ProceduralMaterialLibrary.cs`: Texture màn hình Kiosk phát sáng rực, vạch sọc cảnh báo công nghiệp, 5 loại vỏ thùng hàng, vật liệu X-Quang phát sáng (Đỏ Nguy Hiểm / Vàng Chìa Khóa / Xanh An Toàn).
- **Nhà kho siêu đại & Biển 120.000 Hộp Hàng Vật Lý Tương Tác (`Core/`, `Warehouse/`):**
  - `WarehouseWorldBuilder.cs`: Mở rộng thành Nhà Kho Siêu Đại **112m × 135m × 18m** (`WarehouseMega120KV5`) với hệ thống đèn công nghiệp + sương mù chiều sâu tinh tế, chứa trọn biển 120.000 hộp hàng trải dài sâu 100m phía sau.
  - `EndlessCrateSeaManager.cs`: Quản lý **chính xác 120.000 chiếc hộp cỡ lớn vuông vắn** (`100 cột × 100 hàng sâu × 12 tầng`, kích thước `0.92–0.96m × 0.80–0.84m`) bằng kiến trúc Hybrid Zero-GC: `Graphics.DrawMeshInstanced` + Occlusion Culling mặt lộ thiên (~16 draw calls, 60+ FPS), Pool 200 Collider cột động chặn va chạm, và thuật toán bắn tia 3D DDA (`RaycastVirtualCrate`) bắt chuẩn từng chiếc hộp. Rút bất kỳ hộp nào ở tầng dưới (`[E]` hoặc `[Chuột Phải]`, kể cả từ xa bằng Găng Từ Tính `[5]`) lập tức biến cả chồng phía trên thành `UnboxingCrate` vật lý thật rơi rầm rập đổ sập theo trọng lực!
  - `ScrapCompactor.cs`: Cỗ Máy Ép & Nghiền Thủy Lực công nghiệp thật (phễu hình thang loe, 2 trục răng cưa quay ngược chiều, 2 pít-tông chrome, đồng hồ áp suất có kim quay, đèn báo vòm xoay).
  - `UpgradeStation.cs` & `DeliveryConveyor.cs`: Kiosk mua hàng màn hình sáng rực + Băng Chuyền Giao Hàng con lăn quay giao trực tiếp mô hình 3D món công cụ vừa mua tới khay nhận `[E]`.
  - `FixedFacilityStations.cs`: Trạm Sạc & Giáp Robot (cố định), Trạm Radar Dò Chìa Khóa (cố định, chiếu cột sáng vàng & báo hướng thẳng tới chiếc hộp chứa Mảnh Chìa Khóa trong biển 120.000 hộp), Cửa Thoát Kho có Ổ Khóa Vàng.
- **Rèm Sắt Mở Màn, Máy Tự Động Bóc Hộp, Băng Chuyền Tự Đặt & Đội Robot Tự Hành (`Warehouse/`):**
  - `WarehouseShutterGate.cs`: Bức rèm cuốn bằng sắt khổng lồ chắn kín 100% biển 120.000 hộp ở `Z = +3.65m`; người chơi bấm Trụ Nút Đỏ `[E]` mới kéo rèm sắt lên trong `3.6s` (quay lô cuốn + đèn xoay cảnh báo + rung camera) để bất ngờ hé lộ biển 120.000 hộp hàng phía sau.
  - `AutoUnboxerMachine.cs`: Cỗ Máy Tự Động Bóc Vỏ Hộp đặt cố định bên trái Bàn Khui (`-6.4, 0, -2.6`); thả/ném/chạy băng chuyền/để Robot nạp hộp vào cửa phải → máy tự bóc mở nắp, cộng tiền đồ bên trong, tự xả vỏ rỗng ra máng trái hướng thẳng về Máy Ép, và hú còi sáng vàng bật Chiếc Chìa Khóa Vàng lên đỉnh máy nếu bóc trúng!
  - `PlayerConveyorBuilder.cs` & `ConveyorBeltSegment.cs`: Xóa băng chuyền cứng cũ; thay bằng chế độ Tự Đặt Băng Chuyền `[G]` có bóng ma 3D + Auto-Snap (`[R]` xoay, `[T]` đổi Đoạn Bằng ↔ Đoạn Dốc nâng lên phễu, `[LMB]` đặt, `[RMB]` tháo miễn phí); đẩy mượt cả Hộp Hàng, Phế Liệu & Băng Dính Rác với lực tự cân tim ray.
  - `HelperRobotSystem.cs`: 2 đội Robot tự hành mua trong Cửa Hàng: **Robot Bốc Vác (1→3 con)** tự rút hộp từ biển 120.000 hộp (làm đổ chồng thật!) chở vào Máy Tự Động Bóc / Băng Chuyền tự đặt & dọn rác sang Máy Ép; **Robot Bóc Hộp Săn Chìa Khóa (1→3 con)** tự dùng laser bóc hộp kiếm tiền hộ và bắn cột sáng vàng + hú còi gọi người chơi ngay khi bóc trúng Chiếc Chìa Khóa Vàng!
- **Mục tiêu 1 Chìa Khóa Vàng, Kéo Hộp Vào Bàn Là Mở Luôn & Cân Bằng 7 Công Cụ Khác Biệt (`Warehouse/`, `Player/`, `UI/`):**
  - `GameBalanceConfig.cs` & `EndlessCrateSeaManager.cs`: Đơn giản hóa mục tiêu thành săn **đúng 1 Chiếc Chìa Khóa Vàng duy nhất** giấu trong đống 120.000 hộp (`RequiredKeyShards = 1`); bỏ hoàn toàn khóa phân tầng cứng (mọi hộp đều mở được ngay từ đầu, công cụ chỉ làm khác biệt vượt trội về cơ chế/tốc độ/an toàn/tiền thưởng).
  - `UnboxingWorkbench.cs` & `PlayerToolAndInteraction.cs`: Cơ chế **Auto-Dock Kéo Vào Là Mở Luôn** — cầm hộp `[Chuột Phải]` kéo lại gần mặt bàn (hoặc ném nhẹ lên bàn khi đứng gần) sẽ tự động hít vào giữa thảm cắt và bật ngay góc nhìn cận cảnh mở hộp mà không cần bấm thêm phím `[E]`.
  - `UnboxingCrate.cs` & `WorkbenchPeelMinigame.cs`: Có **mô hình 3D công cụ thật đi theo con trỏ chuột ngay trên mặt hộp** và hỗ trợ đổi công cụ **`[1..7]`** trực tiếp ngay trên bàn với 7 cơ chế khác biệt rõ rệt:
    1. `[1] Tay Robot`: Phải nhấp Chuột Phải 3–4 lần cậy bong mép băng dính rồi kéo chậm có lực cản keo & dễ tuột tay.
    2. `[2] Dao Rọc`: Bỏ qua cậy mép — giữ chuột rọc 1 đường siêu mượt nhanh gấp 7–13×, giảm 50% rác sàn & thưởng `×1.5–×2.0` tiền.
    3. `[3] Máy X-Quang`: Đọc thẳng đồ bên trong hộp ngay trên bàn (Chìa Khóa / Bom / Điện / Quái / Giá trị tiền) để né bẫy hoặc đổi công cụ tối ưu.
    4. `[4] Xà Beng`: 1 Click nạy bật tung nắp tức thì không cần kéo lột (hơi làm rạn Hàng Dễ Vỡ `-25%`, nhưng cực mạnh với thùng dày & đập Quái).
    5. `[5] Găng Từ Tính`: Tự bóc bằng từ trường, tự hút đồ bên trong & tự phóng thẳng vỏ hộp rỗng bay sang Máy Phân Hủy (không rác sàn!).
    6. `[6] Máy Cắt Plasma`: Đốt bốc hơi sạch băng dính (ZERO rác sàn!) + **tự động gỡ kíp Bom ngay trên bàn nhận `×3` tiền thưởng**.
    7. `[7] Súng EMP`: 1 Click bắn xung điện vô hiệu hóa sẵn Rò Điện (`+$60`) & Quái Mimic (`+$100`) bên trong hộp rồi mở nắp an toàn.
  - `PlaytestDebugPanel.cs`: Bảng Công Cụ Test Nhanh QA bật bằng `[F1]` (và `[F2]` cộng nhanh `+$1,000`).
- **Nhân vật Robot & 6 Công cụ đặc thù (`Player/`):**
  - `RobotArmRig.cs`: Cánh tay cơ khí đa khớp (khuỷu cầu, cẳng tay giáp vát cạnh, 2 pít-tông chrome, dải LED đổi màu theo Giáp Robot, bàn tay kẹp 3 ngón gập mở thật).
  - `PlayerToolAndInteraction.cs`: 7 slot `[1..7]` (Tay Robot, Dao Rọc, Máy X-Quang, Xà Beng, Găng Từ Tính, Máy Cắt Plasma/Gỡ Bom, Súng EMP) + bưng/ném thùng bằng Chuột Phải.
- **Giao diện không đồng hồ & Cửa hàng Preview 3D (`UI/`):**
  - `ShopPreviewStudio.cs` & `UnboxItHudAndMenus.cs`: Xóa hoàn toàn đồng hồ đếm giờ khỏi HUD (chỉ đếm âm thầm và công bố tại màn hình Hoàn Thành Game); Cửa hàng sáng có RenderTexture 512×512 chiếu trực tiếp mô hình 3D xoay + hoạt ảnh của từng món đồ; phím `[Alt]` bật/tắt hiện chuột mượt mà.

## Bước tiếp theo
1. USER quay lại Unity (`E:\game_vui_vẻ`) bấm **Play** để trải nghiệm bản đại tu v2 ngay lập tức (nhà kho cũ sẽ tự động được dọn và dựng mới sang v2 khi vào Play Mode; nếu muốn cập nhật luôn khung nhìn Edit Mode thì chạy menu `Unbox It → 1. Tạo & Mở Scene Hoàn Chỉnh`).
2. Tinh chỉnh thêm độ khó nguy hiểm, tốc độ kiếm tiền hoặc bổ sung hiệu ứng/loại bẫy theo phản hồi playtest thực tế của USER.
