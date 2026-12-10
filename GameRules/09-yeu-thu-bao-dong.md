# Yêu Thú Bạo Động

Server đã triển khai, chưa mở trận. UI cần bản Unity mới và chưa kiểm tra trên thiết bị. Xem [Lịch Luyện](05-lich-luyen.md) để biết luồng chơi ngoài sự kiện.

| Giai đoạn | Hành vi |
|---|---|
| Bình thường | Map Lịch Luyện chạy như hiện tại. Không hiện BXH sự kiện, không có vòng bo hoặc tu sĩ offline do server điều khiển. |
| Chuẩn bị | Chốt Top 16 lực chiến mỗi tông, tối đa 48 người. Hiện toàn bộ danh sách trong vòng tập kết, kể cả tu sĩ offline. Người online di chuyển trong bán kính 17 đơn vị. Khóa chiến đấu, chưa tính điểm và chưa chạy AI cho tu sĩ offline. |
| Bắt đầu | Server rải ngẫu nhiên toàn bộ danh sách thi đấu trên đất liền. Mở PvP khác tông, tính điểm, hiện BXH và bắt đầu đếm 5 phút đến lượt thu bo đầu tiên. |
| Kết thúc | Khi chỉ còn tối đa một tông có tu sĩ còn quyền thi đấu, chốt BXH và công bố tông thắng nếu có. Tắt luật sự kiện, trả map về Lịch Luyện bình thường. |

## Thi đấu và xếp hạng

- Lấy giao diện Top 10 từ bản livestream làm mẫu. BXH hiển thị tên, màu tông, điểm, lượt kết liễu và trạng thái còn thi đấu hoặc xem. Xếp theo điểm giảm dần, sau đó lượt kết liễu giảm dần, rồi mã nhân vật để thứ hạng ổn định.
- Điểm quái theo bản live: Bán Thần 30, Thiên Tôn 90, Thái Cổ 270, Chúa Tể 810. Thú vương nhân 5. Chia điểm theo tỷ lệ sát thương đã gây. Bản thiết kế này dùng điểm cá nhân, phù hợp với luật mỗi tu sĩ có lượt hồi sinh và điểm riêng.
- Khi hạ tu sĩ khác tông, người kết liễu cướp 20% điểm hiện có của người bị hạ. Server trừ và cộng trong cùng lần xử lý, chỉ xử lý một lần cho mỗi mạng.
- Mỗi tu sĩ được hồi sinh 5 lần. Tính từ mạng ban đầu, lần chết thứ 6 chuyển sang chế độ xem và mất quyền di chuyển nhân vật, đánh hoặc nhận điểm. Tu sĩ còn lượt và đang chờ hồi sinh vẫn được tính khi kiểm tra tông còn thi đấu.
- Bo bắt đầu tính từ lúc trận chạy, thu mỗi 5 phút. Tâm ở (180, 255), bán kính lần lượt 250 → 160 → 95 → 50 → 20 → 7. Ngoài bo mất 8% HP tối đa mỗi giây. Một lần hồi sinh chờ 20 giây và xuất hiện ngẫu nhiên trong bo. Hệ thống làm tròn lên khi tính 20% điểm cướp.

## Điều khiển online và offline

- Chỉ trong trận đang chạy, server mới tiếp quản tu sĩ trong danh sách khi họ offline. AI dùng vị trí, HP, lượt hồi sinh và điểm của chính tu sĩ đó, săn quái để lấy điểm và có thể giao chiến với tu sĩ khác tông.
- Khi người chơi kết nối lại, trả quyền điều khiển về client, giữ nguyên vị trí, HP và điểm. Người đã hết lượt chỉ xem. Tu sĩ ngoài danh sách không được tính vào trận hoặc BXH.
- Đăng nhập mobile khi trận đang chạy và tu sĩ còn quyền thi đấu sẽ mở màn tải Lịch Luyện trực tiếp, giữ vị trí do server trả về và bật Auto. Tập kết và các tài khoản ngoài danh sách vẫn đi qua Khu Tạp Dịch.
- Server giữ trạng thái pha trận, lịch bo, điểm và lần chết. Client hiển thị đồng hồ, bo và BXH theo dữ liệu server. Chỉ mang giao diện và luật thích hợp từ live, không dùng luồng ghi điểm local của bản livestream.

## Vận hành

- Mã server nằm ở `Tools/ExpeditionEvent`. Sao lưu và kiểm thử bản nguồn đang chạy trước khi dùng `install_event.py` để chèn các điểm nối. Chép `expedition_event.py` cạnh `expedition_world.py` trước khi khởi động dịch vụ.
- Người vận hành ghi nguyên tử một file `expedition-event-command.json` cạnh `server.py`. Gửi `{"action":"prepare"}` để tập kết, sau đó `{"action":"start"}` để bắt đầu. `{"action":"cancel"}` kết thúc thủ công. Server tiêu thụ file một lần. Không tự mở sự kiện khi triển khai.
- Trận đang chạy nằm trong bộ nhớ, nên khởi động lại dịch vụ sẽ kết thúc trận. Kết quả của trận đã chốt nằm trong `expedition-event-last-result.json`. BXH cuối hiện 30 giây rồi ẩn.
