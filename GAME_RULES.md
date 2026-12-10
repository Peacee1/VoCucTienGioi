# Game Rules — Tu Tiên Online

## Tra cứu module bản mobile

Khi mở chat mới để sửa game, đọc [mục lục rule module](GameRules/README.md) rồi mở rule của phần đang làm. Mỗi file ghi luồng hiện tại, nơi giữ dữ liệu và các file cần xem khi sửa.



## Cấu trúc server Tu Tiên Online

Đối chiếu trực tiếp qua SSH ngày 28/11/2026 (giờ Việt Nam). Cả hai dịch vụ systemd bên dưới đều đang chạy tại thời điểm kiểm tra.

| Dịch vụ | Thư mục làm việc | Thành phần chính |
| --- | --- | --- |
| `sect-website.service` | `/home/ec2-user/sect-website` | `server.py` phục vụ web và API game. `accounts.sqlite3` là cơ sở dữ liệu tài khoản của dịch vụ. |
| `cultivation-progress.service` | `/home/ec2-user/cultivation-server` | `server.py` xử lý đồng bộ tiến độ. Thư mục có `progress.sqlite3`, `offline_training.py`, `arena_storage.py`, `hunt_storage.py` và `donation_log.py`. |

- **Tài khoản và gameplay:** API web/mobile cung cấp hồ sơ nhân vật, túi đồ, trang bị, cửa hàng, hộp thư, Sư Đồ và chat thế giới, tông môn, riêng. Xem `armor.py`, `gems.py`, `equipment_stats.py`, `shop.py`, `mail_store.py` và `mentorship.py` trong thư mục web. Cống hiến và rương tông môn có module `mobile_sect_contribution.py` và `sect_chest.py`.
- **Lịch Luyện:** `expedition_world.py` xử lý trạng thái và đòn đánh. `expedition_realtime.py` phục vụ kết nối thời gian thực. `expedition_event.py` chứa logic sự kiện. API HTTP có `/api/mobile/expedition/state` và `/api/mobile/expedition/attack`.
- **Nhiệm vụ và ảnh:** `quests.json` là danh mục nhiệm vụ, `quest_catalog.py` xử lý danh mục. Thư mục web có `portraits/` và `quest-assets/`.
- **Tu luyện offline:** Cả hai dịch vụ đều có `offline_training.py`. Khi sửa công thức, đối chiếu hai bản và các điểm gọi trong từng `server.py`.


## Phong cách hình ảnh chính thức



**Tiên Hiệp Manhua 2D — nét viền mảnh, mảng màu rõ.**



Ảnh chuẩn: [Cultivation Manhua Style](<C:/Users/Admin/Ghep doi tik tok/Assets/Resources/Shared/StyleReferences/Cultivation-Manhua-Style.png>).



Áp dụng phong cách minh họa tiên hiệp 2D theo manhua/anime trong ảnh chuẩn cho sprite, nhân vật, bối cảnh, vật phẩm, UI, hiệu ứng và video mới hoặc được chỉnh sửa của Unity, bản mobile và website. Giữ cùng một ngôn ngữ hình ảnh giữa các nền tảng. Tài nguyên hiện có chỉ được chỉnh theo chuẩn này khi thực hiện công việc liên quan; không tự động thay toàn bộ tài nguyên cũ.



### Nhân vật

- Nét viền tối, mảnh và sạch; hình dáng thanh thoát theo manhua/anime, tỷ lệ cơ thể rõ ràng.

- Màu tô mượt, mảng sáng tối phân tách rõ theo cel shading; không phủ vân ảnh chụp, hạt chất liệu hoặc nét cọ sơn dầu dày.

- Trang phục nhiều lớp, dáng người và động tác dễ đọc ở kích thước gameplay.

- Tư thế, góc nhìn, tỷ lệ và hướng ánh sáng thống nhất trong cùng bộ sprite.



### Bối cảnh

- Minh họa 2D với đường nét rõ, mảng màu sạch và bóng đổ đơn giản; cây, đá, công trình và mặt đất dùng cùng cách vẽ.

- Xanh ngọc, xanh lá xám dịu và các màu tự nhiên tiết chế làm nền; tạo chiều sâu bằng nhiều lớp cảnh, tương phản giảm dần và sương nhẹ.

- Nền dịu để nổi nhân vật. Texture ghép phải liền mạch; không dùng ảnh chụp mặt cỏ, vân đá chân thực hoặc bề mặt nhiễu hạt.



### Giao diện

- Nền xanh đen, khung kim loại vàng cổ, họa tiết mây và linh khí.

- Các nút trong cùng nhóm dùng chung kiểu viền, kích thước, tỷ lệ và phông chữ hỗ trợ đầy đủ tiếng Việt.

- Trước khi gen UI, đo vùng đặt sprite trong scene hoặc prefab và xác định tỷ lệ rộng : cao cho từng asset. Gen theo tỷ lệ đó, tính theo vùng hình thực tế sau khi cắt lề trong suốt.
- Khi lắp vào scene, giữ nguyên tỷ lệ sprite gốc. Dùng `Preserve Aspect` hoặc tính một chiều từ chiều còn lại theo tỷ lệ gốc. Nếu panel cần dài hoặc rộng hơn, chỉ kéo giãn phần nền có thể co giãn. Giữ nguyên tỷ lệ của tiêu đề, chữ và họa tiết. Căn chữ theo vùng hiển thị thực tế và kiểm tra trong Play Mode.
- Với chữ UGUI trên mobile, ưu tiên `MobileSharpText` cho nhãn trong scene và nhãn tạo lúc chạy, nhất là dưới HUD hoặc panel có scale. Với ô nhập, kiểm tra riêng chữ nhập và placeholder theo cơ chế mật độ chữ của dự án.
- Sau khi thêm UI, rà cả scene, prefab và các hàm tạo nhãn lúc chạy. Kiểm tra ở kích thước sử dụng thực tế trong Play Mode, gồm dấu tiếng Việt, chữ nhỏ và trạng thái nút. Giữ viền chữ đủ mỏng để nét chữ không dính vào nhau.

- Bố cục desktop và mobile phải dễ đọc, dễ bấm, không chồng lấn.



### Màu tông môn

- Linh Khê: xanh biển, linh khí thanh khiết.

- Huyết Khê: đỏ thẫm, huyết khí.

- Đan Khê: xanh ngọc, luyện đan.

- Vàng cổ là màu chung kết nối ba tông.



### Hiệu ứng và kỹ năng

- Linh khí phát sáng mềm, màu trong và đường chuyển động rõ; chuyển động có lực, tâm chiêu dễ nhận diện.

- Hạn chế ánh sáng trắng chói và lớp hiệu ứng che khuất nhân vật, tên hoặc thanh máu.

- Màu hiệu ứng và hình ảnh giới thiệu kỹ năng phải thống nhất với tông môn và hiệu ứng gameplay.



### Vật phẩm

