# Tu luyện, EXP và lực chiến

- `KhuTapDich.unity` chạy `MobileServantArea`. Hồ sơ server đưa vào `CurrentProfile`, sau đó client đọc lại khoảng 10 giây/lần khi app có focus. Lực chiến trên HUD nội suy trong 2 giây khi nhận số mới. EXP bay lên là hiệu ứng hiển thị, không ghi EXP.
- `GET /api/mobile/character` bật `offlineTraining` và ghi `offlineTrainingAt` khi hồ sơ chưa bật cờ. Cờ được bật bất kể cảnh giới. Tuy nhiên, **mã `offline_training.settle` hiện chỉ cộng EXP khi `realm == 9` (Vĩnh Hằng)**. Muốn đổi quy tắc cộng EXP phải sửa nơi tính và ghi dữ liệu, không chỉ bật cờ.
- Phép tính offline dùng thời gian server, hệ số nội môn, sư đồ cùng tông, danh hiệu, chức vụ và thời lượng boost còn lại. Đột phá Vô Cực còn kiểm tra bộ tọa kỵ và cánh. Xem `offline_training.py` ở cả `SectWebsite` và `CultivationServer` khi sửa.
- Hồ sơ và chỉ số lấy từ `profile`, `battle_stats`, `combat_power` trong `SectWebsite/server.py`, kết hợp `equipment_stats.py`. Kiểm tra kết quả ở server trước khi chỉnh số HUD.

## Phát hành cảnh giới

Danh mục chính thức nằm trong `SectWebsite/realm_catalog.json`. Để phát hành, sao chép danh mục hiện hành thành một tệp ứng viên, tăng `version` và nối thêm mục ở cuối. Mục mới có `id` kế tiếp, `name`, `firstStageXp` (tu vi từ sơ kỳ lên trung kỳ) và `baseAttack` (công gốc ở sơ kỳ). Bốn tiểu cảnh giới lần lượt dùng hệ số 1, 1.3, 1.6 và 1.9. Cảnh giới cuối dừng ở 99,99% của đại viên mãn. Khi mở cảnh giới kế tiếp, nhân vật hoàn tất 0,01% còn lại để đột phá.

Trên máy chủ, tại thư mục sect-website, chạy `python3 publish_realms.py /duong/dan/candidate.json`. Lệnh kiểm tra các ID và giữ nguyên toàn bộ mục đã phát hành. Hai dịch vụ đọc chung danh mục. Kiểm tra phiên bản và danh sách qua `GET /api/mobile/realms`. Các client có hỗ trợ danh mục tải khi vào game và kiểm tra lại mỗi 30 giây.
