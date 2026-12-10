# Lịch Luyện và chiến đấu

- Thiết kế sự kiện theo pha trận nằm tại [Yêu Thú Bạo Động](09-yeu-thu-bao-dong.md).

- Nút Lịch Luyện mở `LichLuyenLoading.unity`, sau đó `LichLuyen.unity`. `MobileExpeditionControls` xử lý joystick và nút đánh. Giữ nút hiện vòng tầm và mục tiêu dự kiến.
- `expedition_realtime.py` nhận hướng joystick qua WSS, tính vị trí rồi gửi khoảng 12,5 cập nhật/giây. `ExpeditionBeastView` dựng quái và tu sĩ, dùng bộ đệm khoảng 0,32 giây cho chuyển động từ xa. `ExpeditionPlayerVisual` dự đoán vị trí bản thân rồi hiệu chỉnh. HTTP state/attack còn hỗ trợ client cũ và fallback.
- `expedition_world.py` quyết định mục tiêu và sát thương. Đòn ưu tiên tu sĩ khác tông gần nhất trong tầm, rồi tới quái. Đồng môn không được chọn. Tầm mặc định 3,2; Huyết Sát Giới 7; Đan Hỏa Phần Thiên 7; Thanh Phong Quyển Diệp 10. Khi đổi range, đồng bộ `MobileExpeditionControls.RangeFor`.
- Server tính mốc chạm từ quãng đường hoặc độ rơi lúc ra chiêu. Chiêu bám mục tiêu, server kiểm tra mục tiêu còn hợp lệ trước khi trừ HP. Đây là lịch tác động do server tính từ lúc tung, chưa có mô phỏng né bằng hitbox giữa đường. Animation, số sát thương và hạt va chạm dùng sự kiện server.
- Chiêu hồi 15 giây. Buff chỉ số ba tông kéo dài 6 giây; giáp Đan Khê giữ tới khi hấp thụ sát thương. Đan Hỏa Phần Thiên, Tử Khí Hóa Đỉnh và Huyết Thủ Chưởng rơi vào tâm sprite tu sĩ. Đan Hỏa đốt 20% ATK mỗi giây trong 5 giây, không cộng dồn. Hiệu ứng lửa bám theo sprite của quái và tu sĩ trúng chiêu. Thanh Phong đẩy lùi, khóa thao tác tu sĩ 0,3 giây. Quái phát hiện trong 7 đơn vị, đánh gần rồi quay về khi mất mục tiêu hoặc rời vùng gốc.
- Địa hình là hình vuông 540 × 540 đơn vị, gồm rừng, thảo nguyên và vùng cát. Sông kết thúc ở hồ. Vùng di chuyển 510 × 510 dùng X từ -75 đến 435 và Y từ 0 đến 510 khi Unity và server cùng áp dụng bản cập nhật.
- Người kết liễu yêu thú nhận tiền đồng vào ví ngay trên server. Mức rơi 80–250 tùy cảnh giới quái và không giới hạn tổng thưởng theo ngày. Client cập nhật số ví đang hiển thị khi tiền đồng bay về và hiện chữ cộng.
- Minimap tô màu rừng, thảo nguyên và vùng cát theo ranh giới địa hình. Viền trắng hiển thị vùng camera; chụm hoặc tách hai ngón trên minimap để đổi mức zoom từ 1× đến 4×. Minimap dùng chấm vàng cho quái, màu tông cho tu sĩ, trắng cho mình. Trạng thái trận trong bộ nhớ server bị đặt lại khi dịch vụ khởi động lại. Kiểm tra tối thiểu bằng hai client khi sửa chuyển động, PvP hoặc hiệu ứng đồng bộ.

## Linh Ngư Hồ

- Mở **Lịch Luyện → Linh Ngư Hồ** để vào scene câu cá, **Quay lại** để về Khu Tạp Dịch. Chạm mặt nước để chọn điểm thả hoặc bấm **Thả câu**. Khi phao chìm, bấm **Giật cần** trong 3 giây. Sau mỗi lượt có thể thả lại.
- Hồ hiện chạy trong client. Kết quả câu hiển thị tại hồ, chưa cấp vật phẩm hay tu vi trên tài khoản.
