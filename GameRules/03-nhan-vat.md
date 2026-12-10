# Nhân vật và ngoại hình

- Tab Nhân Vật dựng từ UI đã lưu trong `KhuTapDich.unity`. `MobileGameMenus.SceneScreens.cs` bind hồ sơ, thuộc tính, EXP, sáu ô đang mặc và điều hướng Danh hiệu, Cánh, Pháp bảo, Tọa kỵ.
- Ngoài động tu luyện, nhân vật hiện sprite và pháp trận tu luyện. Trong tab Nhân Vật mới gắn đầy đủ đồ trang trí đang dùng. Lịch Luyện có cách dựng riêng trong `ExpeditionPlayerVisual.cs` và `ExpeditionBeastView.cs`.
- `DiscipleState` là kiểu dữ liệu Unity. `CultivationArtifactSelection` chọn pháp luân theo `wheelStyle` và số vòng theo cảnh giới. `CultivationAdornment` chạy pháp bảo. `MobileWorldWingRig` là prefab vỗ cánh trong thế giới. Cánh/tọa kỵ được nạp qua `MobileDownloadArt`.
- Server giữ trạng thái sở hữu và đang mặc. Các thao tác dùng route `/api/equipment/...`. Tọa kỵ chọn linh thú trong bộ trước khi trang bị bộ. Xem thêm `MobileGameMenus.Mounts.cs` và rule chung về bộ tọa kỵ.
- Khi sửa hình hiển thị, kiểm tra riêng tab, động tu luyện và Lịch Luyện. Vòng mới nằm trong `Resources/Mobile/Characters/LawRings` và được import dạng Texture2D.

- Tab Nhân Vật và Man Hoang dùng cùng cấu hình ngoại hình. Khi đổi thân nhân vật, ngoại trang, pháp luân, cánh, pháp bảo hoặc tọa kỵ, áp dụng cùng asset, thứ tự lớp và tỷ lệ tương đối ở cả hai nơi. Điểm ngồi Thuyền Ma lấy chung từ cấu hình trong ExpeditionPlayerVisual.


## Môn Khách

- Trong tab Nhân Vật, đặt nút **Môn Khách** cạnh **Linh Căn**. Hiển thị số người trong đội hình theo mẫu **Đội hình 2/3**.
- Nút **Chiêu mộ** mở **Chiêu Hiền Đài**. Ba cổng mang tên **Ngoại Môn**, **Nội Môn** và **Tinh Anh**, tương ứng với Vé Ngoại Môn, Vé Nội Môn và Vé Tinh Anh.
- Chiêu Hiền Đài dùng các lớp manhua 2D riêng: nước suối chạy shader dưới nền sơn cốc có lòng sông trong suốt và vòng ngọc lơ lửng. Vành ngọc, mặt shader, chân dung và vùng chạm cùng chuyển động. Nền dịch nhẹ theo thao tác vuốt. Vuốt ngang để chuyển cổng, chạm lòng cổng để triệu hồi. Linh khí và gợn sóng được vẽ bằng shader. Khi xoay ngang, phần chọn cổng chuyển sang bên phải.
- Nút **Phái đi lịch luyện** mở phần chọn map cho môn khách đang chọn.
- Bảng tên ngoài map có hai dòng. Dòng trên hiển thị tên riêng và cảnh giới, ví dụ **Cố Trầm Chu · Thái Cổ**. Dòng dưới hiển thị **Môn khách của {tên hiển thị của chủ nhân}**.


### Phái đi lịch luyện

Sở hữu không giới hạn số môn khách. Tối đa ba người được chọn vào đội hình và chỉ những người này cộng lực chiến cho chủ nhân. Có thể đổi người bất cứ lúc nào. Mỗi chủ nhân chỉ được phái 1 người đi tại một thời điểm, tính chung tất cả map. Trong chuyến 2 giờ, tab hiển thị tên người đang đi, map và thời gian còn lại. Server phải kiểm tra giới hạn theo chủ nhân trong cùng giao dịch bắt đầu chuyến để hai thiết bị gửi yêu cầu đồng thời cũng chỉ tạo một chuyến. Khi hết giờ, chủ nhân được phái tiếp.

### Rút trùng và tăng sao

Khi rút trúng môn khách đang sở hữu, chủ nhân tự động nhận 10 mảnh của đúng môn khách đó. Kết quả này không chiếm thêm ô sở hữu. Mảnh được tích lũy riêng theo mã môn khách và chỉ dùng để tăng sao cho người mang cùng mã, kể cả khi có nhiều môn khách cùng cảnh giới. Ví dụ, rút trùng Cố Trầm Chu hai lần được 20 Mảnh Cố Trầm Chu.

### Quy cách sprite để gắn xương

