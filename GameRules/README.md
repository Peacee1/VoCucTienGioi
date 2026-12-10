# Rule module Vô Cực Tiên Giới

Đọc file tương ứng với tính năng đang sửa. Các file mô tả mã nguồn hiện tại của bản mobile, gồm cả phần còn giới hạn. [Game Rules chung](../GAME_RULES.md) ghi chuẩn art, UI scene, tài nguyên, build và quy tắc triển khai.

- [01 · Tài khoản và vào game](01-tai-khoan.md)
- [02 · Tu luyện, EXP và lực chiến](02-tu-luyen.md)
- [03 · Nhân vật và ngoại hình](03-nhan-vat.md)
- [04 · Túi đồ và nâng cấp](04-vat-pham.md)
- [05 · Lịch Luyện và chiến đấu](05-lich-luyen.md)
- [06 · Nhiệm vụ, phần thưởng và Hộp Thư](06-nhiem-vu-thu.md)
- [07 · Cửa hàng và tiền tệ](07-cua-hang.md)
- [08 · Chat, Sư Đồ và Tông Môn](08-cong-dong.md)

## Vị trí mã nguồn

- Project Unity ở `C:/Users/Admin/Ghep doi tik tok`. Tên file C# trong các rule nằm dưới `Assets/Cultivation/Scripts`, scene mobile nằm dưới `Assets/Scenes/Mobile`.
- Server web/API và Lịch Luyện ở `C:/Users/Admin/Downloads/Peacee1 Coop/SectWebsite`. Dịch vụ dữ liệu nhân vật ở thư mục cùng cấp `CultivationServer`. Ưu tiên file chính, vì các thư mục server có nhiều bản sao lưu mang hậu tố.
- Cập nhật rule của module khi đổi luồng hoặc thông số. Trước khi triển khai, kiểm tra bản server đang chạy và bản client cần cập nhật; mã trong workspace có thể mới hơn bản phát hành.
