# Túi đồ và nâng cấp

- `MobileGameMenus.NativeInventory.cs` bind lưới scene. Túi đồ có 64 ô mỗi trang. Chọn ô sẽ cập nhật mô tả dưới lưới và mở menu thao tác gần ô. Chỉ mở hộp nhập số lượng khi chọn Mở nhiều. Bỏ đi là thao tác xóa vật phẩm.
- Sáu ô trang bị có 10 bậc. Chất lượng hình ảnh dùng 7 sprite nền do `MobileGameMenus.Rarity.cs` ánh xạ từ bậc. Xem cùng cấu hình khi đổi nền cho túi, trang bị đang mặc và huyền tinh.
- Server xử lý `/api/bag/...` và `/api/equipment/...` qua `server.py`, `armor.py`, `gems.py`. Ghép trang bị lấy 4 món chưa mặc cùng bậc, có thể khác loại, sinh 1 món bậc kế; bậc 10 là trần. Ghép nhiều gửi số lượt, server xử lý đến khi hết nguyên liệu. Huyền tinh có luật nguyên liệu riêng trong `gems.py`.
- Cường hóa tiêu thụ đá và gắn cấp vào **ô trang bị**, nên ô trống vẫn có cấp và hiệu ứng. Nâng sao dùng logic `upgrade_gear`, hiển thị tối đa 10 sao, 5 vàng rồi 5 tím. Huyền Tinh Trận có túi lọc huyền tinh và thao tác Khảm/Ghép/Bỏ đi.
- Giao dịch dùng journal/request ID và biên nhận server khi route hỗ trợ. Xem `MobileRequestJournal`, `server_safety.py` và mục an toàn giao dịch trước khi sửa retry hoặc cấp vật phẩm.
