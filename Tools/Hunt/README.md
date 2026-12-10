# Săn Tìm Yêu Thú

- Scene: `Assets/Scenes/SanTimYeuThu.unity`.
- F9: mở từ Linh Khê hoặc Huyết Khê. F8: trở về scene đang mở trước đó.
- Bấm các phím mũi tên để dịch camera; sau vài giây camera tiếp tục theo dõi tu sĩ.
- Đội hình tự lấy top 16 lực chiến mỗi tông, kèm đồ đệ đã xác nhận. Không nhận đăng ký bằng bình luận. Cùng tông ghép cặp, khác tông tính độc lập.
- Mỗi tu sĩ sinh một tuyến riêng gồm 6–11 đoạn, độ dài 12–29 đơn vị, góc rẽ biến thiên tối đa 75 độ mỗi đoạn; tới biên thì đổi hướng. Hết tuyến tự sinh tuyến tiếp theo.
- Chỉ tìm yêu thú trong hành lang rộng 10 đơn vị mỗi phía tuyến và cách tu sĩ tối đa 30 đơn vị; đánh xong quay lại tiến trình tuyến.
- Kế thừa map Zoo: rừng, đồng bằng, sông, bờ cát, biển, núi, cây và shader cỏ/nước/sương.
- Tu sĩ tử trận không hồi sinh, tên trên bảng tên/BXH chuyển xám. Đồ đệ còn sống vẫn tiếp tục săn và cộng điểm cho cả cặp.
- Mỗi yêu thú có điểm hữu hạn. Điểm chia theo sát thương thực gây, không tính sát thương vượt HP; làm tròn bảo toàn tổng điểm. Có top 10 theo điểm, số lần kết liễu là tiêu chí phụ.
- Điểm được ghi cục bộ theo phiên và đồng bộ `/hunt/sync`; gửi lại bản lưu không cộng điểm trùng. Các lượt chạy kiểm tra được tách khỏi phiên chơi và không gửi điểm lên server.

## Cấp yêu thú và điểm cấu hình

| Tu vi | Điểm thường | Điểm Vương thú |
|---|---:|---:|
| Thiên Nhân | 10 | 50 |
| Bán Thần | 30 | 150 |
| Thiên Tôn | 90 | 450 |
| Thái Cổ | 270 | 1.350 |
| Chúa Tể | 810 | 4.050 |
| Vĩnh Hằng | 2.430 | 12.150 |

Các con số và phân bố yêu thú là cấu hình phục vụ game, không phải bảng cấp bậc chính thức của truyện. Vương thú là biến thể huyết mạch hiếm, không thay thế cảnh giới tu vi.

## Đối chiếu truyện

Bản dịch được cấp phép của Nhất Niệm Vĩnh Hằng phân biệt phẩm chất huyết mạch với cảnh giới. Chương 138 nhắc tới huyết mạch bậc sáu của Thiết Đản; chương 356 mô tả Vương thú kết đan. Vì vậy không gán cứng mọi Vương thú vào một cảnh giới nhất định.

- https://www.wuxiaworld.com/novel/a-will-eternal/awe-chapter-138
- https://www.wuxiaworld.com/novel/a-will-eternal/awe-chapter-356

## Kiểm tra

- `CultivationHuntRules`: điều kiện vào, điểm theo cấp, chia điểm theo đóng góp.
- `CultivationServer/test_hunt_storage.py`: xác thực người chơi, gửi trùng, cạnh tranh cập nhật và bảo toàn điểm.
- `CultivationHuntSmoke.Run`: chạy scene, kiểm tra đội hình, chuyển động và tuyến, xuất ảnh dọc 1080×1920.

## Sprite yêu thú

10 loài, mỗi loài 4 dạng Bán Thần → Thiên Tôn → Thái Cổ → Chúa Tể (40 sprite). Mỗi PNG trong `Assets/Resources/Cultivation/Hunt/Beasts` gồm 4 ô: trên trái Bán Thần, trên phải Thiên Tôn, dưới trái Thái Cổ, dưới phải Chúa Tể. Importer tự tách 4 sprite tên hậu tố `_5` đến `_8`, không nén, giữ alpha. Có thể chạy menu `Cultivation/Import Hunt Beast Sprites` để nhập lại.

