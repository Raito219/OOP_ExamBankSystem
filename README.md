# Hệ thống Quản lý Ngân hàng đề, Tạo đề thi và Chấm trắc nghiệm (C# / .NET 8)

## Kiến trúc & Mẫu thiết kế
- **Kiến trúc 3 tầng + Mô hình miền dùng chung (D20):** `Presentation` (`ConsoleUI`), `BusinessLogic` (Phân hệ 1 & Phân hệ 2), `DataAccess` (`JsonFileRepository<T>`, `JsonProgressStore`), và `Domain`.
- **4 Mẫu thiết kế:** Simple Factory (`QuestionFactory`), Strategy (`IQuestionFileParser`, `IExamCreationStrategy`), Observer (`WrongQuestionObserver`, `StatisticsObserver`), Generic Repository + Atomic `ProgressData`.
- **Đầy đủ 8 Use Case (UC1–UC8)**, **tùy chọn xuất nhanh sau khi tạo đề ra tệp `.txt` (bản thí sinh & bản đáp án)** và **bộ kiểm thử tự động (xUnit)**.

## Vị trí lưu trữ dữ liệu cục bộ
Khi chạy từ thư mục dự án, hệ thống tự động đặt dữ liệu ngay tại thư mục gốc `ExamBankSystem/`:
- `data/question_banks.json`: Các ngân hàng câu hỏi đã nạp.
- `data/exams.json`: Toàn bộ đề thi đã tạo (lưu snapshot bất biến).
- `data/progress_data.json`: Lượt thi, kết quả, sổ câu sai và thống kê.
- `exports/<MaDe>_de_thi.txt` và `exports/<MaDe>_dap_an.txt`: Các tệp đề thi xuất ra từ Console (chỉ xuất nhanh ngay sau khi tạo đề ở UC1/UC3; menu chỉ có 1–8 và 0).

## Hướng dẫn chạy
Mở Terminal tại thư mục giải nén `ExamBankSystem`:

```bash
# Chạy toàn bộ bộ kiểm thử tự động (xUnit)
dotnet test --verbosity normal

# Chạy ứng dụng Console
dotnet run --project src/ExamBankSystem
```

Thư mục `samples/` chứa sẵn 3 tệp dữ liệu mẫu UTF-8 (`.txt`, `.csv`, `.json`) để kiểm thử nhanh chức năng UC7 (Nạp ngân hàng đề).
