# Đồng bộ Linh Khê và Huyết Khê

Server tu vi dùng SQLite riêng trên AWS. Hai máy dùng cùng bản build và cùng cấu hình HTTPS.

- Máy Linh Khê mở game bình thường. Máy Huyết Khê mở file EXE với tham số `--huyet-khe`.
- Sao chép riêng file `cultivation-server.json` từ thư mục dữ liệu của Linh Khê sang cùng vị trí trên máy Huyết Khê. Trên Windows, thư mục mặc định là `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Linh Khe Tong`.
- File cấu hình chứa token truy cập. Gửi qua kênh riêng, không đưa vào bản build, Git hoặc chat công khai.
- Mỗi tông dùng một bản lưu riêng. Khi tài khoản Linh Khê vào Huyết Khê, server chuyển tu vi đã đồng bộ, ghi lại chức vụ cũ và loại tài khoản khỏi Linh Khê. Unity đồng bộ khoảng mỗi 5 giây.
