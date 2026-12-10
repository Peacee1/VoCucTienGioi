# Tài khoản và vào game

- Bản mobile mới lưu một Device ID cho mỗi bản cài. Đăng nhập thành công sẽ thay phiên mobile cũ của cùng tài khoản; phiên web vẫn riêng. Khi mở lại, `/api/mobile/device` kiểm tra phiên và Device ID trước khi vào game. WebSocket Lịch Luyện kiểm tra phiên định kỳ để ngắt máy cũ.

- Unity mở `MobileEntry.unity`. `MobileEntry` bind form đã lưu trong scene, khôi phục session cookie từ PlayerPrefs, gọi `GET /api/me` để kiểm tra tài khoản và liên kết.
- `POST /api/login`, `/api/register` và `/api/logout` do `SectWebsite/server.py` xử lý. Tài khoản web và nhân vật game nối qua `character_accounts`. Tên đăng nhập và tên nhân vật có thể khác nhau. Dùng kết quả từ server để phân biệt phiên hết hạn, tài khoản chưa liên kết và lỗi mạng.
- Khi có nhân vật, `GET /api/mobile/character` trả hồ sơ cho mobile. Bản Android/iOS báo `POST /api/mobile/app-login` để ghi dấu cho nhiệm vụ Tải game. Sau khi `MobileDownloadArt.Prepare` hoàn tất, Unity chuyển sang `KhuTapDich.unity`. Addressables cung cấp cánh và tọa kỵ. Android có luồng Play Asset Delivery.
- Điểm sửa: `MobileEntry.cs`, `MobileDownloadArt.cs`, scene Entry và các route trên. Xác minh đăng nhập mới, mở lại với phiên đã lưu, tải art thất bại và đăng xuất. Không đưa cookie hoặc khóa ký vào rule.
