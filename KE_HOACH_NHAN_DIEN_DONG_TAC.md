# Kế hoạch nhận diện động tác cho Nhịp Việt

## Mục tiêu và phạm vi

Xây dựng luồng nhận diện tư thế qua webcam bằng MediaPipe cho rhythm game Unity. Một kết quả tracking được dùng chung cho nhiều bộ nhận diện, hỗ trợ động tác đồng thời và chấm điểm theo thời gian của nhạc.

Ưu tiên hoàn thành tracking ổn định, nhận diện động tác, timing, chấm PERFECT/GREAT/GOOD/MISS và Level 1. Các phần mở rộng được thực hiện sau khi bản một người chơi hoạt động ổn định. Đây là kế hoạch đề xuất dựa trên gameplay.txt, task.txt, TeacherRequirement.md và trao đổi hiện tại. Các ngưỡng nhận diện cần được xác định bằng thử nghiệm thực tế.

## Hiện trạng đã xác minh

- Dự án dùng Unity 6000.0.60f1 và MediaPipe Unity Plugin.
- PoseLandmarkerRunner có chế độ LIVE_STREAM mặc định và callback OnPoseLandmarkDetectionOutput(result, image, timestamp).
- Dự án đã có ArmRaiseDetector.cs. Đọc và tận dụng logic phù hợp khi tích hợp.
- SpellCastSimple.cs là tham khảo cho cách nhận PoseLandmarkerResult từ callback, chuyển dữ liệu qua lock và xử lý trên luồng chính.
- PoseJointProvider.cs đã được tạo ở C:\Users\Dell\Documents\ChatGPT\nhipviet_ask\PoseJointProvider.cs và biên dịch thành công với thư viện Unity/MediaPipe của dự án.
- Chưa xác minh việc chép provider vào dự án, nối callback, gán component hoặc chạy webcam trong Unity.

## Kiến trúc dự kiến

Webcam → PoseLandmarkerRunner → PoseJointProvider → đặc trưng cơ thể → các detector → trạng thái/sự kiện động tác → bộ chấm điểm theo nhạc.

Provider cung cấp 33 điểm của người đầu tiên, gồm tọa độ ảnh, tọa độ 3D, visibility, presence và timestamp. Các detector đọc chung một mẫu mới. Mỗi detector giữ trạng thái riêng để việc nhận diện tay trái, tay phải và chân có thể diễn ra đồng thời.

Tọa độ 3D của MediaPipe tính theo mét với gốc tại giữa hai hông. Dùng tọa độ này cho góc và quan hệ giữa các khớp. Dùng tọa độ ảnh và hiệu chỉnh tư thế đứng để theo dõi chuyển động hông khi nhảy. Giữ rõ quy ước trục và ảnh phản chiếu khi nối dữ liệu với Unity.

## Giai đoạn 1 — Kết nối và kiểm tra dữ liệu khớp

- [ ] Chép PoseJointProvider.cs vào Assets/_Project/Scripts/ theo cấu trúc hiện có.
- [ ] Gán provider cho PoseLandmarkerRunner và gọi SubmitPoseResult(result, timestamp) từ callback LIVE_STREAM.
- [ ] Nếu sử dụng IMAGE hoặc VIDEO, bổ sung chuyển kết quả ở nhánh tương ứng. Với VIDEO, giữ timestamp đã dùng khi gửi ảnh vào model.
- [ ] Chuyển cả kết quả rỗng khi không thấy người để detector nhận biết mất tracking.
- [ ] Thêm cơ chế hết hạn mẫu khi camera hoặc callback ngừng trả dữ liệu. Provider hiện tại chỉ xóa dữ liệu khi nhận kết quả rỗng hoặc bị disable.
- [ ] Kiểm tra timestamp tăng theo phiên tracking, xử lý reset khi khởi động lại runner.
- [ ] Đăng ký và hủy đăng ký PoseUpdated theo vòng đời component.
- [ ] Kiểm tra đủ đầu, vai, khuỷu tay, cổ tay, hông, gối, cổ chân, gót và đầu bàn chân.

Hoàn thành khi các detector đọc được cùng một mẫu trên luồng chính, dữ liệu mất dấu được báo rõ và không phát sinh lỗi Console. Provider dùng hai bộ đệm, sao chép tọa độ ngay trong callback và ưu tiên mẫu mới nhất khi callback nhanh hơn Update. Cần đo xem việc bỏ mẫu cũ có ảnh hưởng động tác nhanh hay không.

## Giai đoạn 2 — Tính đặc trưng và hiệu chỉnh

- [ ] Chọn ngưỡng visibility/presence, quy định cách xử lý giá trị không được model cung cấp.
- [ ] Tính chung tâm vai, tâm hông, chiều dài thân, góc khuỷu tay và góc đầu gối.
- [ ] Chuẩn hóa khoảng cách theo kích thước cơ thể để giảm phụ thuộc khoảng cách camera.
- [ ] Lưu mẫu trước và tính vận tốc theo chênh lệch timestamp của mẫu pose.
- [ ] Xóa lịch sử vận tốc sau mất tracking, đổi người hoặc khoảng trống mẫu quá dài.
- [ ] Hiệu chỉnh tư thế đứng ban đầu, kiểm tra ánh sáng và phạm vi toàn thân trong ảnh.
- [ ] Thử lọc nhẹ và hysteresis, đo độ ổn định cùng độ trễ trước khi chọn cấu hình.