- Sprite minh họa 2D có viền mảnh, mảng màu và bóng đổ rõ; cùng góc nhìn và hướng ánh sáng trong một bộ.

- Bậc cao tăng độ tinh xảo nhưng giữ hình dáng cơ bản để nhận diện loại vật phẩm.

- Các biến thể cùng bộ phải đồng nhất kích thước biểu kiến, tâm, hướng xoay và khoảng đệm; không cắt mất viền.



### Nguyên tắc tổng thể

**Đường nét sạch, mảng màu rõ, linh khí mềm; hoa lệ vừa đủ và dễ đọc trong gameplay.**



Không dùng ảnh người thật, texture chụp ảnh, vân đá chân thực, nét cọ sơn dầu dày, chibi hoặc hình ảnh render 3D. Giữ khung UI vàng cổ trên nền xanh đen và màu nhận diện của ba tông môn; màu nền xanh ngọc dịu không thay thế màu riêng của từng tông.



Khi tạo hoặc chỉnh tài nguyên mới, ưu tiên sự đồng bộ với bộ chuẩn này và các sprite cùng nhóm đã được duyệt.





## Lôi Đài Chiến



### Thể lệ công khai

- Chọn tối đa 32 tu sĩ đứng đầu BXH lực chiến toàn server tại thời điểm chốt danh sách, gồm Linh Khê, Huyết Khê và Đan Khê; không chia suất theo tông môn hay chức vụ. Loại nhân vật mô phỏng.

- Thi đấu loại trực tiếp lúc 21:00 thứ Bảy hằng tuần. Người thắng đi tiếp; hai người thua bán kết tranh hạng ba. Chung kết diễn ra trước trận tranh hạng ba.

- Lịch đấu được chốt và lưu khi lập giải; không tự xáo lại khi mở lại giải.

- Phần thưởng giữ nguyên cấu hình hiện hành.



### Quy tắc vận hành nội bộ — không đưa vào thể lệ công khai

- Sau khi chọn top 32 theo LC, xếp hạt giống theo cảnh giới, tiểu cảnh giới, tiến độ tu vi, rồi LC; dùng tài khoản làm khóa phụ khi hòa hoàn toàn.

- Tách top 2 đến chung kết, top 4 đến bán kết, top 8 đến tứ kết nếu họ đều thắng. Không thay kết quả trận đấu để ép hạt giống đi tiếp.

- Không công bố cơ chế ưu tiên cảnh giới hoặc mô tả ghép cặp là ngẫu nhiên.

- Màu tên theo tông môn thực: Huyết Khê đỏ, Linh Khê xanh biển, Đan Khê xanh lá; độc lập với nhánh đấu.



## Cấu trúc tài nguyên bắt buộc — áp dụng từ 22/11/2026

Tài nguyên do game tạo/quản lý phải nằm trong `Assets/Resources`. Không tạo lại thư mục `Assets/Art` hoặc `Assets/Cultivation/Art`. Không đặt tài nguyên mới lẫn trong thư mục mã nguồn.

```text
Assets/
  Resources/
    Canh/                    # Sprites/, Prefabs/, Shaders/, Data/; 25 sprite tải riêng bằng Addressables
    LinhCan/                 # Sprites/, Materials/, Shaders/, Data/
    MonKhach/                # Prefabs/, Sprites/, Animations/, Meshes/, Materials/, Shaders/, Data/
    LinhThu/                 # Prefabs/, Sprites/, Materials/, Shaders/, Data/
    Mobile/
      Entry/                 # Đăng nhập, loading, avatar, nhân vật app đang dùng
      UI/                    # Inventory/, MenuIcons/, Portraits/ và UI của app
      Courtyard/             # Hang động, nền, shader, material, mesh sân tu luyện
      Characters/            # LinhKhe/, HuyetKhe/, DanKhe/; không thêm Approval/Approved
      SourceAssets/UI/       # Bản nguồn UI, mẫu thiết kế cũ
    Web/
      Portraits/             # Nguồn sprite phục vụ website
      SourceAssets/          # Nguồn thiết kế website
    LiveStream/
      Zoo/                   # Tài nguyên riêng cho livestream Zoo
      Cultivation/           # Hunt/, Desert/, Quiz/, Countdown/ chỉ dùng livestream
    Shared/
      Cultivation/           # Nhân vật, kỹ năng, đồ, âm thanh, font dùng chung; LegacyAudio/ giữ âm thanh cũ
      StyleReferences/       # Ảnh chuẩn art style
  Scenes/Mobile/             # MobileEntry.unity, KhuTapDich.unity
  Scenes/LiveStream/         # Scene tu luyện, lôi đài, yêu thú, trường thành, v.v.
  Cultivation/Scripts/       # Mã gameplay và kết nối, không chứa ảnh nguồn
  Cultivation/Editor/        # Công cụ biên tập gameplay
  Editor/                    # Công cụ biên tập scene/UI
  StreamingAssets/           # Video/stream cần truy cập file trực tiếp
```

- Với tính năng mới hoặc đang tái cấu trúc, gom toàn bộ tài nguyên riêng vào `Assets/Resources/<TenTinhNang>/`, rồi chia theo loại như `Prefabs`, `Sprites`, `Materials`, `Shaders`, `Data`, `Audio`. Đây là gốc tải trực tiếp, ví dụ `LinhThu/Prefabs/ThietDan/ThietDanRig`. Mã C#, scene, tài nguyên dùng chung và gói bên thứ ba theo các thư mục chuyên dụng bên dưới.
- Mobile chỉ dùng riêng app → `Mobile`; chỉ website → `Web`; chỉ chương trình livestream → `LiveStream`. Dùng ở từ hai nền tảng trở lên → `Shared`, không nhân bản tùy tiện vào ba nhóm.
- Trong mỗi tính năng, chia tiếp `Characters`, `UI`, `Textures`, `Materials`, `Shaders`, `Audio`, `Prefabs` khi phát sinh; mỗi bộ nhân vật chia tông môn/cảnh giới/giới tính rõ ràng.
- Chuyển dần từng hệ thống. Trước khi di chuyển, tạo bản sao riêng ngoài project, gồm tài nguyên và .meta, scene, cấu hình, mã nạp liên quan và danh sách đường dẫn. Kiểm tra nội dung bản sao bằng SHA-256 trước khi sửa.
- Khi di chuyển tài nguyên Unity phải chuyển cả file `.meta`, giữ GUID, cập nhật mọi `Resources.Load`, đường dẫn biên tập, đường dẫn xuất web và kiểm tra không có GUID mất/trùng.
- Khóa tải tài nguyên phải gồm nền tảng, ví dụ `Mobile/UI/Inventory/InventorySlot`, `Shared/Cultivation/Fonts/BeVietnamPro-SemiBold`, `LiveStream/Zoo/...`. Không dùng lại các gốc cũ `MobileUI/`, `MobileEntry/`, `Cultivation/`, `Zoo/`.
- `Web` là nguồn hình ảnh quản lý trong project. `SectWebsite/portraits` và `SectWebsite/artwork` là bản xuất phục vụ HTTP/deploy hiện hành; không di chuyển thư mục đang được server phục vụ. Xuất bản từ nguồn bằng `tools/export_web_resources.py`; không sửa riêng bản xuất rồi bỏ quên nguồn.
- Video dùng `VideoPlayer`/đường dẫn file vẫn ở `StreamingAssets`; không chuyển video vào Resources vì làm hỏng cách đọc file trên thiết bị. Gói bên thứ ba (`Hovl Studio`, `TextMesh Pro`) giữ nguyên cấu trúc để không làm hỏng cập nhật package.
- UI Túi Đồ phải được lưu thật trong scene `KhuTapDich.unity`: background, 64 ô, icon/stack, bộ lọc, nút Quay lại/Trước/Sau và popup có sẵn. Runtime chỉ gán dữ liệu, bind sự kiện, bật/tắt; không dựng lại lưới khi mở/lọc/chuyển trang.
- Nạp dữ liệu và hình ảnh túi đồ từ khi scene khởi tạo. Mở túi hiển thị cache ngay, thao tác thay đổi vật phẩm phải xác nhận với server rồi cập nhật cache; không gọi lại toàn bộ dữ liệu chỉ vì mở UI.
- Bản đồ di chuyển và bản sao mã nguồn trước đổi nằm trong `MigrationReports/2026-11-22-resource-layout/`.