- Tư thế gốc để vẽ và gắn xương là môn khách đang bay lơ lửng. Khi đứng yên trên không, thân nhấp nhô nhẹ, tóc và vạt áo buông tự nhiên.
- Môn khách có animation bay về phía trước. Khi bắt đầu di chuyển, thân hơi nghiêng theo hướng bay, tóc dài và các vạt áo trôi về phía sau, ngược chiều di chuyển. Giữ chân tóc và phần vải gắn ở eo hoặc vai bám theo thân; ngọn tóc và mép tà áo bắt nhịp trễ hơn. Khi dừng, tóc và vạt áo hạ dần về tư thế lơ lửng.
- Khi tạo hình môn khách, phải bàn giao sprite nhiều lớp, tách theo những phần cần chuyển động độc lập. Đầu, thân, tay và bàn tay có lớp riêng khi cần xoay ở khớp.
- Tách cả trang phục, tóc và phụ kiện. Ví dụ, mỗi tay áo, tà áo trước và sau, lọn tóc buông, dải lụa, tua ngọc và mặt dây treo cần có sprite riêng nếu chúng đung đưa độc lập. Hoa văn thêu trên vải đi cùng lớp vải đó.
- Các lớp dùng chung tư thế gốc, tỉ lệ và mốc căn. Vẽ bù phần bị che ở cổ, vai, gốc tóc và dưới mép áo để khi xoay xương không hở nền. Giữ đúng thứ tự lớp trước và sau khi ráp vào prefab.
- Khi skinning, đặt gốc xương ở điểm gắn tự nhiên của bộ phận. Giới hạn weight trong phần cần chuyển động để tóc, áo và phụ kiện cạnh nhau có thể chạy animation riêng.

Riêng Diệp Tiểu Mãn dùng [ảnh tham chiếu tạo dáng](../ArtSource/Retainers/DiepTieuMan/PoseReference.png). Giữ góc nhìn nghiêng nhẹ, tay trước ngang eo, tay sau buông, hai chân so le như mẫu. Giữ thân, áo và búi tóc liền hình. Tách tóc thả, từng đuôi dây buộc tóc, hồ lô cùng dây treo, và từng chân lộ dưới váy (gồm cả giày). Chân nằm sau gấu váy; mỗi bàn chân và giày chuyển động cùng nhau.

### Danh sách môn khách thiết kế

Mỗi tên có một cảnh giới cố định. Cổng chọn cảnh giới trước rồi chọn đều trong số môn khách thuộc cảnh giới đó. Thêm tên vào danh sách giữ nguyên xác suất ra từng cảnh giới.

| Cảnh giới | Môn khách |
|---|---|
| Nguyên Anh | Diệp Tiểu Mãn · Hương Vân Dược Đồng / Trương Đại Bàn · Kiếm Khách / Đào Tam Thất · Bách Thảo Lang / Phùng Tiểu Ngư · Khê Biên Điếu Khách |
| Thiên Nhân | Lục Thanh Khê · Khê Kiếm / Ôn Chỉ Lan · Đan Sư / Hầu Tiểu Muội · Hầu Gia Tiểu Thư / Ninh Hoài Trúc · Trúc Tiêu Khách |
| Bán Thần | Tống Yến Hồng · Huyết Yến / Kỷ Tàng Phong · Tàng Kiếm Sư / Tống Quân Uyển · Trung Phong Trưởng Lão |
| Thiên Tôn | Hàn Chiếu Tuyết · Hàn Đăng / Giang Thính Triều · Thính Triều Tán Nhân / Tần Tố Y · Ngân Châm Y Tiên |
| Thái Cổ | Cố Trầm Chu · Nghịch Hà Khách / Thẩm Khắc Thạch · Cổ Bi Khách / Liễu Vô Huyền · Đoạn Cầm Sư |
| Chúa Tể | Lục Quan Tinh · Chấp Tinh Sứ / Yến Hoành Giang · Trấn Hà Quân / Kha Túc Dạ · Chấp Kỳ Nhân |
| Vĩnh Hằng | Tạ Trường Minh · Thủ Đăng Nhân / Bùi Vãn Chung · Thủ Chung Nhân |
| Vô Cực | Từ Vô Nhai · Nhất Niệm Kiếm Chủ / Tang Vô Tự · Vô Tự Thư Chủ |

## Animation của prefab Linh Thú

Mỗi prefab Linh Thú phải có đủ hai animation sau.

1. **Idle** chạy lặp khi linh thú xuất hiện trong khung xem trước.
2. **Animation tương tác** phát một lần khi người chơi bấm vào linh thú hoặc khi server xác nhận nâng cấp thành công. Hai thao tác gọi cùng một animation, bao gồm cả hiệu ứng đi kèm. Khi kết thúc, linh thú tự trở về idle.

Mỗi loài Linh Thú phải có một prefab kiếm khí riêng. Cấu hình prefab trên mục của loài trong scene Linh Thú. Sprite lưỡi kiếm, điểm phát vệt và màu vệt bay thuộc prefab đó. Kiếm khí Cửu Tiêu Thanh Loan mang hình lông vũ và để lại vệt bảy màu khi bay.

## Chỉ số Linh Thú

Chỉ số cộng dồn theo linh thú đã sở hữu, độc lập với kiếm khí đang dùng. Mỗi cấp sau cộng 10% giá trị cấp 1 cho ATK gốc và HP gốc. Sát thương bạo kích, giáp đầu trận và tỷ lệ né mỗi cấp cộng 5% giá trị cấp 1 của từng chỉ số.

| Linh thú | ATK gốc | HP gốc | Chỉ số thứ ba ở cấp 1 |
| --- | --- | --- | --- |
| Giao Long | 12% | 13% | 5% sát thương bạo kích |
| Cửu Tiêu Thanh Loan | 12% | 13% | 5% giáp đầu trận |
| Ngân Sương Hồ | 18% | 20% | 2% né |

Tổng tỷ lệ né của mỗi nhân vật được giới hạn ở 90% sau khi cộng các nguồn. Server xét né khi nhận đòn trực tiếp trong Lịch Luyện, Đấu Trường và luận bàn. Né thành công giữ nguyên HP và giáp, client hiện chữ “Né”. Sát thương đốt đã áp dụng tiếp tục theo nhịp.
