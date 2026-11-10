# Hướng dẫn cho agent — Dự án Unity

## Phạm vi và cách làm việc

- Áp dụng cho toàn bộ dự án; đọc thêm `AGENTS.md` ở thư mục con nếu có.
- Giữ tên lớp, hàm và biến bằng tiếng Anh.
- Đọc code và các tham chiếu liên quan trước khi sửa. Thực hiện thay đổi nhỏ, đúng yêu cầu; tránh refactor hoặc định dạng lại phần không liên quan.
- Giữ nguyên công việc đang có của người dùng. Không tự động commit, reset hoặc xóa file để làm sạch dự án.
- Nếu thiếu thông tin, ưu tiên hỏi người dùng. Khi có quá nhiều câu hỏi, kiểm tra repo và chọn phương án có thể đảo ngược để giảm bớt.

## Xác định môi trường dự án

- Đọc phiên bản Unity từ `ProjectSettings/ProjectVersion.txt` và dependency từ `Packages/manifest.json` cùng `Packages/packages-lock.json` nếu có.
- Kiểm tra cấu trúc thư mục, render pipeline, hệ thống input, scene trong Build Settings và nền tảng đích từ dự án thực tế; không mặc định các lựa chọn này.
- Không tự nâng Unity, package hoặc đổi render pipeline khi nhiệm vụ không yêu cầu.

## Quy tắc C# và Unity

- Đặt code mới theo cấu trúc thư mục hiện có của dự án, chia theo tính năng khi cần. Giữ phong cách code của file đang sửa.
- Tên file phải khớp tên lớp `MonoBehaviour` hoặc `ScriptableObject` chính. Dùng PascalCase cho lớp/phương thức, camelCase cho tham số và biến cục bộ.
- Ưu tiên `[SerializeField] private` cho tham chiếu cần gán từ Inspector; chỉ mở API public khi có nhu cầu từ bên ngoài.
- Không tùy tiện đổi tên field serialized, tên lớp, namespace hoặc chữ ký phương thức được scene/prefab/UnityEvent tham chiếu. Khi đổi tên field, cân nhắc `FormerlySerializedAs` để giữ dữ liệu.
- Tách tính toán gameplay khỏi UI và nguồn input khi điều đó giúp kiểm tra hoặc tái sử dụng. Tránh tạo kiến trúc hoặc dependency mới chỉ để xử lý một thay đổi nhỏ.
- Hạn chế cấp phát bộ nhớ, LINQ, tìm GameObject/component và ghi log liên tục trong `Update` hoặc callback mỗi khung hình. Cache tham chiếu khi phù hợp.
- Đăng ký/hủy event đối xứng; giải phóng tài nguyên native, camera, texture và task theo vòng đời thực tế của đối tượng.
- Code dùng `UnityEditor` phải nằm trong thư mục `Editor` hoặc assembly chỉ dành cho Editor.
- Kiểm tra null, dữ liệu đầu vào thiếu và trạng thái đối tượng bị disable/destroy ở những ranh giới có thể xảy ra lỗi.

## Asset, scene và file sinh tự động

- Giữ nguyên GUID trong `.meta`. Khi di chuyển hoặc đổi tên asset, di chuyển/đổi tên `.meta` tương ứng; ưu tiên thao tác qua Unity Editor nếu có công cụ hỗ trợ.
- Asset mới dưới `Assets/` cần `.meta` do Unity tạo. Không sao chép GUID từ asset khác.
- Ưu tiên Unity Editor để sửa scene/prefab và thiết lập tham chiếu. Nếu buộc phải sửa YAML trực tiếp, chỉ sửa phần xác định được và kiểm tra lại bằng Unity khi có thể.
- Không sửa hoặc đưa vào thay đổi các file sinh tự động như `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.csproj`, `.sln`.
- Không sửa `Library/PackageCache/`; nếu thật sự cần thay package, sửa nguồn phù hợp và mô tả rõ tác động.
- Không xóa hoặc tái sinh hàng loạt cache, `.meta`, scene, prefab hay package lock để xử lý lỗi chưa rõ nguyên nhân.
- Giữ nguyên encoding và nội dung văn bản hiện có; ưu tiên UTF-8 cho file văn bản mới. Tránh thêm file nhị phân hoặc tài nguyên lớn không cần thiết.

## Kiểm tra trước khi bàn giao

- Kiểm tra diff nếu có Git, hoặc đọc lại các file đã thay đổi; bảo đảm chỉ có thay đổi liên quan và không chứa cache/build output.
- Với thay đổi C#, dùng đúng phiên bản Unity của dự án để kiểm tra compile nếu Editor có sẵn. `dotnet build` riêng lẻ không thay thế việc kiểm tra trong Unity.
- Với logic có rủi ro hồi quy, chạy hoặc bổ sung test có ý nghĩa bằng Unity Test Framework: EditMode cho tính toán thuần, PlayMode cho vòng đời và tương tác runtime. Không tạo test chỉ để lặp lại implementation.
- Với scene/UI/gameplay, kiểm tra trong Play Mode: tham chiếu Inspector, Missing Script, Console, luồng thao tác bị ảnh hưởng và hành vi khi bật/tắt đối tượng.
- Chỉ build player khi nhiệm vụ cần và nền tảng đích đã rõ. Không khởi chạy Unity batch mode trên cùng dự án đang mở nếu có nguy cơ xung đột.
- Không tuyên bố đã chạy Unity, test hoặc build nếu chưa thực sự chạy. Nếu môi trường không hỗ trợ, nêu rõ phần đã kiểm tra và các bước cần kiểm tra thủ công.
- Khi bàn giao, tóm tắt thay đổi, file chính, kết quả kiểm tra và thao tác Inspector cần làm (nếu có).
