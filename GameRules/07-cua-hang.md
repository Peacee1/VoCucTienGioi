# Cửa hàng và tiền tệ

- `MobileGameMenus.Shop.cs` bind scene Cửa Hàng. Có bốn tab Tiền đồng, Linh thạch, Cống hiến, Vinh dự. **Hiện chỉ Tiền đồng có dữ liệu mua bán**; ba tab kia hiển thị Chưa mở.
- `GET /api/shop` trả ví, giá, số lượt còn và mốc làm mới. `POST /api/shop/buy` gửi sản phẩm, số lượng và mã giao dịch. `SectWebsite/shop.py` kiểm tra ví, giới hạn và biên nhận trong giao dịch SQLite rồi cộng vật phẩm.
- Catalog hiện có đan 10 giờ, đan 20 giờ và Thẻ Chuyển Tông Môn. Hạn mức 10 cho mỗi sản phẩm mỗi tuần, tính lại từ thứ Hai 00:00 giờ Việt Nam. Giá lấy từ `shop.py`, không ghi cứng tại UI.
- Khi sửa, kiểm tra mua đủ tiền, thiếu tiền, hết hạn mức và gửi lại mã giao dịch. Thao tác chuyển tông nằm ở `sect_transfer_card.py`.

### Hồ câu và đổi tiền đồng

- Cần Gỗ mặc định. Shop Tiền đồng bán lần lượt Cần Thanh Trúc (150.000), Cần Hàn Ngọc (400.000), Cần Tử Lôi (900.000) và Cần Thiên Long (1.800.000). Cấp cần lưu vĩnh viễn theo nhân vật và tự trang bị.
- Shop Linh thạch đổi 5 / 10 / 20 linh thạch lấy 500.000 / 1.200.000 / 3.000.000 tiền đồng tương ứng, cộng trực tiếp vào ví. Các gói đổi tiền không có hạn mức tuần.
- Server xác nhận lượt thả và giật tại `/api/mobile/pond`. Cần gỗ có tỉ lệ cá I–IV là 65/20/10/5. Cả năm cấp cần đều chờ ngẫu nhiên 60–120 giây như bản live. Tỉ lệ cá I–IV theo phần trăm cho cần II là 57/23/13/7, cần III là 50/26/15/9, cần IV là 43/28/18/11 và cần V là 36/31/20/13. Thưởng theo bản live là 1/5/10/24 giờ tu vi. Gửi lại kết quả cùng lượt không cộng hai lần.