- Túi Đồ dùng trực tiếp các đối tượng lưu trong `Scenes/Mobile/KhuTapDich.unity`.

- Không tạo tầng `Approval`, `Approved`, `Final` hoặc lặp lại tên loại tài nguyên. Ví dụ chuẩn: `Mobile/Characters/LinhKhe/LinhKhe-Male-LuyenKhi.png`; thông tin đã duyệt ghi trong ghi chú, không đưa vào đường dẫn.

- `Mobile/Entry` chỉ chứa UI đăng nhập/loading. Không đặt `Character` hoặc `Characters` tại đây; toàn bộ sprite nhân vật app dùng duy nhất `Mobile/Characters/<TongMon>/`.

- Khi chỉnh UI Túi Đồ, mở `Scenes/Mobile/KhuTapDich.unity` → `Inventory Scene UI/Inventory Scene Panel/Inventory Layout`. Panel đã có sẵn trong scene; chọn trang ở cửa sổ chỉnh UI để hiện khi chưa Play. Runtime chỉ bật/tắt. Menu `Tu Tien Online > Mobile > Mở Túi Đồ trong Scene` chọn thẳng giao diện này.


## UI mobile phải chỉnh trực tiếp trong Scene

- Toàn bộ màn hình và popup dùng UI được lưu sẵn trong `.unity`. Không gọi `new GameObject`, `Instantiate`, `Destroy` để tạo lại bố cục khi mở trang, chuyển tab, đăng nhập/đăng ký hoặc cập nhật dữ liệu.
- `Scenes/Mobile/KhuTapDich.unity`: `Mobile Home UI` chứa taskbar; `Mobile Menus UI` chứa Character, Equipment, Wings, Mounts, Relics, Titles, Outfits, Skills, Enhancement, Sect, Crystals; `Inventory Scene UI` chứa túi đồ và popup; `Focus Return` chứa nút trở về camera.
- `Scenes/Mobile/MobileEntry.unity`: Loading, Login Form, Register Form và Signed In đều có sẵn, runtime chỉ bật/tắt.
- Xem và sửa UI khi chưa Play: menu `Tu Tien Online > Mobile > Chỉnh toàn bộ UI trong Scene`. Chọn trang hoặc popup rồi chỉnh trong Hierarchy/Inspector. Công cụ này bật đúng các đối tượng scene, không tạo bản xem thử khác.
- Runtime chỉ bind dữ liệu/sự kiện, đổi sprite/nội dung/trạng thái, cập nhật thanh tiến trình và bật/tắt đối tượng. Không ghi đè vị trí/kích thước của nút, chữ, icon, khung do người dùng đã chỉnh trong scene. Script `MobileUILayout` chỉ căn tỷ lệ khung gốc 430×932 và dùng cùng phép tính trong Edit mode/Play mode.
- Danh sách dài dùng các hàng có sẵn và phân trang, không thêm UI hàng bằng script. Cập nhật server không được dựng lại hierarchy.
- Taskbar dùng `Mobile/UI/Taskbar/Taskbar-Background.png`, sprite cắt đúng vùng khung (không lấy khoảng trống lớn ngoài ảnh), `Image Type = Sliced`, viền 9-slice giữ góc và hoa văn. Alpha nền mặc định 0,8; icon và chữ giữ alpha 1. Sáu icon và nhãn là các đối tượng con độc lập; kéo rộng taskbar chỉ giãn nền và vùng chia đều, không scale méo icon.
- Không dùng `MobileInventory.unity` phụ để nạp giao diện lúc mở túi nữa: bản chính đã nằm trực tiếp trong KhuTapDich. Các công cụ authoring chỉ chạy khi chủ động sửa bố cục; không tự ghi đè scene mỗi lần import hoặc Play.

- Mỗi `Taskbar/Task n/Icon Glow` là quầng sáng riêng nằm sau icon, shader `TuTien/Mobile/UI/IconGlow`; chỉnh trực tiếp `RawImage.Color` (RGB/A) và RectTransform trong scene. Không tạo các quầng sáng lại khi Play hoặc sửa code để đổi vị trí. Tiêu đề túi dùng sprite `Mobile/UI/Inventory/Header-TuiCanKhon` trong đối tượng `Header Tui Can Khon`.

- Text EXP bay lên trên app dùng màu theo tông tại thời điểm nhận EXP: Linh Khê xanh biển, Huyết Khê đỏ, Đan Khê xanh ngọc; giữ font thư pháp và viền đen, nhịp 2 giây và chuyển động/fade hiện hành.

- Bản mobile: danh hiệu đang mặc chỉ hiển thị trong tab Nhân Vật; không hiển thị trên đầu nhân vật ngoài sân tu luyện. Quy tắc này không thay đổi quyền sở hữu, chỉ số hoặc hiển thị livestream/web.

- Ngoài sân tu luyện mobile: giữ sprite nhân vật, pháp trận dưới chân và linh khí tu luyện theo màu tông môn; ẩn cánh, tọa kỵ, pháp bảo, vòng pháp tắc sau lưng và danh hiệu. Phụ kiện hiển thị trong tab Nhân Vật.

- Mỗi danh hiệu mobile là prefab riêng tại `Resources/Mobile/UI/Titles/<id>.prefab`, chứa sprite và toàn bộ FX con. `MobileTitlePrefabFx` chỉ animate các lớp có sẵn. Tab Nhân Vật giữ prefab instance dưới `Portrait stage/Equipped Title`; chỉ bật prefab của danh hiệu đang mặc. Sửa sprite/FX trong prefab để dùng thống nhất; không dựng FX lại bằng runtime script.