Hiện sự kiện sinh yêu thú trong bốn cảnh giới này; các bậc khác trong bảng điểm chỉ để dành cho mở rộng.

- Vùng khởi đầu bảo hộ trên thảo nguyên (35,85), bán kính 9. Khi khai cuộc tu sĩ rải đến vùng ít yêu thú.
- Đường AI không hiển thị nét vẽ. Tu sĩ có bảng tên; yêu thú hiện tên và tiểu cảnh giới trên thanh máu.
- Bình luận bxh mở khung xếp hạng diệt yêu thú trong 5 giây; qua hoặc quà mở bảng quà trong 5 giây. Hai bảng ẩn mặc định.

- Khi khai cuộc, sinh yêu thú trước rồi chọn điểm rải tu sĩ từ 64 ứng viên, ưu tiên vùng ít quái trong bán kính 16–28 đơn vị. Giới hạn 4 yêu thú đồng thời bám tấn công mỗi tu sĩ.

- Tu sĩ khác tông môn tự giao chiến nếu gặp nhau trong bán kính 12 đơn vị; dùng chung 3 kỹ năng, hồi chiêu 15 giây và đòn đánh thường. Cùng tông và người trong vùng bảo hộ không nhận sát thương PvP. Hạ người chơi không cộng điểm yêu thú, không rơi đồ; hồi sinh sau 30 giây. Tổng yêu thú và tu sĩ đang bám đánh một người tối đa 4.

- Vòng bo thu mỗi 5 phút còn 70% bán kính (chuyển tiếp 30 giây), bán kính cuối 22. Tu sĩ ngoài bo mất 5% HP tối đa mỗi giây; yêu thú ngoài bo bị loại không rơi quà và không hồi sinh.
- Hòm rơi theo cảnh giới: Bán Thần 40%, Thiên Tôn 50%, Thái Cổ 60%, Chúa Tể 70%. Khi rơi, chia đều hòm trang bị bậc 1–3. Chỉ ghi vào nhật ký local chờ chủ phòng yêu cầu phát, không tự cấp vào túi đồ hoặc gửi thư. Quà trực tiếp 20% vẫn giữ.

## Quy tắc hiện hành
- Scene thật: Assets/Scenes/YeuThuBaoDong.unity, khai cuộc 21:00 ngày 16/11/2026 (UTC+7). Không bấm Enter để bắt đầu sớm.
- Scene test: Assets/Scenes/YeuThuBaoDongTest.unity; F9 trong Editor mở scene test. Bản build mở scene thật, hoặc thêm -huntTest để thử. Scene cũ SanTimYeuThu cũng là test.
- Cặp sư đồ cùng tông có chung mục tiêu/điểm; đồ đệ có nhãn Đệ tử của [sư phụ]. Nếu sư phụ chết, đồ đệ tiếp tục độc lập nhưng vẫn giữ điểm chung của cặp.
- Hạ cả đội mới cướp 10% điểm, làm tròn lên, trừ đội thua và cộng đội kết liễu đúng một lần.
- Bo thu mỗi 5 phút trong 30 giây. Tu sĩ phản ứng ngay, kể cả đang niệm chiêu, chạy vào bán kính cuối đợt có biên an toàn 8 đơn vị và dừng đánh đến khi bo dừng.
- Chiến lợi phẩm nằm trong pendingLoot của hunt-session.json hoặc hunt-test-session.json và nhật ký yeu-thu-bao-dong[-test]-loot.txt tại Application.persistentDataPath.
- Lượt mới xóa các file nhật ký/số liệu sự kiện cũ; không xóa dữ liệu nhân vật tu luyện. Hòm của đồ đệ cùng đội ghi người nhận là sư phụ. Mọi vật phẩm ở trạng thái pending.
- Server mặc định test khi thiếu mode. Test không ghi kết quả/trao thưởng. Live chỉ lưu điểm và số lần hạ quái, KHÔNG tự gửi thư/cấp vật phẩm; chỉ phát khi chủ phòng yêu cầu.