Hoàn thành khi đặc trưng có trạng thái hợp lệ riêng theo từng nhóm khớp. Tay bị che khuất không làm ngừng nhận diện chân hoặc tay còn lại.

## Giai đoạn 3 — Nhận diện động tác cơ bản

| Động tác | Dữ liệu và cách xử lý | Điều kiện kiểm chứng |
| --- | --- | --- |
| Giơ tay trái/phải | Cổ tay so với vai, góc cánh tay, ngưỡng vào/ra riêng | Hai tay độc lập, giữ tay không phát sự kiện bắt đầu liên tục |
| Giơ cả hai tay | Kết hợp trạng thái hai tay | Chấp nhận độ lệch thời điểm trong khoảng được thiết kế |
| Ngồi xổm | Góc gối và độ hạ hông so với tư thế đứng | Phân biệt cúi thân, ngồi xổm và mất dấu chân |
| Nhảy | Lịch sử hông/chân trong ảnh, vận tốc và chuỗi pha | Một lần nhảy tạo một sự kiện, thử phân biệt nhón chân và đứng lên |

- [ ] Tận dụng hoặc điều chỉnh ArmRaiseDetector hiện có để đọc provider.
- [ ] Triển khai detector nhỏ bằng C# và gọi khi có mẫu mới.
- [ ] Phân biệt trạng thái đang giữ động tác với sự kiện bắt đầu/kết thúc.
- [ ] Chọn thời điểm đại diện cho động tác nhảy để chấm nhịp, chẳng hạn lúc xác nhận pha đi lên.
- [ ] Cho phép nhiều trạng thái đúng cùng lúc, như ngồi xổm và giơ hai tay.
- [ ] Quy định nốt tay trái có yêu cầu tay phải hạ hay không, cùng quy tắc ưu tiên nốt hai tay.

Hoàn thành khi từng động tác hoạt động riêng và kết hợp được, không cộng điểm nhiều lần chỉ vì người chơi giữ tư thế.

## Giai đoạn 4 — Nhạc, timing và chấm điểm

- [ ] Xác định mốc thời gian bài nhạc và ánh xạ timestamp pose sang cùng hệ thời gian.
- [ ] Đo độ trễ camera, suy luận và xử lý, bổ sung offset hiệu chỉnh nếu cần.
- [ ] Định nghĩa cửa sổ PERFECT/GREAT/GOOD/MISS sau khi thử nghiệm độ trễ thực tế.
- [ ] Đối chiếu đúng động tác, thời điểm và nốt chưa được xử lý.
- [ ] Quy định một sự kiện được phép hoàn thành những nốt nào, tránh chấm trùng.
- [ ] Với nốt giữ, kiểm tra thời lượng và cách xử lý gián đoạn tracking ngắn.
- [ ] Reset lịch sử và trạng thái khi bắt đầu lại hoặc tua bài.

Hoàn thành khi điểm số nhất quán giữa các tốc độ render và khi tracking trả kết quả không đều.

## Giai đoạn 5 — Level 1 và kiểm thử

- [ ] Hoàn thiện một bài chơi có hướng dẫn đứng vào khung hình, hiệu chỉnh, chơi và xem kết quả.
- [ ] Kết nối trạng thái động tác với animation múa lân và phản hồi điểm số.
- [ ] Thử người chơi cao thấp khác nhau, các khoảng cách camera và điều kiện ánh sáng phù hợp.
- [ ] Thử mất dấu một tay, mất dấu chân, ra khỏi khung hình và quay lại.
- [ ] Thử đồng thời hai tay, ngồi kết hợp giơ tay, giữ động tác và chuỗi nhanh.
- [ ] Ghi tỷ lệ nhận đúng, nhận nhầm, bỏ sót theo từng động tác và độ trễ từ mẫu đến sự kiện.
- [ ] Dùng Profiler đo thời gian suy luận, chi phí xử lý đặc trưng/detector, GC và FPS.
- [ ] Biên dịch, kiểm tra Console và chạy thử bản build trên máy mục tiêu.

Mục tiêu FPS, độ trễ và độ chính xác được chốt theo máy thử và nhịp bài, sau lần đo đầu tiên. Chọn model nhẹ hoặc điều chỉnh độ phân giải khi số đo cho thấy cần thiết.

## Giai đoạn 6 — Phần mở rộng

1. Level 2, combo, progression và hoàn thiện môi trường.
2. Động tác giữ dài hơn, chuỗi, đối xứng và kết hợp theo góp ý giảng viên.
3. Xoay 360 độ bằng chuỗi hướng cơ thể qua thời gian. Thử nghiệm riêng trường hợp quay lưng, che khuất và nhầm hướng trước khi đưa vào bài chấm điểm.
4. Gõ trống với trạng thái riêng cho từng tay. Chốt chính xác định nghĩa góc tay cho gõ mặt/cạnh trống và xác định thời điểm đánh từ chuyển động.
5. Hai người chơi, gán và duy trì danh tính người chơi qua các khung hình. Provider hiện tại lấy người đầu tiên, cần mở rộng trước giai đoạn này.
6. Team combo, final level và NPC tương tác nâng cao nếu thời gian đồ án cho phép.
7. Đánh giá Android trên thiết bị thực tế nếu chọn triển khai nền tảng này.

## Công việc tiếp theo

Bắt đầu ở giai đoạn 1, kết nối PoseJointProvider với callback LIVE_STREAM và kiểm tra dữ liệu của toàn thân bằng webcam. Sau đó dùng động tác giơ tay hiện có để xác minh toàn bộ luồng trước khi triển khai ngồi xổm và nhảy.