- Cánh ở tab Nhân Vật mobile vỗ 3D quanh trục Y tại gốc từng cánh, hai bên đối xứng; mặc định biên độ 16 độ và chu kỳ 2,4 giây. Không co giãn scaleX hoặc lắc phẳng trục Z để giả vỗ cánh. Chỉnh các thông số trên MobilePortraitMotion trong scene.

- `Inventory Layout/Item Actions` là menu lưu sẵn cạnh điểm bấm, tự đổi bên và nằm trong Screen.safeArea. Trang bị có Mặc/Ghép/Bỏ đi; huyền tinh có Khảm/Ghép/Bỏ đi; đồ tiêu hao có Mở/Mở nhiều/Bỏ đi. Bỏ đi gọi server xác nhận, không tự xóa vật phẩm ở client. Khi zoom nhân vật không hiện nút Trở về; chạm/click bất kỳ đâu thoát zoom.

- Menu vật phẩm ưu tiên bên phải, ngoài mép ô được chọn, mép trên ngang điểm bấm; thiếu chỗ mới đổi sang trái. Giữ khoảng đệm và kẹp Screen.safeArea, tránh che vật phẩm đang chọn.

## Nguồn build iOS mobile

- Kho mobile và bản iOS chỉ sử dụng hai scene MobileEntry và KhuTapDich.
- Không tải lên các thư mục Resources/LiveStream, Resources/Web, Scenes/LiveStream, Cultivation/Hunt và StreamingAssets/Cultivation từ kho mobile; giữ bản gốc trên máy.
- Giữ Resources/Shared và các lớp dữ liệu dùng chung cho nhân vật, vật phẩm, font, hiệu ứng. Không xóa các lớp dùng chung khi tách mobile.
- MobileIOSCloudBuild.PreExport loại phần Resources/StreamingAssets riêng Live và web khỏi bản build trên bản sao cloud, không di chuyển bản gốc local.


## Quy trình build iOS và TestFlight

- App: Vô Cực Tiên Giới; Bundle ID `vn.peacee1.vocuctiengioi`; Apple app ID `6837946158`. Cloud target: `VoCucTienGioi-iOS-TestFlight`, nhánh `/main`.
- Toàn bộ thông tin ký và file phát hành lưu ngoài project tại `C:/Users/Admin/.private/VoCucTienGioi-Build/`: `Signing` chứa chứng chỉ, private key, p12, profile và mật khẩu được Windows mã hóa; `AppStoreConnect` chứa API key, cấu hình và trạng thái upload; `Artifacts` chứa IPA. Thư mục chỉ cấp quyền cho tài khoản Windows hiện tại và SYSTEM. Không đưa file hay nội dung bí mật vào source control, Assets, log hoặc chat. Không lưu mật khẩu dạng văn bản thuần.
- Trước build: lưu scene và kiểm tra thay đổi, check in Assets/Packages/ProjectSettings cùng meta. Không đưa Library, server, dữ liệu người chơi, web và livestream vào kho mobile. IPA đã build không tự chứa các thay đổi local sau đó.
- Cloud Build: dùng macOS, Unity và Xcode tương thích cấu hình đã lưu; App Store distribution signing với p12 và provisioning profile khớp Bundle ID. Không bật development build hoặc debugging cho TestFlight.
- Pre-Export method: `MobileIOSCloudBuild.PreExport`. Biến môi trường: `TUTIEN_IOS_BUNDLE_ID`, `TUTIEN_APPLE_TEAM_ID`, `TUTIEN_IOS_BUILD_NUMBER`. Tăng build number cho mỗi bản upload mới; không tái dùng số đã được Apple nhận.
- Chỉ build hai scene theo thứ tự: `Assets/Scenes/Mobile/MobileEntry.unity`, `Assets/Scenes/Mobile/KhuTapDich.unity`.
- Chạy build, kiểm tra kết quả và tải IPA về Artifacts. Kiểm tra Bundle ID, phiên bản và build number trong IPA trước upload.
- Upload bằng App Store Connect API: tạo buildUpload, đặt chỗ buildUploadFile, gửi đủ các phần của IPA theo uploadOperations, xác nhận uploaded cùng checksum; theo dõi xử lý và lỗi của Apple. Lưu trạng thái ngoài project để tránh tạo upload trùng khi chạy lại. Chỉ báo hoàn tất khi Apple xác nhận; gửi file thành công chưa đồng nghĩa đã sẵn sàng TestFlight.
- Sau xử lý, chọn build trong TestFlight và hoàn tất thông tin mã hóa nếu Apple yêu cầu. Test ngoài nhóm cần beta review. Không tự công bố App Store hoặc thêm tester ngoài phạm vi yêu cầu.


## Giới hạn texture mobile

- Kiểm tra kích thước ảnh gốc trước khi đặt Max Size; không dùng 8K/16K cho ảnh gốc chỉ 1K–2K. Max Size là giới hạn import, không tự nâng độ phân giải ảnh.
- iOS dùng ASTC 4x4, quality 100 cho art mobile/dùng chung để giữ nét UI và alpha. Không thay ảnh gốc, GUID, sprite rect hoặc pivot khi tối ưu import.
- Background, nhân vật, panel lớn: tối đa 2048; nút, tiêu đề và khung HUD: tối đa 1024; ô đồ/rarity: tối đa 512. Luôn giới hạn tiếp theo kích thước gốc. Sprite sheet tính theo cả sheet, giữ tối đa 4096 khi cần; không áp kích thước một frame cho cả sheet.
- Chỉ áp giới hạn giảm độ phân giải qua override iOS; giữ thiết lập web/livestream riêng. Kiểm tra nét chữ, đường viền alpha và nhân vật khi focus trên thiết bị trước khi chốt bản phát hành.
- Báo cáo đợt rà 23/11/2026: Tools/TextureImportAudit-20261123.csv. Dung lượng IPA phải đo lại sau build; không suy dung lượng từ Max Size hoặc kích thước PNG nguồn.


## Tách project mobile và livestream/web — 23/11/2026

- Project mobile: C:/Users/Admin/Ghep doi tik tok. Project livestream/web: C:/Users/Admin/VoCucTienGioi-LiveWeb (Unity 6000.6.7f1).
- Đã chuyển nguyên thư mục cùng .meta: Assets/Resources/LiveStream, Assets/Resources/Web, Assets/Scenes/LiveStream, Assets/StreamingAssets/Cultivation. Không đưa lại các thư mục này vào mobile.
- Project mới có bản sao Resources/Shared, thư viện hiệu ứng, font, code và Packages/ProjectSettings để bảo toàn phụ thuộc; chưa nối Unity Cloud. Mobile giữ code còn dùng chéo, không xóa script chỉ vì tên có Live/Hunt khi chưa tách phụ thuộc lớp.
- Khi sửa tài nguyên dùng chung, cần chủ động đồng bộ file và .meta giữa hai project. Không sao chép Library/Temp hoặc khóa ký ứng dụng.
- Chi tiết số file và dung lượng chuyển: MIGRATION-20261123.json trong project livestream/web.

