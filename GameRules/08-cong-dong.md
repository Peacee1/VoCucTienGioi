# Chat, Sư Đồ và Tông Môn

- `MobileChatPreview` hiển thị chat ở động tu luyện. Hai endpoint `/api/mobile/chat/world` và `/api/mobile/chat/sect` đọc/gửi tin. Server xác định phòng Tông môn từ hồ sơ của người gửi. Chuỗi tin nhắn rỗng hiển thị “Hãy chat gì đó đi”. Giữ chat dưới các panel để không chặn thao tác.
- `MobileGameMenus.Mentorship.cs` chạy màn Sư Đồ. GET `/api/mentorship` lấy sư phụ, đệ tử, lời mời và thưởng; POST gửi yêu cầu, chấp nhận, từ chối, hủy, rời hoặc giải trừ. `mentorship.py` quản lý tối đa 1 sư phụ và 1 đệ tử trên mỗi tài khoản đã liên kết, ghi quan hệ bằng giao dịch server.
- Mỗi quan hệ cùng tông cộng 10% EXP, tối đa 20%. Server tính trạng thái và hệ số. Xem `mentorship.py` và `offline_training.py` khi sửa.
- Xây dựng công trình chung của Tông Môn đang được đánh dấu phát triển. Web và TikTok Live là các phần riêng. Khi sửa tính năng dùng chung, xác định dịch vụ giữ dữ liệu trước khi thay client.

## Vườn Linh Thực

Tông Môn → Vườn → Xem vườn mở scene VuonLinhThuc. Mỗi tu sĩ có 6 luống riêng. Chạm luống để gieo hạt hoặc thu hoạch. Có thể nhập ID để thăm vườn mọi tông và cướp trực tiếp cây đã chín của tu sĩ khác tông. Server xử lý thu hoạch và cướp trong cùng giao dịch với túi đồ. Quay lại mở đúng tab Vườn. Năm mẫu cây dùng prefab 3D, nền, luống và cành chuyển động dùng sprite 2D.
