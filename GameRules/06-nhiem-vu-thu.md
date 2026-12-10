# Nhiệm vụ, phần thưởng và Hộp Thư

- `SectWebsite/quests.json` là catalog. `quest_catalog.py` kiểm tra schema, lịch hoạt động, điều kiện, mã nhận và phần thưởng. Có thể thay catalog trên server để thêm nhiệm vụ. Client lấy danh sách trong dữ liệu túi, dùng `MobileQuestBoard` để hiển thị danh sách và chi tiết.
- Nhiệm vụ Tải game dựa vào dấu đăng nhập từ Android/iOS. Thưởng 1 Hộp cánh và 10 đan tu vi 10 giờ theo catalog. Các điều kiện khác lấy liên kết, lực chiến, cảnh giới, Hồn Triều, Lôi Đài hoặc Sư Đồ từ server.
- Nhận thưởng qua `POST /api/bag/claim/{key}`. Server kiểm tra đã nhận, điều kiện và thời hạn trước khi cấp. UI ưu tiên nhiệm vụ hoàn thành chưa nhận, rồi đang làm, cuối là đã nhận với tên gạch ngang.
- Hộp thư chạy `MobileGameMenus.Mail.cs` và `mail_store.py`. `GET /api/mail` tải hộp thư; route POST có đọc, nhận, xóa và thao tác hàng loạt tương ứng. Vật phẩm đính kèm áp dụng nền phẩm chất. Thử cả thư chưa đọc, quà đã nhận và thao tác lặp.