- Zoo Map và CultivationHunt cùng công cụ editor tạo/test map đã được đưa khỏi project mobile; bản nguyên vẹn nằm tại project livestream/web, bản chuyển gần nhất ở MigrationBackup-20261123. Mobile không còn gọi hotkey mở Hunt hoặc phụ thuộc lớp LiveZoo.


- Tài nguyên đóng gói sẵn của Cánh nằm trong Assets/Resources/Canh. Bộ Wing1.png–Wing25.png nằm trong Assets/MobileDownloadContent/Wings, tải qua Addressables với nhãn mobile-login-art và địa chỉ Wing1–Wing25. MobileDownloadArt ánh xạ khóa Mobile/Characters/Wings/ vào bộ tải này.
- Shared/Cultivation chỉ giữ danh hiệu/FX đi kèm, ngoại trang, font và tài nguyên mobile còn dùng (Equipment, Mounts, Artifacts cùng các banner đang được scene tham chiếu). Asset live cũ đã chuyển sang project LiveWeb/MigrationBackup-Shared-20261123; bản đầy đủ vẫn ở Assets của project LiveWeb. Không dùng Resources.LoadAll để tải toàn bộ Shared.


- Bộ trang bị manhua mới ngày 23/11/2026 gồm 110 mẫu nam/nữ và vũ khí 10 bậc, 3 hòm trang bị và đá cường hóa. Nguồn duy nhất tại Shared/Cultivation/Equipment; các icon dùng chung nguồn này, không nhân bản vào Mobile/UI/Portraits. Giữ .meta/GUID của nguồn chuẩn để bảo toàn liên kết scene. Style: viền mảnh sạch, cel shading, mảng màu rõ, nền trong suốt, không chất liệu ảnh chụp. Manifest và ảnh tổng hợp: Tools/Equipment-Manhua-20261123. Bản cũ sao lưu ngoài Assets tại Documents/VoCucTienGioi-ArtBackup.

- Chín thẻ tên kỹ năng của ba tông nằm tại Resources/Mobile/UI/Skills/Banners; Mobile/UI/Skills.json tham chiếu động bằng trường image. Khi dọn asset phải rà cả Resources.Load và tên image trong JSON, không chỉ GUID trong scene.

- Tiêu đề Danh Hiệu/Cánh/Pháp Bảo/Tọa Kỵ dùng sprite Header-DanhHieu/Canh/PhapBao/ToaKy trong Mobile/UI/Headers, lưu trực tiếp tại Layout/Title của từng trang. Căn theo vùng tiêu đề Túi Càn Khôn: x=108,y=-22,w=284,h=69 trên layout 430; fit vùng ảnh có alpha theo đúng tỷ lệ, không bóp hình.

- Tab Cánh dùng khung Mobile/UI/Wings/Wing-Card và các nửa cánh Wing Left/Wing Right có sẵn dưới Icon của 12 thẻ tái sử dụng. MobileWingCardMotion chỉ đồng bộ texture và vỗ Y đối xứng 30 độ/2,8 giây, không tạo UI khi chạy. Mọi mẫu cánh, kể cả chưa sở hữu, đều có preview vỗ nhẹ.

- Danh sách Pháp Bảo dùng cùng sprite nền Mobile/UI/Wings/Wing-Card với Cánh và Danh Hiệu; khung được gắn sẵn vào RawImage của các hàng trong scene.

- Tải game: Android/iOS gọi /api/mobile/app-login sau đăng nhập, Editor không được tính. Server ghi hoàn thành theo tài khoản; phần thưởng một lần: hộp cánh x1 và đan tu vi 10h x10. Claim dùng kho chung /api/bag/claim/mobileDownload và claimed, không cộng thưởng ở client. Các nhiệm vụ cũ từ web cũng hiển thị trên mobile. Platform hiện do client khai báo, chưa dùng device attestation.

- Đợt làm mới art mobile còn lại 23/11/2026: 117 ảnh (60 huyền tinh, 30 pháp bảo, 21 ảnh tọa kỵ/sao và 6 vật phẩm), giữ nguyên danh hiệu/FX. Manifest, prompt và ảnh tổng hợp: Tools/LegacyMobile-Manhua-20261123. Bản gốc lưu Documents/VoCucTienGioi-ArtBackup/LegacyMobile-before-manhua-20261123.

## Nhiệm vụ do server cấu hình — 23/11/2026

- Nguồn chính: `/home/ec2-user/sect-website/quests.json`, xử lý bởi `quest_catalog.py`. App đọc trường `quests`/`questRevision` trong `GET /api/bag`; không ghi cứng danh sách, điều kiện hay phần thưởng trong client. Một lần cập nhật app để nhận giao thức này; từ đó thêm/sửa nhiệm vụ thuộc loại đã hỗ trợ bằng server, không cần phát hành app mới.
- JSON schemaVersion 1: revision, quests[]. Mỗi nhiệm vụ có id ổn định (chữ/số/gạch ngang/gạch dưới, tối đa 64), title, description, enabled, order, condition, rewards. Giữ nguyên id để giữ dấu đã nhận; không đổi id chỉ để sửa chữ hoặc icon. Muốn nhiệm vụ mới thực sự thì dùng id mới.
- Điều kiện: linked, mobile_login, soul_victory, arena_participation, master, disciple; power/realm có target; ghép all/any. Server dùng dữ liệu thật và kiểm tra lại khi nhận. Kiểu điều kiện hoặc loại vật phẩm chưa được hỗ trợ cần bổ sung server, không dùng công thức thực thi tùy ý từ JSON.
- repeat: once (mặc định), daily hoặc weekly; reset múi giờ Việt Nam, tuần từ thứ Hai. startsAt/endsAt là ISO-8601 có múi giờ, ví dụ 2026-11-24T00:00:00+07:00. enabled=false tạm ẩn và chặn nhận. Quà lưu cùng claimed trong giao dịch BEGIN IMMEDIATE; nhận lặp không cộng thêm.
- rewards là object mã vật phẩm -> số lượng nguyên dương; danh sách mã hợp lệ trong quest_catalog.ITEMS. rewardImages tùy chọn object cùng mã -> tên ảnh Resources hoặc đường dẫn `/quest-assets/ten-anh.png` (.jpg/.jpeg cũng được). Ảnh mới đặt `/home/ec2-user/sect-website/quest-assets/`, đặt tên phiên bản mới khi thay ảnh; không đưa URL ngoài hoặc khóa bí mật vào cấu hình. Ảnh tối đa 2048x2048; ưu tiên PNG 256/512 cho icon. Loại quà mới phải có logic nhận/sử dụng tương ứng, đổi ảnh không tạo vật phẩm mới.
- Kiểm tra trước khi thay: `python3 quest_catalog.py /duong-dan/quests-moi.json`; sau đó thay file bằng đổi tên nguyên tử. Server tự nạp lại ở lần truy vấn kế tiếp, app kiểm tra mỗi 30 giây hoặc lúc mở bảng. Nếu file lỗi, server giữ bản hợp lệ gần nhất trong bộ nhớ; không xóa dấu đã nhận để sửa cấu hình.
- UI nhiệm vụ dùng hàng và vùng chi tiết có sẵn trong scene: 8 hàng mỗi trang, bấm tên hoặc Chi tiết để xem mô tả, tiến độ, sprite/số lượng quà và Nhận thưởng. Phần thưởng có tối đa 16 loại được cấu hình; nội dung dài cuộn trong vùng chi tiết. Không sinh UI bằng code khi Play.
- Nhiệm vụ chỉ hỗ trợ mục tiêu kiểu thành tựu/trạng thái hiện có; không mặc định đếm các hành động mới như giết X quái hoặc luyện X đan nếu server chưa lưu bộ đếm đó.

