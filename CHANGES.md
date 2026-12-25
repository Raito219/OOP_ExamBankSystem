# Bản sửa lỗi

## Cập nhật menu
- Bỏ mục 9 và phương thức HandleViewAndExportExam; chỉ nhận lựa chọn 0–8.
- Giữ xuất nhanh TXT sau khi tạo đề ở UC1/UC3; giữ thư mục exports và định dạng tệp hiện có.
- Cập nhật ca kiểm thử ConsoleUIExportTests cho UC1, UC3, bỏ qua xuất và từ chối mục 9.
- Không thay đổi Domain, Business Logic, Data Access hoặc ảnh Demo.

## Các sửa lỗi trước đó
- Giữ nguyên ConsoleUI.cs và Program.cs; không thêm chức năng.
- ExamAttempt: danh sách đáp án chỉ đọc, cập nhật qua SetAnswer.
- Exam: chuẩn hóa snapshot khi đọc JSON, kiểm tra câu hỏi; giữ tương thích đề cũ rỗng.
- QuestionBank: kiểm tra câu hỏi, BankId và khóa kép trùng.
- ExamResult: kiểm tra tính nhất quán khi tạo mới; đóng gói outcomes sau deserialize, giữ dữ liệu lịch sử.
- CSV: từ chối dấu ngoặc kép sai vị trí và ký tự sau dấu đóng.
- Repository: cách ly đối tượng mutable, báo lỗi dữ liệu không hợp lệ; Bank/Exam bất biến không cần sao chép lại.
- ID mới dùng GUID đầy đủ; ID cũ không đổi. Strategy không clone dư thừa.
- Sơ đồ UML dạng SVG và DOT trong docs.

## Kiểm chứng
Chưa biên dịch/chạy test vì môi trường không có .NET SDK. Chạy `dotnet build` và `dotnet test` tại thư mục solution. Không thể bảo đảm đã loại bỏ mọi lỗi logic. Không thay đổi schema JSON hiện có. Không thay đổi cơ chế lưu trữ đơn tiến trình.