## Scene Sư Đồ mobile — 23/11/2026

- Giao diện tác giả sẵn tại Mobile Home UI/Mentorship Scene UI và Resources/Mobile/UI/Mentorship/MentorshipPanel.prefab. Mở bằng icon Sư Đồ bên phải, trên chat. Editor menu Tu Tien Online/Mobile/Mở Sư Đồ trong Scene để chỉnh tay; không tạo UI trong Play.
- Art riêng: Mentorship-Header.png, Mentorship-Card.png, Mentorship-Buff.png. Dùng chung nền InventoryBackground và nút Filter-Normal, Quay lại theo mẫu Túi Đồ. Tất cả RawImage giữ UV crop serializedVersion 2 và tỉ lệ ảnh gốc; không kéo méo chữ.
- Runtime MobileGameMenus.Mentorship.cs dùng GET /api/mentorship; POST action=request/invite/accept/reject/cancel/leave/release. Hiển thị tên thật, tông màu xanh biển/đỏ/xanh ngọc, cảnh giới và bonusPercent của server. Không ghi quan hệ hay trao buff tại client.
- Thao tác rời sư môn/giải trừ cần hộp xác nhận trong UI. Lỗi mạng không tự lặp POST. Sau thay đổi tải lại quan hệ/kho nhân vật; lời mời chỉ tạo quan hệ khi được phía nhận chấp nhận. Lời mời đến có Chấp nhận/Từ chối, lời mời đi có Hủy; danh sách 3 lời mỗi trang.
- Avatar tròn dùng nhân vật cùng giới tính/tông từ profile thật, vật liệu MentorshipAvatar; không sửa sprite gốc. Scroll dọc cho phần lời mời và thể lệ trên máy màn hẹp.
- Bản design/props manifest và kiểm tra hợp đồng nằm Tools/MentorshipUI-20261123. Tên Tuấn TM 18/Peacee1 trong mockup chỉ minh họa, không tự gán vào quan hệ thật.

## Bộ tọa kỵ mobile — 23/11/2026

- Tab Tọa Kỵ dùng Layout/Mount Browser; prefab Resources/Mobile/UI/Mounts/MountBrowser.prefab. Khung Mount-Set-Card.png gen mới hoàn toàn, không dùng bản bị thủng làm ref. Lòng khung kín; chỉ ngoài viền trong suốt. Giữ tỷ lệ crop của hình, không ép khung.
- Danh mục cấu hình Resources/Mobile/UI/Mounts/MountSets.json đối chiếu web: 0 Tứ Đại Thần Thú, 1 Linh Thú Dị Giới, 2 Tứ Linh Hư Không, 3 Tứ Linh Cổ Mộc, 4 Tứ Linh Tinh Hải. Mỗi bộ đúng 4 linh thú với tên, image, description; không dùng tên tạm Bộ 4/Bộ 5 hoặc Thái Linh Hư Không.
- Dữ liệu sao đọc gear.mounts cho bộ 0 và gear.extraMounts[(setId-1)*4+member] cho 4 bộ sau. Hiển thị tối đa 5 sao; từng con chưa có làm xám. Trang bị cả bộ qua API equipment/equip-mount/setId, cần ít nhất một linh thú sở hữu; không trang bị hoặc ghi sao riêng ở client.
- Năm khung bộ cuộn dọc, mỗi khung lưới 2x2; chọn con nào thì ảnh/chỉ số hiện ở Inspector cố định bên dưới. Giữ nguyên thứ tự bộ và thành viên theo web, không thay ID khi đổi thứ tự hiển thị. Không phân trang 12 hàng kiểu danh sách cũ.
- Mọi ô, nút, chữ đều sẵn trong scene/prefab để sửa trong Editor. Khi Play chỉ bind dữ liệu/sự kiện; không sinh UI. Danh mục và kiểm tra nguồn web: Tools/MountsUI-20261123.

## Animation tương tác UI mobile — 23/11/2026

- Tất cả Selectable trong hai scene mobile và prefab UI mobile có MobileUIFeedback được lưu sẵn. Không quét mọi UI trong Update, không tạo nút/panel lúc chạy; chỉ chạy coroutine ngắn khi tương tác. Script không thay sự kiện mua, mặc, nhận thưởng hoặc logic server.
- Taskbar: scale riêng child Icon, pivot giữa ảnh; rê chuột 1,14x, nhấn 1,08x, nảy khi bấm 1,18x. Child Icon Glow tăng alpha đúng 1,5 lần, giữ màu và kích thước; thoát chuột hoặc thả tay hồi về ban đầu. Giữ nguyên hit area và Label. Các trường visual/glow/hoverScale/pressedScale/clickScale/glowMultiplier/duration chỉnh trong Inspector.
- Nút thường: hover 1,035x, nhấn 0,95x, nảy khi bấm 1,065x; Toggle/Slider/InputField nhẹ hơn để không cản kéo/thao tác. Nút không interactable không phát hiệu ứng. OnDisable trả scale và glow về gốc, không giữ trạng thái nhấn khi đổi trang.
- MobileUIPanelMotion + CanvasGroup có sẵn trên root menu, các trang con và popup: mở fade + scale nhẹ trong 0,20s, đóng 0,13s. Không scale Layout có MobileUILayout/MobileChatPreview/MobileHomeSideIcons; không tranh scale với bố cục màn hình. Các trang con không chạy chồng hiệu ứng mở nếu parent đang mở.
- Khi hiện/ẩn panel, dùng MobileUIPanelMotion.SetVisible(gameObject,visible). Khi cần ẩn ngay lúc bind/setup, dùng tham số immediate=true hoặc BeginSetup/EndSetup trong try/finally. Không dùng SetActive(false) trực tiếp cho panel có animation vì sẽ bỏ qua hiệu ứng đóng. Không áp animation panel cho từng row, icon, sao hoặc huy hiệu.
- Kiểm tra trạng thái dùng IsVisible/IsVisibleInHierarchy của MobileUIPanelMotion thay activeSelf để không coi panel đang đóng là đang mở. Gọi lặp cùng trạng thái không chạy lại animation. Đổi hướng mở/đóng giữa chừng phải dừng coroutine cũ; parent đang ẩn không chạy coroutine con, OnEnable sẽ xử lý khi thực sự hiện.
- Mở panel vẫn cho InputField nhận focus; đóng panel chặn tương tác ngay, sau đó mới deactivate. Dùng unscaledDeltaTime để hiệu ứng chạy cả khi game tạm dừng.
- MobileHomeSideIcons.Anchor không ghi đè scale icon có MobileUIFeedback trong Play. Nếu thêm script bố cục mới, không ghi đè localScale của visual đang được feedback điều khiển.
- Công cụ Editor: Tu Tien Online/Mobile/Cấu hình animation UI. Sau khi tạo UI mới, gọi MobileUIAnimationInstall.ConfigureTree(root) trong công cụ authoring và lưu scene/prefab. Kiểm tra prefab source để cập nhật từ editor installer không làm mất component. Báo cáo Tools/UIAnimations-20261123/Validation.json.

- Animation Quay lại: khi Button là vùng bấm trong suốt, MobileUIFeedback.visual phải trỏ sibling Back Artwork (hoặc child Artwork ở Shop/Sư Đồ), không scale hit area. Nút Nâng sao dùng hover 1,05x/nhấn 0,90x/nảy 1,10x; reactWhenDisabled cho phép phản hồi hình khi chưa đủ điều kiện nhưng không bật interactable, không thay điều kiện hay lời gọi nâng sao.

## An toàn giao dịch và tối ưu mobile — 23/11/2026

- Mọi thao tác tiêu hao dùng `requestId` 32 ký tự hex. App lưu ý định theo tài khoản trước khi gửi, thử lại cùng ID nếu mất phản hồi; chỉ xóa ý định khi server xác nhận hoặc từ chối dứt khoát. Không lưu cookie/mật khẩu trong nhật ký này. Server gắn biên nhận với tài khoản, nhân vật, thao tác, số lượng và itemId; kiểm tra, trừ đồ và lưu biên nhận trong cùng giao dịch. Chỉ trả thành công sau commit. Client cũ không có requestId vẫn được hỗ trợ nhưng cần cập nhật app để có bảo vệ retry mới cho cường hóa/ghép.
- Server kiểm tra toàn bộ batch đồng bộ trước khi ghi: cảnh giới/tiểu cảnh giới hợp lệ, EXP hữu hạn không âm, mảng đúng giới hạn, không trùng tài khoản hoặc đổi ID nhân vật. Không bật WAL khi còn giao dịch ATTACH hai DB. Chỉ ghi snapshot nếu nội dung thay đổi.
- Phiên đăng nhập 30 ngày; phiên cũ được chuyển với thời gian gia hạn, không đăng xuất hàng loạt. Không kéo dài phiên mỗi lần restart. Giới hạn thử đăng nhập trước bước băm mật khẩu; chỉ tin X-Real-IP từ proxy đã cấu hình và proxy phải ghi đè header này.
- Client xử lý phản hồi rỗng/HTML/JSON lỗi, timeout và luôn giải phóng cờ đang tải bằng finally. Nhiệm vụ dùng chung snapshot túi đồ theo tài khoản, chỉ tự tải dự phòng khi cache quá 45 giây. Sân tu luyện đồng bộ nhân vật mỗi 10 giây và gộp yêu cầu đồng thời. EXP bay mỗi 2 giây từ tổng EXP server đã xác nhận, không tự cộng EXP dự đoán; lực chiến hiển thị tăng dần trong 2 giây khi nhận chỉ số mới.
- Ảnh tải HTTP dùng bộ nhớ đệm chung: tối đa 2 tải đồng thời, 64 ảnh/64 MiB, gộp yêu cầu trùng; phân biệt texture do Resources quản lý với texture tải về. Không Destroy texture Resources. Giải phóng ảnh tải về khi chủ sử dụng bị hủy.
- Trang bị dùng duy nhất `Resources/Shared/Cultivation/Equipment/Gear-*`; không tạo bản sao `Mobile/UI/Portraits/Gear-*`. Icon trang bị iOS tối đa 512, giữ pixel nguồn gốc và alpha. Mọi ảnh Resources có cấu hình ASTC 4x4 rõ ràng. Không để bản nguồn cũ/video không dùng trong Resources. Tài nguyên bỏ ra phải lưu ngoài project cùng meta và manifest, không xóa vĩnh viễn.
- Không chạy công cụ ghi scene/prefab từ EditorApplication.update/delayCall khi import/Play. Các bản sửa cũ chỉ đăng ký vào MobileEditorMigrations; chạy chủ động từ Tu Tien Online > Mobile > Bảo trì UI > Chạy các bản sửa đang chờ, yêu cầu scene sạch và tạo backup ngoài project trước. Không chạy bảo trì scene tự động trong Cloud Build.
- MobileBuildValidation chặn build khi ảnh Resources thiếu cấu hình iOS hoặc sprite rect vượt ảnh nguồn; sau build ghi Tools/BuildReports với kích thước thực và 100 asset lớn nhất. Không suy dung lượng IPA hoặc FPS từ PNG/Max Size. Giữ nguyên chất lượng linh khí; đo GPU/overdraw trên thiết bị trước khi điều chỉnh hiệu ứng.
- Quy trình deploy server: đối chiếu hash bản đang chạy; kiểm thử trên DB tách biệt; dừng ngắn cả hai dịch vụ để sao lưu đồng bộ hai SQLite DB; kiểm tra integrity/restore thử trên bản sao; cài file nguyên tử, kiểm tra cú pháp, chạy lại dịch vụ và API đọc. Backup trước cập nhật giữ nguyên, không ghi đè lên dữ liệu đang chạy khi rollback mã nguồn.


## Đồ họa mobile và màu cảnh — 23/11/2026

- Ba lựa chọn Thấp/Trung/Cao dùng `Resources/Mobile/Settings/MobileGraphicsConfig.asset`, không ánh xạ theo công thức sang sáu mức Unity cũ. Chọn đúng một mức; lưu `Mobile.Quality` và áp dụng ngay khi vào scene mobile, kể cả vào thẳng KhuTapDich. Không ghi lại asset pipeline/material khi chạy.
- Pipeline có sẵn tại `Assets/Settings/Mobile/Mobile-Low.asset`, `Mobile-Medium.asset`, `Mobile-High.asset`. Mặc định Render Scale 0,70/0,85/1,00; mục tiêu FPS 30/60/60; linh khí 4/6/8 luồng. UI và texture giữ nguyên độ nét; giảm số luồng ở Thấp/Trung, giữ hình dạng, bề rộng, đuôi tròn và chuyển động. FPS là mục tiêu, không phải số đo hay bảo đảm trên mọi máy.
- Shader trần hang: Thấp 5 tia/10 hạt, Trung 8 tia/18 hạt, Cao 16 tia/40 hạt. Các tia/hạt bổ sung ở Cao mềm và mảnh, không tăng chói toàn cảnh. Khói dùng 1/2/3 lớp nhiễu theo mức. `_MobileGraphicsQuality` do bộ cấu hình quản lý; `_MobileGraphicsConfigured=0` cho preview Edit mode dùng Cao.
- `KhuTapDich/Mobile Color Grading` là Volume thật trong scene, profile tại `Resources/Mobile/Settings/MobileColorGrade.asset`. Color Adjustments mặc định Saturation +12, Contrast +3, Exposure 0; đổi trong Inspector. Camera có UniversalAdditionalCameraData bật Post Processing. Không dùng Bloom/đổi hue để thay thế chỉnh độ tươi màu. UI Screen Space Overlay giữ màu của sprite gốc.
- Các Toggle Thấp/Trung/Cao có ToggleGroup sẵn trong scene và prefab SettingsPanel. Không tạo UI mới khi Play, không thay đổi anchor/size/UV của UI khi cấu hình chất lượng. Các mức và màu cảnh phải được kiểm tra lại trên thiết bị sau build.


## Safe Area mobile trước khi Check in — 23/11/2026

- Dùng `MobileSafeArea` và `UnityEngine.Device.Screen.safeArea` để tránh tai thỏ/Dynamic Island, thanh trạng thái và thanh Home. Cập nhật khi vùng an toàn, kích thước hoặc hướng màn hình thay đổi; không ghi cứng kích thước tai thỏ theo mẫu iPhone.
- Component lưu sẵn trong hai scene: Safe Area của đăng nhập và Home, HUD Safe Area bao Character HUD, Safe Area cho Focus Return. Không chỉnh RectTransform của Canvas gốc; không tạo container UI lúc Play.
- `MobileUILayout` fit đều theo vùng giao giữa parent và Safe Area, không trừ inset hai lần khi đã nằm trong Safe Area. Bao phủ các tab chức năng, Túi đồ, Thư, Shop, Sư Đồ và Nhiệm vụ; Cài đặt dùng designSize 430x680, các trang chính 430x932. Nền trang phủ toàn màn hình, các điều khiển nằm trong vùng an toàn; nền modal theo cùng panel.
- Mọi lệnh mở tab/túi/cài đặt gọi chung bộ fit này, không ghi đè scale bằng phép chia cả màn hình. `MobileUIPanelMotion` không reset scale của layout đã tắt scale animation. Các template prefab dùng cùng cấu hình để không mất Safe Area khi biên tập lại scene.
- Kiểm tra bằng hình học mô phỏng iPhone có inset bất đối xứng, iPad, Android, đổi kích thước/hướng, parent đã inset và điểm pivot khác giữa. Biên dịch đầy đủ runtime/editor và kiểm tra reference native trước Check in. Kết quả mô phỏng không thay thế lần kiểm tra trực tiếp trên thiết bị sau build.


### Độ nét chữ trong giao diện mobile

- Các nhãn UGUI trong scene và prefab mobile dùng `MobileSharpText` (kế thừa `UnityEngine.UI.Text`), để tạo glyph theo độ phân giải hiển thị thật kể cả khi panel/HUD được scale bằng Transform. Giữ nguyên font, cỡ chữ, màu và RectTransform đã thiết kế.
- Khi tạo mới UI mobile trong công cụ Editor, dùng component này cho nhãn thông thường; không tạo UI bằng script lúc mở tab. Các field kiểu `Text` và `GetComponent<Text>()` vẫn tương thích.
- Chữ trong `InputField` và placeholder dùng thêm `MobileInputTextDensity`: tăng đồng thời cỡ font và vùng chữ nội bộ 3 lần, giảm Transform tương ứng để giữ nguyên kích thước nhìn thấy. Giữ phép đo glyph chuẩn của UGUI; hệ số caret cũng được bù. Không tăng riêng scaleFactor của TextGenerator trong ô nhập vì sẽ làm lệch con trỏ và vùng chọn. Các giá trị authored trên component là cấu hình gốc có thể sửa trong Inspector.
- Hộp thư dùng Canvas gốc riêng + CanvasScaler tham chiếu 430×932; không đưa nó lại vào Canvas gốc 1080×1920 rồi phóng to chữ bằng Transform.


### Player Settings mobile

- Icon gốc: `Assets/Resources/Mobile/UI/AppIcon/AppIcon.png` (RGB, không alpha). Android và iOS dùng chung ảnh; mọi slot icon được gán qua `MobilePlayerSettingsSetup`. Menu cấu hình: Tools → Mobile → Configure Player Settings and Icons.
- Tên app Vô Cực Tiên Giới; Android và iOS giữ mã `vn.peacee1.vocuctiengioi`; màn hình dọc; IL2CPP, Android ARM64; Android tối thiểu API26; iOS15 trở lên, iPhone và iPad.
- Giữ companyName hiện tại để không đổi vị trí dữ liệu/phiên đăng nhập đã lưu. Không đổi mã ứng dụng sau khi phát hành.
- Cấu hình network Android bật Internet, không ép quyền thẻ nhớ. Symbols Android chọn Public để phục vụ báo cáo crash.
- Version code Android và build number iOS độc lập; tăng số tương ứng trước upload. Cloud iOS dùng `TUTIEN_IOS_BUILD_NUMBER` để ghi đè, nên vẫn phải tăng số này trên Cloud.
- Dùng `.\Tools\Manage-Version.ps1` để xem phiên bản từ Player Settings. Sau khi đóng Unity, dùng `-Action Bump -Platform Android` hoặc `-Action Bump -Platform iOS` để tăng số build. Dùng `-Action Set -Version 1.1.0 -AndroidCode 8 -IOSBuild 8` để đặt giá trị cụ thể. Đối chiếu số đã phát hành trên store trước khi đặt. Thêm `-WhatIf` để xem trước thay đổi.
- Android kiểm tra mã build đã cài qua `/api/mobile/android-release` trước khi đăng nhập. Nếu khác `latestVersionCode`, màn hình cập nhật mở link Google Play của game. Chỉ tăng `latestVersionCode` trong `SectWebsite/android-release.json` sau khi xác nhận người chơi trên kênh đang dùng đã có thể tải bản mới. Khi API không phản hồi, app tiếp tục vào luồng đăng nhập. iOS và PC bỏ qua bước này.

## Nền trận Đấu Trường

- Ảnh nền trận đấu luôn giữ nguyên tỷ lệ gốc và khít theo chiều dọc của vùng trận trên mọi màn hình, kể cả iPad. Mép trên và mép dưới của ảnh chạm mép tương ứng của vùng trận. Dùng crop ngang khi ảnh rộng hơn vùng hiển thị, hoặc dùng ảnh nền rộng hơn khi cần phủ thêm hai bên.
